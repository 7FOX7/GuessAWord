using GuessAWord.Data;
using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Tests.DailyRoundRetrieval
{
    public class DailyRoundRetrieval : IClassFixture<HostFixture>
    {
        private readonly IHost host;

        public DailyRoundRetrieval(HostFixture hostFixture)
        {
            host = hostFixture.Host; 
        }

        [Fact]
        public async Task EnsureDailyRecordCreated()
        {
            // create a scope to ensure we get a new instance of services (like db context). this is necessary when you have several methods using db context that execute simultaniously
            using var scope = host.Services.CreateScope();

            var dbContext = await PrepareDbContextAsync(scope); 

            // ONLY now, after adding a new word you can try to create a daily round
            // create a daily record
            var dailyRound = await Ensurer.DailyRoundCreated(dbContext, DateOnly.Parse(DateTime.UtcNow.ToShortDateString()));
            
            Assert.NotNull(dailyRound);
            // expect id of a word we just inserted to be 1
            Assert.Equal(1, dailyRound.WordId); 
        }

        [Fact]
        public async Task EnsureNoDuplicateDailyRecords()
        {
            // create a scope to ensure we get a new instance of services (like db context). this is necessary when you have several methods using db context that execute simultaniously
            using var scope = host.Services.CreateScope();

            var dbContext = await PrepareDbContextAsync(scope);

            // ONLY now, after adding a new word you can try to create a daily round
            // create a daily record
            var dailyRound = await Ensurer.DailyRoundCreated(dbContext, DateOnly.Parse(DateTime.UtcNow.ToShortDateString()));

            Assert.NotNull(dailyRound);
            // expect id of a word we just inserted to be 1
            Assert.Equal(1, dailyRound.WordId);

            // try to add a new daily round for the same date - should return the same daily round
            var duplicateDailyRound1 = await Ensurer.DailyRoundCreated(dbContext, DateOnly.Parse(DateTime.UtcNow.ToShortDateString()));

            Assert.NotNull(duplicateDailyRound1);
            // expect the same word id
            Assert.Equal(dailyRound.WordId, duplicateDailyRound1.WordId);

            // try another create
            var duplicateDailyRound2 = await Ensurer.DailyRoundCreated(dbContext, DateOnly.Parse(DateTime.UtcNow.ToShortDateString()));

            Assert.NotNull(duplicateDailyRound2);
            // expect the same word id
            Assert.Equal(dailyRound.WordId, duplicateDailyRound2.WordId);

            // verify the number of rows
            Assert.Equal(1, dbContext.DailyRounds.Count());
            // even though we called the method 3 times - there'll be only one daily round for a certain date
            Assert.NotEqual(3, dbContext.DailyRounds.Count()); 
        }

        private static async Task<ApplicationDbContext> PrepareDbContextAsync(IServiceScope scope)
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
