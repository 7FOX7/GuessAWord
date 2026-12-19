using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.Entities
{
    public class TriedWord
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty; 
        public bool IsCorrect { get; set; }
        public DateTimeOffset TriedAtUTC { get; set; } = DateTimeOffset.UtcNow; 
        
        // for attempts - count how many user ids 
        public required string UserId { get; set; }
        public virtual ApplicationUser User { get; set; }

        // this will be used to refer to a certain date when a word was tried
        public int DailyRoundId { get; set; }
        public virtual DailyRound DailyRound { get; set; }
        // check configuration for Reaction entity for more details
        public virtual ICollection<Reaction> Reactions { get; set; } = new List<Reaction>();
    }
}
