namespace GuessAWord.Data.Entities
{
    public class LetterHint
    {
        public int Id { get; set; }
        // represents the position at which the letter will be revealed
        public int Position { get; set; }
        public string Letter { get; set; } = string.Empty;
        // at what time a letter will be revealed
        public DateTimeOffset RevealAtUTC { get; set; }
        public int DailyRoundId { get; set; }
        public virtual DailyRound DailyRound { get; set; }
    }
}
