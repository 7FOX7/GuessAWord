namespace GuessAWord.Web.Shared
{
    internal interface IDataPopulation<in T>
    {
        // the primary method for pupulating the data
        // - dataSpecifier - what will help us populate the data properly
        Task PopulateAsync(T dataSpecifier); 
    }
}
