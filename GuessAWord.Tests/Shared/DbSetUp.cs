using GuessAWord.Data.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Tests.Shared
{
    public abstract class DbSetUp : IDbSetUp
    {
        // other classes are supposed to override this method because they will have different data to prepare for testing
        public abstract Task<bool> PrepareDataAsync(); 
    }
}
