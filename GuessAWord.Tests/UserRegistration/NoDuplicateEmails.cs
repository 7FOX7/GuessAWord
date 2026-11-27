using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Tests.Fixtures;
using GuessAWord.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Text;
using Xunit.Abstractions;

namespace GuessAWord.Tests.UserRegistration
{
    public class NoDuplicateEmails : IClassFixture<HostFixture>
    {
        private readonly IHost host;

        private readonly ITestOutputHelper output;

        public NoDuplicateEmails(HostFixture hostFixture, ITestOutputHelper output)
        {
            host = hostFixture.Host;
            this.output = output;
        }

        [Fact]
        public async Task Test1()
        {
            using var scope = host.Services.CreateScope();

            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await dbContext.Database.MigrateAsync();

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var userStore = scope.ServiceProvider.GetRequiredService<IUserStore<ApplicationUser>>();
            var emailStore = AuthHelper.GetEmailStore(userManager, userStore);

            // email will be shared between users
            string email = "user1@test.com";
            // create the first user
            var user1 = AuthHelper.CreateUser();

            await emailStore.SetEmailAsync(user1, email, CancellationToken.None);
            await userStore.SetUserNameAsync(user1, "user1", CancellationToken.None);

            // add the first user
            var result1 = await userManager.CreateAsync(user1);

            Assert.True(result1.Succeeded);

            // create the second user
            var user2 = AuthHelper.CreateUser();
            // duplicate email
            await emailStore.SetEmailAsync(user2, email, CancellationToken.None);
            await userStore.SetUserNameAsync(user2, "user2", CancellationToken.None);

            // try to add a user with the duplicate email
            var result2 = await userManager.CreateAsync(user2);

            Assert.False(result2.Succeeded);

            // display an error
            output.WriteLine($"Error: {string.Join(", ", result2.Errors.Select(e => e.Description))}");
        }
    }
}
