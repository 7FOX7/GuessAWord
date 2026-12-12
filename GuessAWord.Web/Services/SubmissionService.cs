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
    public class SubmissionService(IDbContextFactory<ApplicationDbContext> dbContextFactory, IMemoryCache cache, AttemptsService attemptsService, NotifyService<DailyRound> notifyService, BalanceService balanceService, ILogger<SubmissionService> logger)
    {
        // Brainstorming: 
        // "
        // we're going to make the submission service reusable (that is, make it work not only for a word submission but maybe it'll have other use cases)

        // maybe implement the logic in Ensurer 

        // Ensurer will have a generic method that will be validating if a record of a certain type already exists; 
        // Submission service method must return a tried word. whether to show the 'correct' 'incorrect' message to our user will depend on the field 'isCorrect' on a tried word. 


        // NOTE: a tried word will only be returned if we that's correct / incorrect. Null is returned in cases word could not be verified - for example, it was already submitted or user has not attempts left
        // "
        public async Task ValidateInput(string normalizedInputText, int dailyRoundId, string userId)
        {
            if (string.IsNullOrEmpty(normalizedInputText) || dailyRoundId <= 0 || string.IsNullOrEmpty(userId))
            {
                throw new ArgumentException("One or more arguments are missing.");
            }
            // create db context using a factory, and then dispose it after the method is done
            using var dbContext = await dbContextFactory.CreateDbContextAsync();
            
            var currentDailyRound = await dbContext.DailyRounds.AsNoTracking().Where(d => d.Id == dailyRoundId).FirstOrDefaultAsync() ?? throw new ArgumentException($"No daily round with id {dailyRoundId} was found.");

            // if we already have a winner for the current daily round - reject all submissions
            if (currentDailyRound.WinnerUserId != null)
            {
                throw new InvalidOperationException("There's already a winner for the current daily round. No new submissions will be accepted.");
            }

            var now = DateTimeOffset.UtcNow;
            if (now < currentDailyRound.StartsAtUTC || now >= currentDailyRound.EndsAtUTC)
            {
                throw new InvalidOperationException("The current round isn't open for submissions.");
            }

            // check if a word was already submitted for the current daily round to avoid duplicates and increase other players' chances of guessing the word
            if (Ensurer.WordAlreadyTried(dbContext, normalizedInputText, dailyRoundId))
            {
                throw new InvalidOperationException($"The '{normalizedInputText}' has already been tried this round.");
            }
        }

        // Daily round will only be returned if we have a winner. If null is returned that means a user guess was incorrect
        public async Task<bool> GuessAWord(string normalizedInputText, int dailyRoundId, string userId)
        {
            if (string.IsNullOrEmpty(normalizedInputText) || dailyRoundId <= 0 || string.IsNullOrEmpty(userId))
            {
                throw new ArgumentException("One or more arguments are missing.");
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

            // if 'isFinished' is true, that means we saved the word successfully and determined a winner (the guess was correct)
            // if 'isFinished' is false, that means we saved the word successfully but didn't determine a winner (the guess was incorrect)
            // if 'isFinished' is null, that means at some point an exception was thrown and we rolled back both saving a guess and determining a winner
            bool isFinished = await DetermineDailyRoundOutcomeAsync(triedWord, dailyRoundId);

            // do some additional processing if the daily round is finished (we have a winner)
            if (isFinished)
            {
                // trigger the outcome notification only after the winning submission commits
                try
                {
                    using var dbContext = await dbContextFactory.CreateDbContextAsync();

                    var dailyRound = await dbContext.DailyRounds.AsNoTracking().Where(d => d.Id == dailyRoundId).FirstAsync(); 

                    // NOTE: trigger all notifications from SERVICES; don't have a page that's subscribed to a certain event and generates that event itself. => don't have a home page subscribed to the event to receive a daily round that triggers that event itself
                    await notifyService.Update("daily-round-outcome", dailyRound);
                }
                catch (Exception ex)
                {
                    logger.LogWarning("Failed to trigger the daily round outcome notification. {exception}", GetFormattedExceptionMessage(ex));
                    // don't re-throw the exception because that will invalidate the word submission and the user will see an error message even though their guess was correct and they won the round.
                }
            }

            return isFinished; 
        }

        // this method will be used to determine who a winner will be for the current daily round
        // NOTE: daily round will be returned only if we determined a winner successfully
        public async Task<bool> DetermineDailyRoundOutcomeAsync(TriedWord triedWord, int dailyRoundId)
        {
            using var dbContext = await dbContextFactory.CreateDbContextAsync();
            // begin a transaction
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                // acquire an exclusive lock on on Users in order to prevent the same user from multiple concurrent submissions
                int affectedUserRows = await dbContext.Users
                    .Where(r => r.Id == triedWord.UserId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(
                            r => r.LockVersion,
                            r => r.LockVersion + 1));
                // in theory, the number of affected rows should always be one, in case it's not - throw an exception
                if (affectedUserRows != 1)
                {
                    throw new InvalidOperationException("Submitting guesses at the same time isn't allowed.", new Exception($"Failed to update 'LockVersion' for the user submitting a guess. User id: {triedWord.UserId} | Affected rows: {affectedUserRows}"));
                }

                // serialize every submission for this round, regardless of which user submitted it
                int affectedRoundRows = await dbContext.DailyRounds
                    .Where(d => d.Id == dailyRoundId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(
                            d => d.SubmissionLockVersion,
                            d => d.SubmissionLockVersion + 1));

                if (affectedRoundRows != 1)
                {
                    throw new InvalidOperationException("Submitting guesses at the same time isn't allowed.", new Exception($"Failed to update 'SubmissionLockVersion' for the current daily round. Daily round id: {dailyRoundId} | Affected rows: {affectedRoundRows}"));
                }

                var submissionTime = DateTimeOffset.UtcNow;

                // count attempts in this transaction after the user and round locks are held
                int attemptsUsed = await attemptsService.GetAttemptsUsed(triedWord.UserId, dailyRoundId);  
                // if a user used all their attempts - throw an error
                if (attemptsUsed >= MAX_ATTEMPTS)
                {
                    throw new InvalidOperationException("Max attempt limit is reached.", new Exception($"User id: {triedWord.UserId}."));
                }
                // if no attempts were used - we want to update the streaks
                if (attemptsUsed == 0)
                {
                    // ASSUMPTION: a streak is always created for a user when they register, so we can assume that a streak exists for the current user
                    var streak = await dbContext.Streaks.FirstAsync(s => s.UserId == triedWord.UserId);
                    // soon after a user registers, their longest streak is 0, so we want to update the streak to 1 in that case
                    if (streak.LongestStreak == 0)
                    {
                        streak.CurrentStreak = 1;
                        streak.LongestStreak = 1;
                        streak.LastModifiedUTC = submissionTime;

                        dbContext.Streaks.Update(streak); 
                    }

                    // if more than one day has passed since the last submission - reset the streak
                    else if (streak.LastModifiedUTC.Date != submissionTime.AddDays(-1).Date)
                    {
                        streak.CurrentStreak = 1;
                        streak.LastModifiedUTC = submissionTime; 
                        // longest streak stays unchanged
                    }
                    // in all other cases - increase the current streak and update the longest streak if needed
                    else
                    {
                        streak.CurrentStreak += 1; 

                        // if updated streak is greater than the existing longest streak - update the longest streak
                        if (streak.CurrentStreak > streak.LongestStreak)
                        {
                            streak.LongestStreak = streak.CurrentStreak;
                        }
                    }
                }
                // add a new tried word 
                dbContext.TriedWords.Add(triedWord);
                // persist all changes tracked by the db context to the database
                await dbContext.SaveChangesAsync();

                // if the word isn't correct - return early by only saving the word without determining a winner
                if (!triedWord.IsCorrect)
                {
                    // make sure the word is saved 
                    await transaction.CommitAsync();
                    // return false - indicating we saved the word successfully but the daily round isn't finished yet
                    return false;  
                }

                // NOTE: when the word is correct we want to make sure the tried word is saved AND we set a winner (we want to do that as a single transaction). So, if the guess was correct and we were able to save the word, but the winner couldn't be set - roll back the whole transaction. 

                // Only set the winner while the round is still open and has no winner.
                int affectedRows = await dbContext.DailyRounds
                    .Where(d => d.Id == triedWord.DailyRoundId)
                    .Where(d => d.WinnerUserId == null &&
                                d.StartsAtUTC <= submissionTime &&
                                d.EndsAtUTC > submissionTime)
                    .ExecuteUpdateAsync(setters =>
                    {
                        setters.SetProperty(
                            p => p.WinnerUserId,
                            p => triedWord.UserId);
                        setters.SetProperty(
                            p => p.WonAtUTC,
                            p => submissionTime);
                    });

                // if the number of affected rows is 0 (this might happen if the second transaction fails to execute because it can't override a daily round which already has a winner (from the first transaction)) 
                if (affectedRows == 0)
                {
                    throw new InvalidOperationException("There's already a winner for the current daily round. No new submissions will be accepted.");
                }

                // update the current balance and transactions for the current user and store them in cache
                await balanceService.DepositAsync(dbContext, triedWord.UserId); 

                // commit a transaction
                await transaction.CommitAsync();
            }
            catch (InvalidOperationException)
            {
                await transaction.RollbackAsync();
                throw; 
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw; 
            }

            return true;
        }

        private async Task<string> GetCachedWordAsync(int dailyRoundId)
        {
            // question: why cachedWord is nullable? I thought if cache doesn't have it yet, then it's created on the fly and returned, otherwise, if it exists in cache, then it's returned. So, how can it be null?
            // answer: cachedWord is nullable because the cache may not have the guessed word yet, and the database query to retrieve the guessed word may return null if the daily round does not exist or if there is no associated word for that daily round. In such cases, cachedWord will be null, and we need to handle that scenario appropriately in our code.
            string cachedWord = await cache.GetOrCreateAsync($"{GUESSED_WORD_CACHE_KEY}__DAILY_ROUND_{dailyRoundId}", async entry =>
            {
                // set the expiration options
                MemoryCacheEntryOptions options = new MemoryCacheEntryOptions()
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(9)
                };

                // apply the options
                entry.SetOptions(options); 

                using var dbContext = await dbContextFactory.CreateDbContextAsync();
                // extract the guessed word from the db
                Word guessedWord = dbContext.DailyRounds.AsNoTracking().Where(d => d.Id == dailyRoundId).Select(d => d.Word).First();
                // by returning you store the guessed word in cache, and next time you're extracting the word from cache
                return guessedWord.Text;
            }) ?? throw new Exception("Failed to extract the guessed word.", new Exception("It's not found in cache or database."));

            return cachedWord;
        }
    }
}