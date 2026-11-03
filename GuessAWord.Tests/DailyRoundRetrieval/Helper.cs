using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Tests.DailyRoundRetrieval
{
    public static class Helper
    {
        public static async Task<ApplicationDbContext> PrepareDbContextAsync(IServiceScope scope)
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await dbContext.Database.MigrateAsync();

            // FIRST: ensure there's a word existing in 'Words' otherwise, we word id will be null and throw an exception
            dbContext.Words.Add(new Word
            {
                Text = "cow",
                MonthIndex = 11,
                YearIndex = 2026
            });

            await dbContext.SaveChangesAsync();

            return dbContext;
        }
    }
}
