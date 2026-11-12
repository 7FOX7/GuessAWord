using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.WordRetrievalService
{
    internal static class Constants
    {
        public readonly static int MAX_BATCH = 33;

        // hangfire queue
        public const string QUEUE_RETRIEVE_NEW_WORDS = "retrieve-new-words"; 
    }
}
