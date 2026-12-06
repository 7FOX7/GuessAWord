using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.WordRetrievalService.CustomTypes
{
    internal interface IOutput
    {
        string[] Words { get; set; }
        string[] Categories { get; set; }
    }
}
