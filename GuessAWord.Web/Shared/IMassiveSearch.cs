namespace GuessAWord.Web.Shared
{
    internal interface IMassiveSearch<T> where T : class
    {
        // will be storing results from search
        List<T> Results { get; }
        // limit - the max values we want to store in Results
        void Search(string input, int limit = int.MaxValue);
        // clear all the results
        void Reset(); 
    }

    internal interface IMassiveSearchAsync<T> where T : class
    {
        // will be storing results from search
        List<T> Results { get; }
        // limit - the max values we want to store in Results
        Task SearchAsync(string input, int limit = int.MaxValue);
        // clear all the results
        void Reset();
    }
}
