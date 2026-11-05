using GuessAWord.Data;
using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Data.Enums;
using Hangfire.States;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration.UserSecrets;
using static GuessAWord.Web.Constants; 

namespace GuessAWord.Web.Services
{
    // TODO: think about making this class a base class for specific scenarios. right now it's used solely for checking if the word submitted by a user is correct
    public class SubmissionService(IDbContextFactory<ApplicationDbContext> dbContextFactory, IMemoryCache cache, AttemptsService attemptsService)
    {
        // Brainstorming: 
        // "
        // we're going to make the submission service reusable (that is, make it work not only for a word submission but maybe it'll have other use cases)

        // maybe implement the logic in Ensurer 

        // Ensurer will have a generic method that will be validating if a record of a certain type already exists; 
        // Submission service method must return a tried word. whether to show the 'correct' 'incorrect' message to our user will depend on the field 'isCorrect' on a tried word. 


        // NOTE: a tried word will only be returned if we that's correct / incorrect. Null is returned in cases word could not be verified - for example, it was already submitted or user has not attempts left
        // "
        public async Task<string?> ValidateInput(string normalizedInputText, int dailyRoundId, string userId)
        {
            if (string.IsNullOrEmpty(normalizedInputText) || dailyRoundId <= 0 || string.IsNullOrEmpty(userId))
            {
                throw new ArgumentException("Not all arguments were provided"); 
            }
            // create db context using a factory, and then dispose it after the method is done
            using var dbContext = await dbContextFactory.CreateDbContextAsync();
            // check if a word was already submitted by a user
            if (Ensurer.WordAlreadyTried(dbContext, normalizedInputText, dailyRoundId, userId))
            {
                return $"'{normalizedInputText}' was already tried."; 
            }

            return null; 
        }

        public async Task<TriedWord> TryWord(string normalizedInputText, int dailyRoundId, string userId)
        {
            if (string.IsNullOrEmpty(normalizedInputText) || dailyRoundId <= 0 || string.IsNullOrEmpty(userId))
            {
                throw new ArgumentException("Not all arguments were provided");
            }
            // try to get the guessed word from cache first
            string? cachedWord = cache.Get<string>(GUESSED_WORD_CACHE_KEY);
            // will be storing the tried word info
            TriedWord triedWord = new TriedWord
            {
                Text = normalizedInputText,
                IsCorrect = normalizedInputText == cachedWord, 
                UserId = userId,
                DailyRoundId = dailyRoundId
            }; 

            // if there's no guessed word in cache - extract it from the db
            if (string.IsNullOrEmpty(cachedWord))
            {
                // question: 'dbContext' declared here isn't avaialable outside of the 'if' block. so, is it disposed after the 'if' block ends or is it disposed after the method ends?
                // answer: 'dbContext' is disposed after the 'if' block ends, because it is declared within the 'if' block. The 'using' statement ensures that the object is disposed of as soon as it goes out of scope, which in this case is at the end of the 'if' block. If you need to use 'dbContext' outside of the 'if' block, you should declare it outside of the block and then initialize it within the block if necessary.
                using var dbContext = await dbContextFactory.CreateDbContextAsync();
                // extract the guessed word from the db
                Word guessedWord = dbContext.DailyRounds.AsNoTracking().Where(d => d.Id == dailyRoundId).Include(d => d.Word).First().Word;
                // put the guessed word to cache, so next time we can get it from cache
                cache.Set(GUESSED_WORD_CACHE_KEY, guessedWord.Text);
                // the word is correct if it matches the guessed word
                triedWord.IsCorrect = normalizedInputText == guessedWord.Text; 
            }
            // save the tried word regardless of whether it's correct or not
            bool saved = await SaveWordAsync(triedWord); 

            if (!saved)
            {
                throw new Exception("Ooops... couldn't validate the word"); 
            }

            return triedWord;
        }

        private async Task<bool> SaveWordAsync(TriedWord triedWord)
        {
            using var dbContext = await dbContextFactory.CreateDbContextAsync();
            // begin a transaction
            using var transaction = await dbContext.Database.BeginTransactionAsync(); 
            try
            {
                // acquire an exclusive lock on on Users in order to prevent the same user from multiple concurrent submissions
                int affectedRows = await dbContext.Users
                    .Where(r => r.Id == triedWord.UserId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(
                            r => r.LockVersion,
                            r => r.LockVersion + 1));
                // in theory, the number of affected rows should always be one, in case it's not - throw an exception
                if (affectedRows != 1)
                {
                    throw new InvalidOperationException("More than 1 affected rows are detected when trying to update a 'LockVersion' on Daily Rounds"); 
                }

                // count the number of attempts
                int attemptsUsed = await attemptsService.GetAttemptsUsed(int.Parse(triedWord.UserId), triedWord.DailyRoundId);
                // if a user used all their attempts - throw an error
                if (attemptsUsed >= MAX_ATTEMPTS)
                {
                    throw new InvalidOperationException("Max attempt limit is reached");
                }

                // add a new tried word 
                dbContext.TriedWords.Add(triedWord);
                await dbContext.SaveChangesAsync();
                // commit a transaction - after that other "concurrent" transactions for the current user can start their execution
                await transaction.CommitAsync(); 

                // return true on successful operation
                return true; 
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine(ex.Message);
            }
            catch (FormatException ex)
            {
                Console.WriteLine($"User id provided is not convertable to int: user id - {triedWord.UserId}. More details: {ex.Message}"); 
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Something went wrong during a transaction: {ex.Message}");
            }

            // will be executed if there's an exception 
            await transaction.RollbackAsync();
            return false;
        }

        // this method will be used to determine who a winner will be for the current daily round
        public async Task<DailyRound> FinishDailyRound(TriedWord triedWord)
        {
            using var dbContext = await dbContextFactory.CreateDbContextAsync();
            // begin a transaction
            using var transaction = await dbContext.Database.BeginTransactionAsync(); 
            try
            {
                // place a lock on the current daily round
                int affectedRows = await dbContext.DailyRounds
                    .Where(d => d.Id == triedWord.DailyRoundId)
                    // NOTE: make sure you set a winner id and a time only if the winner id and win time are null - otherwise, after the first transaction commits, subsequent transactions will override the values
                    .Where(d => d.WinnerUser == null && d.WonAtUTC == null)
                    // NOTE: the below code is important to ensure only one transaction is executed at a time. The SQL server does NOT support mutating the same record at the same time from different transactions
                    .ExecuteUpdateAsync(setters =>
                    {
                        // set the user id
                        setters.SetProperty(
                            p => p.WinnerUserId,
                            p => triedWord.UserId
                        );
                        // set the won time
                        setters.SetProperty(
                            p => p.WonAtUTC,
                            p => DateTime.UtcNow
                        );
                    }); 
                    
                // if the number of affected rows is 0 (this might happen if the second transaction fails to execute because it can't override a daily round which already has a winner (from the first transaction)) 
                if (affectedRows == 0)
                {
                    throw new InvalidOperationException("Couldn't change a daily round row. That's most likely because a subsequent transaction was trying to change a daily round which already has a winner"); 
                }

                // otherwise, proceed with 'setting up' a winner
                // get the current user's wallet if exists
                var wallet = dbContext.Wallets.Where(w => w.UserId == triedWord.UserId).FirstOrDefault();

                decimal balanceBefore = 0m;
                decimal balanceAfter = 0m; 
                // set the state to detached so EF Core doesn't track its state
                if (wallet != null)
                {
                    // set the balance before
                    balanceBefore = wallet.CurrentBalance;
                    // increase the balance by 100 for now
                    wallet.CurrentBalance += REWARD_AMOUNT; 
                    // set the balance after
                    balanceAfter = wallet.CurrentBalance;
                    dbContext.Wallets.Entry(wallet).State = EntityState.Detached;
                }
                // update the wallet
                dbContext.Wallets.Update(wallet);
                await dbContext.SaveChangesAsync();

                // add a new transaction for the current user
                dbContext.BalanceTransactions.Add(new BalanceTransaction()
                {
                    OperationType = OperationType.Deposit, 
                    CreatedAtUTC = DateTimeOffset.UtcNow, 
                    Amount = REWARD_AMOUNT, 
                    BalanceBefore = balanceBefore, 
                    BalanceAfter = balanceAfter, 
                    UserId = triedWord.UserId, 
                    DailyRoundId = triedWord.DailyRoundId
                });
                await dbContext.SaveChangesAsync();

                // commit a transaction
                await transaction.CommitAsync();
            }
            catch (InvalidOperationException ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine(ex.Message);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"Something went wrong during a transaction: {ex.Message}");
            }

            // regardless of whether transaction was commited, rolled back, or failed - return the current daily round
            var dailyRound = dbContext.DailyRounds.Where(d => d.Id == triedWord.DailyRoundId).First();
            return dailyRound;
        }
    }
}
