using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Tests
{
    public class MigrationsAndIdentityPersistence : IClassFixture<HostFixture>
    {
        private readonly IHost host;

        public MigrationsAndIdentityPersistence(HostFixture hostFixture)
        {
            this.host = hostFixture.Host;
        }

        [Fact]
        public async Task ApplyMigrations()
        {
            // create a new scope
            using var scope = host.Services.CreateScope();
            // create an instance of a db context for the current scope
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await dbContext.Database.MigrateAsync();
            
            bool migrationApplied = dbContext.Database.GetAppliedMigrations().Any();
            
            // make sure a migration was applied
            Assert.True(migrationApplied);
            Assert.Empty(await dbContext.Database.GetPendingMigrationsAsync());
        }
    }
}
