using GuessAWord.Data;
using GuessAWord.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Tests.DailyRoundRetrieval
{
    public class EnsureDailyRecordCreated : IClassFixture<HostFixture>
    {
        private readonly IHost host;

        public EnsureDailyRecordCreated(HostFixture hostFixture)
        {
            host = hostFixture.Host;
        }

        [Fact]
        public async Task Test1()
        {
            // create a scope to ensure we get a new instance of services (like db context). this is necessary when you have several methods using db context that execute simultaniously
            using var scope = host.Services.CreateScope();

            var dbContext = await Helper.PrepareDbContextAsync(scope);

            // ONLY now, after adding a new word you can try to create a daily round
            // create a daily record
            var dailyRound = await Ensurer.DailyRoundCreated(dbContext, DateOnly.Parse(DateTime.UtcNow.ToShortDateString()));

            Assert.NotNull(dailyRound);
            // expect id of a word we just inserted to be 1
            Assert.Equal(1, dailyRound.WordId);
        }
    }
}
