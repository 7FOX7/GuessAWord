using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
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
                // get a random letter index
                int randomIndex = GetRandomLetterIndex(word, null);
                BackgroundJob.Schedule(() => RevealLetterAsync(word[randomIndex], dailyRound.Id), TimeSpan.FromHours(9));
                // make sure the next letter revealed isn't the same letter you already revealed
                BackgroundJob.Schedule(() => RevealLetterAsync(word[GetRandomLetterIndex(word, randomIndex)], dailyRound.Id), TimeSpan.FromHours(18));
            }
            catch (ArgumentNullException ex)
            {
                logger.LogError("Argument Null Exception: {exception}", GetFormattedExceptionMessage(ex));
            }
            catch (Exception ex)
            {
                logger.LogError("Something went wrong while scheduling letter reveals: {exception}", GetFormattedExceptionMessage(ex));
            }
        }

        [Queue(QUEUE_REVEAL_LETTER)]
        private async Task RevealLetterAsync(char letter, int dailyRoundId)
        {
            var notifyService = serviceProvider.GetRequiredService<NotifyService<char>>();

            try
            {
                // check if the round is already finished
                using var dbContext = await dbContextFactory.CreateDbContextAsync();

                string? winnerUserId = (await dbContext.DailyRounds.AsNoTracking().FirstAsync(d => d.Id == dailyRoundId)).WinnerUserId; 

                // we want to make sure we send hints only when the round is not finished yet
                if (winnerUserId is null)
                {
                    await notifyService.Update("letterReveal", letter);
                    logger.LogInformation("A reveal letter was send successfully"); 
                }
            }
            catch (Exception ex)
            {
                logger.LogError("Something went wrong while revealing a letter: {exception}", GetFormattedExceptionMessage(ex)); 
            }
        }

        private static int GetRandomLetterIndex(string word, int? avoidIndex)
        {
            if (string.IsNullOrEmpty(word))
            {
                ArgumentNullException.ThrowIfNullOrEmpty(nameof(word)); 
            }

            int randomIndex = new Random().Next(word.Length - 1);
            // if we have a letter index we don't want to reveal again
            if (avoidIndex.HasValue)
            {
                // make sure you don't reveal a letter at the same index
                while (randomIndex == avoidIndex)
                {
                    randomIndex = new Random().Next(word.Length - 1);
                }
            }

            return randomIndex; 
        }
    }
}
