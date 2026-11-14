using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.WordRetrievalService
{
    internal static class Constants
    {
        public readonly static int MIN_BATCH = 32;

        public readonly static int MAX_BATCH = 38; 

        // hangfire queue
        public const string QUEUE_RETRIEVE_NEW_WORDS = "retrieve-new-words"; 
    }
}
