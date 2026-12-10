using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Web.NotificationTypes;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using static GuessAWord.Web.Constants;

namespace GuessAWord.Web.Services
{
    public sealed class LetterRevealService(IDbContextFactory<ApplicationDbContext> dbContextFactory, IServiceProvider serviceProvider, ILogger<LetterRevealService> logger)
    {
        public async Task ScheduleLetterReveals(DailyRound dailyRound)
        {
            try
            {
                string word = dailyRound.Word.Text;
                // get random letter positions 
                var randomPositions = GetRandomPositions(word.Length, MAX_LETTER_HINTS);
                int[] revealTimes = [9, 18];

                using var dbContext = await dbContextFactory.CreateDbContextAsync();
                using var transaction = await dbContext.Database.BeginTransactionAsync(); 

                var hints = dbContext.LetterHints.AsNoTracking().Where(h => h.DailyRoundId == dailyRound.Id); 

                // assuming a daily round passed is a new daily round - it's expected there's no hints
                if (hints.Any())
                {
                    logger.LogWarning("There are already {count} hints for the daily round: {dailyRoundId}", hints.Count(), dailyRound.Id);
                    return; 
                }
                // will be storing hint ids which we will use to delete scheduled jobs (whose methods accept that hint id) in case of an exception
                List<int> hintIds = [];

                try
                {
                    for (int i = 0; i < MAX_LETTER_HINTS; i++)
                    {
                        var letterHint = dbContext.LetterHints.Add(
                            new LetterHint
                            {
                                Position = randomPositions[i],
                                Letter = word[randomPositions[i]].ToString(),
                                RevealAtUTC = dailyRound.StartsAtUTC.AddHours(revealTimes[i]),
                                DailyRoundId = dailyRound.Id
                            }
                        );

                        // call it inside the loop before scheduling the job, so hint id is populated with id that a database assigns to it after saving it
                        await dbContext.SaveChangesAsync();
                        hintIds.Add(letterHint.Entity.Id);
                        // schedule a job, so a letter hint is revealed at its reveal time
                        // also, get the job's id, so we could then reference it

                        // question: if the `RevealLetterAsync` fails its max retry attempts, will the `Background.Schedule` job throw an exception thus rolling back the transaction and deleting all scheduled jobs for this daily round or not? 
                        // answer: No, the `BackgroundJob.Schedule` method does not throw an exception if the scheduled job fails after its maximum retry attempts. The scheduling of the job itself is a separate operation from the execution of the job. The `BackgroundJob.Schedule` method will successfully schedule the job, and it will return a job ID. If the scheduled job fails during execution (e.g., in `RevealLetterAsync`), Hangfire will handle the retries according to its configuration, but it will not affect the transaction or cause an exception to be thrown in the `ScheduleLetterReveals` method. Therefore, if you want to ensure that all scheduled jobs are deleted in case of an exception during scheduling, you should handle that logic explicitly in your code, as you are doing with the `HangfireService.DeleteExistingMethodJobs` call in the catch block.
                        BackgroundJob.Schedule(() => RevealLetterAsync(letterHint.Entity.Id), letterHint.Entity.RevealAtUTC - DateTimeOffset.UtcNow);
                    }

                    // on success commit a transaction
                    await transaction.CommitAsync(); 
                }
                catch (Exception)
                {
                    // rollback a transaction (discarding all hint rows)
                    await transaction.RollbackAsync();

                    try
                    {
                        // pass the queue to ensure enqueued jobs that match the queue are deleted
                        HangfireService.DeleteExistingMethodJobs(nameof(RevealLetterAsync), QUEUE_REVEAL_LETTER, hintIds);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError("Failed to clean up reveal jobs for daily round {DailyRoundId}. {exception}", dailyRound.Id, GetFormattedExceptionMessage(ex));
                    }

                    throw; 
                }
            }
            catch (Exception ex)
            {
                // when something goes wrong, for example, hints are not persisted to the database or jobs schedule fail - we want to let Hangfire to try to call this method again while making sure the code is in sync (for example, if no hints were saved to the database - there should not be any hint reveals scheduled; similarly, if hint reveals failed to schedule, we want to make sure there are no hints stored in the database)
                logger.LogError("Something went wrong while scheduling letter reveals for daily round {DailyRoundId}. {exception}", dailyRound.Id, GetFormattedExceptionMessage(ex));
                // re-throw the exception to ensure that Hangfire will retry the job according to its retry policy. If we don't re-throw, Hangfire will consider the job as successfully completed and won't retry it.
                throw; 
            }
        }

        [Queue(QUEUE_REVEAL_LETTER)]
        public async Task RevealLetterAsync(int hintId)
        {
            try
            {
                using var dbContext = await dbContextFactory.CreateDbContextAsync();
                using var transaction = await dbContext.Database.BeginTransactionAsync();

                // this will extract the hint that:
                // - hasn't been shown yet (h.RevealedAtUTC == null)
                // - for the round that hasn't been finished yet (h.DailyRound.WinnerUserId == null)
                var letterHint = await dbContext.LetterHints.AsNoTracking().Where(h => h.Id == hintId && h.RevealedAtUTC == null && h.DailyRound.WinnerUserId == null).SingleOrDefaultAsync(); 

                // if letter hint is missing - a hint won't be displayed
                if (letterHint is null)
                {
                    return;
                }

                try
                {
                    // mark the letter as 'revealed', so then we could display all revealed letters. those letters that weren't marked as 'revealed' won't be displayed 
                    letterHint.RevealedAtUTC = DateTimeOffset.UtcNow;
                    dbContext.LetterHints.Update(letterHint);
                    // save changes immediately. otherwise, they won't be persisted
                    await dbContext.SaveChangesAsync();

                    var notifyService = serviceProvider.GetRequiredService<NotifyService<LetterRevealNotification>>();

                    await notifyService.Update("letterReveal", new LetterRevealNotification(letterHint.DailyRoundId, letterHint.Position, letterHint.Letter[0]));
                    // commit a transaction only after the notification is sent successfully, so if the notification fails to send, the letter won't be marked as revealed
                    await transaction.CommitAsync();
                }
                catch (Exception)
                {
                    // rollback a transaction 
                    await transaction.RollbackAsync();
                    throw; 
                }
            }
            catch (Exception ex)
            {
                logger.LogError("Something went wrong while revealing hint {HintId}. {exception}", hintId, GetFormattedExceptionMessage(ex));
                // re-throw the exception to ensure that Hangfire will retry the job according to its retry policy. If we don't re-throw, Hangfire will consider the job as successfully completed and won't retry it.
                throw; 
            }
        }

        // create a test for this method
        private static int[] GetRandomPositions(int wordLength, int maxPositions)
        {
            List<int> randomPositions = []; 

            while (randomPositions.Count < maxPositions)
            {
                // get a random position
                int position = new Random().Next(wordLength);
                // we want to make sure all positions are unique
                if (randomPositions.Contains(position))
                {
                    continue; 
                }

                randomPositions.Add(position); 
            }

            return [.. randomPositions]; 
        }
    }
}
