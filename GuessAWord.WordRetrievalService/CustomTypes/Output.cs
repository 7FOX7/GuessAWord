using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.WordRetrievalService.CustomTypes
{
    internal class Output : IOutput
    {
        public required string[] Words { get; set; } = [];
        public required string[] Categories { get; set; } = []; 
    }
}
