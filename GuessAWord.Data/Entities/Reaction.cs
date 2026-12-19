using GuessAWord.Data.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.Entities
{
    public class Reaction
    {
        public int Id { get; set; }
        public ReactionType ReactionType { get; set; }
        public required string UserId { get; set; }
        public virtual ApplicationUser User { get; set; }
        public required int TriedWordId { get; set; }
        public virtual TriedWord TriedWord { get; set; }
    }
}
