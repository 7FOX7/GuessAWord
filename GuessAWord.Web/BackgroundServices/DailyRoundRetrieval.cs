using GuessAWord.Data;
using GuessAWord.Data.Contexts;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace GuessAWord.Web.BackgroundServices
{
    internal class DailyRoundRetrieval(IDbContextFactory<ApplicationDbContext> dbContextFactory) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken: stoppingToken);
            // fire-and-forget job will be executed every time we restart a web application (this is to ensure we have a daily round record available)

            // question: should I use ToLongDateString() for a more precise date format? or is ToShortDateString() enough?
            // answer: ToShortDateString() is enough for this purpose, as it provides a concise representation of the date without the time component. It will return a string in the format "MM/dd/yyyy" (or the equivalent format based on the current culture), which is sufficient for creating a DailyRound record based on the current date. Using ToLongDateString() would include additional information such as the day of the week and the full month name, which is not necessary for this use case.
            BackgroundJob.Enqueue(() => Ensurer.DailyRoundCreated(dbContext, DateOnly.Parse(DateTime.UtcNow.ToShortDateString())));
            // will run every midnight
            RecurringJob.AddOrUpdate("ensureDailyRoundCreated", () => Ensurer.DailyRoundCreated(dbContext, DateOnly.Parse(DateTime.UtcNow.ToShortDateString())), Cron.Daily); 
        }
    }
}
