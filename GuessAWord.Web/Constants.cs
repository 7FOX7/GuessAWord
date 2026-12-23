using Bit.BlazorUI;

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

        public static readonly int MAX_LETTER_HINTS = 2; 

        // hangfire queues
        public const string QUEUE_RETRIEVE_DAILY_ROUND = "retrieve-daily-round";
        public const string QUEUE_REVEAL_LETTER = "reveal-letter";
        public const string QUEUE_UPDATE_ONLINE_PLAYERS = "update-online-players";

        // determines what country codes will be displayed when a user is registering / signing in with a phone number
        public static readonly ICollection<BitCountry> PREFERRED_COUNTRIES =
        [
            BitCountries.AntiguaAndBarbuda,
            BitCountries.Anguilla, 
            BitCountries.AmericanSamoa, 
            BitCountries.Barbados, 
            BitCountries.Benin, 
            BitCountries.Bermuda, 
            BitCountries.Bahamas, 
            BitCountries.Canada, 
            BitCountries.IvoryCoast, 
            BitCountries.Dominica, 
            BitCountries.DominicanRepublic, 
            BitCountries.Grenada, 
            BitCountries.Guernsey, 
            BitCountries.Greece, 
            BitCountries.Guam, 
            BitCountries.IsleOfMan, 
            BitCountries.India, 
            BitCountries.Jersey, 
            BitCountries.Jamaica, 
            BitCountries.SaintKittsAndNevis, 
            BitCountries.CaymanIslands, 
            BitCountries.Kazakhstan, 
            BitCountries.SaintLucia, 
            BitCountries.NorthernMarianaIslands, 
            BitCountries.Montserrat, 
            BitCountries.Mexico, 
            BitCountries.Nigeria, 
            BitCountries.PuertoRico, 
            BitCountries.Russia, 
            BitCountries.TurksAndCaicosIslands, 
            BitCountries.Turkey, 
            BitCountries.TrinidadAndTobago, 
            BitCountries.UnitedStates, 
            BitCountries.SaintVincentAndTheGrenadines,
            BitCountries.Venezuela, 
            BitCountries.BritishVirginIslands, 
            BitCountries.USVirginIslands
        ];

        // a dummy mailbox assigned to users registering with their phone number 
        public static readonly string DUMMY_MAILBOX = "guessawordtemp.com";

        public static string GetFormattedExceptionMessage(Exception ex) => $"Exception Message: {ex.Message} | Inner Exception Message: {ex.InnerException?.Message} | Stack Trace: {ex.StackTrace}";

        public static readonly IReadOnlyList<string> CONTRIBUTION_COLORS = ["#eff2f5", "#aceebb", "#4ac26b", "#2da44e", "#116329"];

        public static readonly IReadOnlyList<int> CONTRIBUTION_THRESHOLDS = [1, (MAX_ATTEMPTS / 3), (MAX_ATTEMPTS / 2), (MAX_ATTEMPTS - 1)]; 

        // used to calculate online players (= currently using the app)
        public static readonly int LAST_ACTIVITY_THRESHOLD = -10;

        public static readonly int FIXED_ONLINE_PLAYERS_COUNT = 2;

        // how many top players to include
        public static readonly int TOP_PLAYERS_CAP = 50;

        public static readonly string DAILY_ROUND_RETRIEVAL_NOTIFY_KEY = "dailyRoundRetrieval"; 
    }
}