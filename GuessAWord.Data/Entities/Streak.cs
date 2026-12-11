using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.Entities
{
    public class Streak
    {
        public int Id { get; set; }
        // will be storing the date when CurrentStreak is last modified
        public DateTimeOffset LastModifiedUTC { get; set; }
        public int CurrentStreak { get; set; }
        public int LongestStreak { get; set; }
        public required string UserId { get; set; }
        public virtual ApplicationUser User { get; set; }
    }
}
