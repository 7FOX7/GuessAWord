using GuessAWord.Data;
using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Web.Services;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Polly;
using static GuessAWord.Web.Constants; 

namespace GuessAWord.Web.BackgroundServices
{
    internal class DailyRoundRetrieval(IDbContextFactory<ApplicationDbContext> dbContextFactory, IServiceProvider serviceProvider, ILogger<DailyRoundRetrieval> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("Hangfire jobs started successfully!");
            // question: if I create a dbcontext here, will it always be the same instance of the dbcontext until we restart the host? 
            // answer: Yes, you are correct. ExecuteAsync is called only once when the background service is first started, and it will not be called again until the background service is restarted (e.g., on host restart). Therefore, the DbContext instance created in ExecuteAsync will be the same instance passed to the Ensurer.DailyRoundCreated method during that execution of the background service. However, if the background service is restarted, a new instance of the DbContext will be created when ExecuteAsync is called again.

            // fire-and-forget job will be executed every time we restart a web application (this is to ensure we have a daily round record available)
            BackgroundJob.Enqueue(() => RetrieveDailyRound());
            // will run every midnight
            RecurringJob.AddOrUpdate("ensureDailyRoundCreated", () => RetrieveDailyRound(), Cron.Daily); 
        }

        [Queue(QUEUE_RETRIEVE_DAILY_ROUND)]
        [AutomaticRetry(Attempts = 5, DelaysInSeconds = [10])]
        public async Task RetrieveDailyRound()
        {
            DailyRound? dailyRound;

            try
            {
                // get the notify service
                var notifyService = serviceProvider.GetRequiredService<NotifyService<DailyRound>>();
                dailyRound = await GetDailyRoundAsync();
                // call the Update() method and pass a new daily round
                await notifyService.Update(DAILY_ROUND_RETRIEVAL_NOTIFY_KEY, dailyRound);
            }
            catch (Exception ex)
            {
                // log the exception
                logger.LogError("Something went wrong while retrieving a Daily Round: {exception}", GetFormattedExceptionMessage(ex));
                // re-throw the exception to ensure that Hangfire will retry the job according to its retry policy. If we don't re-throw, Hangfire will consider the job as successfully completed and won't retry it.
                throw; 
            }

            // schedule letter reveals for the daily round in its own try-catch block, so if scheduling letter reveals fails, it won't affect the daily round retrieval job
            try
            {
                var letterRevealService = serviceProvider.GetRequiredService<LetterRevealService>();
                // schedule letter reveals
                await letterRevealService.ScheduleLetterReveals(dailyRound);
            }
            catch (Exception ex)
            {
                // log the exception
                logger.LogError("Something went wrong while scheduling letter reveals for daily round {DailyRoundId}. {exception}", dailyRound.Id, GetFormattedExceptionMessage(ex));
                // re-throw the exception to ensure that Hangfire will retry the job according to its retry policy. If we don't re-throw, Hangfire will consider the job as successfully completed and won't retry it.
                throw;
            }
        }

        private async Task<DailyRound> GetDailyRoundAsync()
        {
            // extract the resilience pipeline from the service provider directly because we can't inject the resilience pipeline without using the key
            var resiliencePipeline = serviceProvider.GetRequiredKeyedService<ResiliencePipeline>("webResiliencePipeline");

            var dailyRound = await resiliencePipeline.ExecuteAsync(async token =>
            {
                // this will give us a scoped dbContext which is created from a singleton dbContextFactory service
                // NOTE: don't forget to dispose of the dbContext after using it. DbContextFacotry doesn't manage the lifetime of the DbContext instances it creates, so it's important to dispose of them when they are no longer needed to free up resources and avoid potential memory leaks.
                using var dbContext = await dbContextFactory.CreateDbContextAsync(token);

                // question: should I use ToLongDateString() for a more precise date format? or is ToShortDateString() enough?
                // answer: ToShortDateString() is enough for this purpose, as it provides a concise representation of the date without the time component. It will return a string in the format "MM/dd/yyyy" (or the equivalent format based on the current culture), which is sufficient for creating a DailyRound record based on the current date. Using ToLongDateString() would include additional information such as the day of the week and the full month name, which is not necessary for this use case.
                var dailyRound = await Ensurer.DailyRoundCreated(dbContext, DateOnly.Parse(DateTime.UtcNow.ToShortDateString()));

                return dailyRound; 
            });

            return dailyRound ?? throw new Exception("Daily round is null."); 
        }
    }
}
