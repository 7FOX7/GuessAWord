namespace GuessAWord.Web.NotificationTypes
{
    public sealed record LetterRevealNotification(int DailyRoundId, int Index, char Letter);
}
