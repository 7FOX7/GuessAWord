using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data.Entities
{
    public class SourceWord
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty; 
        
        // index of a month when a word was added
        public int MonthIndex { get; set; }

        // index of a year when a word was added
        public int YearIndex { get; set; }
    }
}
