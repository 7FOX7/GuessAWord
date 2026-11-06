using GuessAWord.Data;
using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using static GuessAWord.Web.Constants;

namespace GuessAWord.Web.Services
{
    // TODO: think about making this class a base class for specific scenarios. right now it's used solely for checking if the word submitted by a user is correct
    public class SubmissionService(IDbContextFactory<ApplicationDbContext> dbContextFactory, IMemoryCache cache, AttemptsService attemptsService, NotifyService<DailyRound> notifyService)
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
            
            // if we already have a winner for the current daily round - reject all submissions
            var currentDailyRound = dbContext.DailyRounds.AsNoTracking().Where(d => d.Id == dailyRoundId).First();
            if (currentDailyRound.WinnerUserId != null)
            {
                return "The current round is finished. No new submissions will be considered";
            }
            // check if a word was already submitted by a user
            if (Ensurer.WordAlreadyTried(dbContext, normalizedInputText, dailyRoundId, userId))
            {
                return $"'{normalizedInputText}' was already tried.";
            }

            return null;
        }

        // Daily round will only be returned if we have a winner. If null is returned that means a user guess was incorrect
        public async Task<DailyRound?> GuessAWord(string normalizedInputText, int dailyRoundId, string userId)
        {
            if (string.IsNullOrEmpty(normalizedInputText) || dailyRoundId <= 0 || string.IsNullOrEmpty(userId))
            {
                throw new ArgumentException("Not all arguments are provided");
            }

            string cachedWord = await GetCachedWordAsync(dailyRoundId); 
            
            // will be storing the tried word info
            TriedWord triedWord = new TriedWord
            {
                Text = normalizedInputText,
                IsCorrect = normalizedInputText == cachedWord,
                UserId = userId,
                DailyRoundId = dailyRoundId
            };

            // save the tried word regardless of whether it's correct or not
            bool saved = await SaveWordAsync(triedWord);

            if (!saved)
            {
                throw new Exception("Failed to save a word");
            }
            // if the guess is incorrect - return no daily round
            if (!triedWord.IsCorrect)
            {
                return null; 
            }
            // if 'finishedDailyRound' is NOT null, we were able to create a winner successfully; 
            // if 'finishedDailyRound' is null, something went wrong while assigning a win to a user - throw an exception, the daily round isn't finished yet
            DailyRound finishedDailyRound = await TryFinishDailyRoundAsync(triedWord) ?? throw new Exception("Couldn't determine a winner even though there were correct guesses");

            // trigger the event to then display a winner and right correct guess
            // NOTE: trigger all notifications from SERVICES; don't have a page that's subscribed to a certain event and generates that event itself. => don't have a home page subscribed to the event to receive a daily round that triggers that event itself
            await notifyService.Update("daily-round-finish", finishedDailyRound); 
            return finishedDailyRound; 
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
                int attemptsUsed = await attemptsService.GetAttemptsUsed(triedWord.UserId, triedWord.DailyRoundId);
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
        // NOTE: daily round will be returned only if we determined a winner successfully
        public async Task<DailyRound?> TryFinishDailyRoundAsync(TriedWord triedWord)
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
                            p => DateTimeOffset.UtcNow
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
                    balanceAfter = wallet.CurrentBalance + REWARD_AMOUNT;
                    dbContext.Wallets.Entry(wallet).State = EntityState.Detached;
                    // update the wallet
                    dbContext.Wallets.Update(wallet);
                }
                else
                {
                    dbContext.Wallets.Add(new Wallet()
                    {
                        CurrentBalance = REWARD_AMOUNT,
                        UserId = triedWord.UserId,
                    });
                    balanceAfter = REWARD_AMOUNT; 
                }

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
                // return the current daily round with winner user id set - indicating we have a winner
                return dbContext.DailyRounds.Where(d => d.Id == triedWord.DailyRoundId).First(); 
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine(ex.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Something went wrong during a transaction: {ex.Message}");
            }

            await transaction.RollbackAsync();
            return null; 
        }

        private async Task<string> GetCachedWordAsync(int dailyRoundId)
        {
            // question: why cachedWord is nullable? I thought if cache doesn't have it yet, then it's created on the fly and returned, otherwise, if it exists in cache, then it's returned. So, how can it be null?
            // answer: cachedWord is nullable because the cache may not have the guessed word yet, and the database query to retrieve the guessed word may return null if the daily round does not exist or if there is no associated word for that daily round. In such cases, cachedWord will be null, and we need to handle that scenario appropriately in our code.
            string cachedWord = await cache.GetOrCreateAsync(GUESSED_WORD_CACHE_KEY, async entry =>
            {
                // set the expiration options
                MemoryCacheEntryOptions options = new MemoryCacheEntryOptions()
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(5)
                };

                using var dbContext = await dbContextFactory.CreateDbContextAsync();
                // extract the guessed word from the db
                Word guessedWord = dbContext.DailyRounds.AsNoTracking().Where(d => d.Id == dailyRoundId).Select(d => d.Word).First();
                // by returning you store the guessed word in cache, and next time you're extracting the word from cache
                return guessedWord.Text;
            }) ?? throw new Exception("Guessed word is not found in cache or in the database");

            return cachedWord;
        }
    }
}