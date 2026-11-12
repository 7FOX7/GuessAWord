namespace GuessAWord.Web
{
    public static class Constants
    {
        public static readonly int MAX_ATTEMPTS = 8;
        public static readonly string GUESSED_WORD_CACHE_KEY = "guessed-word";
        public static readonly int REWARD_AMOUNT = 50;

        // will be storing a user's current balance in cache which will be updated every time we deposit / withdraw
        public static readonly string USER_CURRENT_BALANCE_CACHE_KEY = "user-current-balance";

        // will be storing a user's transactions in cache which will be updated every time we deposit / withdraw
        public static readonly string USER_TRANSACTIONS_CACHE_KEY = "user-transactions";

        public static readonly int EMAIL_RESEND_DELAY = 90;

        // hangfire queue
        public const string QUEUE_RETRIEVE_DAILY_ROUND = "retrieve-daily-round"; 
    }
}