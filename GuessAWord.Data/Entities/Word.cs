using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.Entities
{
    public class Word
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty; 

        // NOTE: month index and year index don't have any game-related functionality behind them. they're used purely to avoid adding new words for the current month and year to the database in a circumstance we restart the service. this will help us to encofrce adding a new batch of words once a month

        // index of a month when a word was added
        public int MonthIndex { get; set; }

        // index of a year when a word was added
        public int YearIndex { get; set; }
        public virtual DailyRound DailyRound { get; set; }
    }
}
