using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.Entities
{
    public class Wallet
    {
        public int Id { get; set; }
        public decimal CurrentBalance { get; set; }
        public required string UserId { get; set; }
        public virtual ApplicationUser User { get; set; }
    }
}
