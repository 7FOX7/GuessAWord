namespace GuessAWord.Web.Services
{
    // Explanation of a notification service

    // Update(key, T value) will be called to trigger a certain notification. 'key' serves as a name of the notification you want to create. For example the name be might 'dailyRoundNotification' 'rewardReceivedNotification' 'userSignInNotification', etc. 'value' is what you receive from the notification

    // Type 'T'  passed to the notification service is WHAT we expect to receive when the notification is triggered. For example, when a new daily round starts, we want to pass the daily round record to razor pages to then update the UI => T is a daily round record which subscribers receive from the notification service
    internal class NotifyService<T>
    {
        public async Task Update(string key, T value)
        {
            if (Notify != null)
            {
                await Notify.Invoke(key, value);
            }
        }

        public event Func<string, T, Task>? Notify; 
    }
}
