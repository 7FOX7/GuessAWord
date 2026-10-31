using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.Entities
{
    public class DailyRound
    {
        public int Id { get; set; }
        public DateOnly RoundDateUTC { get; set; }
        public DateTimeOffset StartsAtUTC { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset EndsAtUTC { get; set; } = DateTimeOffset.UtcNow.AddDays(1); 
        public int WordId { get; set; }
        public virtual Word Word { get; set; }
        public string? WinnerUserId { get; set; }
        public virtual ApplicationUser? WinnerUser { get; set; }
        public DateTimeOffset? WonAtUTC { get; set; }
        public virtual ICollection<TriedWord> TriedWords { get; set; } = new List<TriedWord>();
        public virtual ICollection<BalanceTransaction> BalanceTransactions { get; set; } = new List<BalanceTransaction>();
    }
}
