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
            string word = dailyRound.Word.Text;
            // get random letter positions 
            var randomPositions = GetRandomPositions(word.Length, MAX_LETTER_HINTS);
            int[] revealTimes = [9, 18];

            using var dbContext = await dbContextFactory.CreateDbContextAsync();
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var hints = dbContext.LetterHints.AsNoTracking().Where(h => h.DailyRoundId == dailyRound.Id); 

                // assuming a daily round passed is a new daily round - it's expected there's no hints
                if (hints.Any())
                {
                    throw new InvalidOperationException($"There are already {hints.Count()} hints for the daily round: {dailyRound.Id}"); 
                }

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

                    await dbContext.SaveChangesAsync();
                    
                    // schedule a job, so a letter hint is revealed at its reveal time
                    BackgroundJob.Schedule(() => RevealLetterAsync(letterHint.Entity.Id), letterHint.Entity.RevealAtUTC - DateTimeOffset.UtcNow); 
                }

                // commit the transaction when all letter hints are created and scheduled successfully. if any of the letter hints creation or scheduling fails, the transaction will be rolled back and no letter hints will be created
                await transaction.CommitAsync(); 
            }
            catch (InvalidOperationException ex)
            {
                logger.LogWarning("Invalid Operation Exception: {exception}", GetFormattedExceptionMessage(ex)); 
            }
            catch (Exception ex)
            {
                // roll back the transaction if any exception occurs during the letter hints creation or scheduling
                await transaction.RollbackAsync();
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

                // this will extract the hint that:
                // - hasn't been shown yet (h.RevealedAtUTC == null)
                // - for the round that hasn't been finished yet (h.DailyRound.WinnerUserId == null)
                var letterHint = await dbContext.LetterHints.AsNoTracking().Where(h => h.Id == hintId && h.RevealedAtUTC == null && h.DailyRound.WinnerUserId == null).SingleOrDefaultAsync(); 

                // if letter hint is missing - a hint won't be displayed
                if (letterHint is null)
                {
                    return;
                }

                // mark the letter as 'revealed', so then we could display all revealed letters. those letters that weren't marked as 'revealed' won't be displayed 
                letterHint.RevealedAtUTC = DateTimeOffset.UtcNow;
                dbContext.LetterHints.Update(letterHint);
                // save changes immediately. otherwise, they won't be persisted
                await dbContext.SaveChangesAsync();

                var notifyService = serviceProvider.GetRequiredService<NotifyService<LetterRevealNotification>>();

                await notifyService.Update("letterReveal", new LetterRevealNotification(letterHint.DailyRoundId, letterHint.Position, letterHint.Letter[0]));

                logger.LogInformation("A reveal letter was sent successfully for daily round {DailyRoundId} at position {Position}", letterHint.DailyRoundId, letterHint.Position);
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
