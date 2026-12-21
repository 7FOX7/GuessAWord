using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.Entities
{
    public class ApplicationUser : IdentityUser
    {
        // 1:1
        public virtual Wallet Wallet { get; set; } = new Wallet() { UserId = string.Empty };
        public virtual Streak Streak { get; set; } = new Streak() { UserId = string.Empty };
        
        // 1:M 
        public virtual ICollection<TriedWord> TriedWords { get; set; } = new List<TriedWord>();
        public virtual ICollection<DailyRound> DailyRounds { get; set; } = new List<DailyRound>(); 
        public virtual ICollection<BalanceTransaction> BalanceTransactions { get; set; } = new List<BalanceTransaction>();
        // check configuration for Reaction entity for more details
        public virtual ICollection<Reaction> Reactions { get; set; } = new List<Reaction>();  
        // for preventing multiple concurrent operations for the same user
        public int LockVersion { get; set; }
        // will be storing a date/time when a user was last active (= making something in our app)
        public DateTimeOffset LastActivity { get; set; }
    }
}
