using GuessAWord.Data.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace GuessAWord.Data.Entities
{
    public class BalanceTransaction
    {
        public int Id { get; set; }

        public OperationType OperationType { get; set; }
        public DateTimeOffset CreatedAtUTC { get; set; } = DateTimeOffset.UtcNow; 

        // amount to deposit / withdraw (this is NOT a balance)
        public decimal Amount { get; set; }
        public decimal BalanceBefore { get; set; }
        public decimal BalanceAfter { get; set; }
        public string UserId { get; set; }
        public virtual ApplicationUser User { get; set; }
        public int DailyRoundId { get; set; }
        public virtual DailyRound DailyRound { get; set; }
    }
}
