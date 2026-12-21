using GuessAWord.Web.NotificationTypes;
using GuessAWord.Web.Services;
using Hangfire;
using static GuessAWord.Web.Constants; 

namespace GuessAWord.Web.BackgroundServices
{
    public class OnlinePlayersUpdate(OnlinePlayersService onlinePlayersService, NotifyService<OnlinePlayersNotification> notifyService, ILogger<OnlinePlayersUpdate> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            BackgroundJob.Enqueue(() => UpdateOnlinePlayersAsync());
            // question: how do I schedule a recurring job to run every 1 hour and 30 minutes? 
            // answer: Hangfire's Cron class does not provide a built-in method for scheduling jobs at intervals that are not whole hours or days. However, you can achieve this by using a custom cron expression. For a job that runs every 1 hour and 30 minutes, you can use the following cron expression: "0 */1 * * *" for every hour and then add a second job with the expression "30 */1 * * *" to run at the 30-minute mark of every hour. Alternatively, you can use a more advanced scheduling library or implement your own scheduling logic if you need more complex intervals.
            RecurringJob.AddOrUpdate("updateOnlinePlayersCount", () => UpdateOnlinePlayersAsync(), Cron.Hourly()); 
        }

        [Queue(QUEUE_UPDATE_ONLINE_PLAYERS)]
        public async Task UpdateOnlinePlayersAsync()
        {
            try
            {
                int onlineCount = await onlinePlayersService.GetOnlineCountAsync();

                await notifyService.Update("players-online", new OnlinePlayersNotification(onlineCount)); 
            }
            catch (Exception ex)
            {
                logger.LogWarning("Something went wrong while updating online players count: {exception}", GetFormattedExceptionMessage(ex));
            }
        }
    }
}
