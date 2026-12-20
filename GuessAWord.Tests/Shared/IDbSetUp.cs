using GuessAWord.Data.Contexts;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Tests.Shared
{
    internal interface IDbSetUp
    {
        // this method will prepare the database with any necessary data for testing
        Task<bool> PrepareDataAsync(); 
    }
}
