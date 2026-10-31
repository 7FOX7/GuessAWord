using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.Entities
{
    public class Word
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty; 

        // a word is enabled if it hasn't been guessed yet. the word is NOT enabled if it has been guessed
        public bool IsEnabled { get; set; }
        public virtual DailyRound DailyRound { get; set; } = new DailyRound(); 
    }
}
