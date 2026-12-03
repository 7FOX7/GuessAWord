using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Tests.Fixtures;
using GuessAWord.Tests.Helpers;
using GuessAWord.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Text;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace GuessAWord.Tests.UserRegistration
{
    public class NoDuplicatePhoneNumbers : IClassFixture<HostFixture>
    {
        private readonly IHost host;

        private readonly ITestOutputHelper output;

        public NoDuplicatePhoneNumbers(HostFixture hostFixture, ITestOutputHelper output)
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
            var phoneNumberStore = AuthHelper.GetPhoneNumberStore(userManager, userStore);

            // phone number will be shared between users
            string phoneNumber = "+1234567890";
            string uniquePhoneNumber = "+1098765432"; 
            // create the first user
            var user1 = AuthHelper.CreateUser();

            await emailStore.SetEmailAsync(user1, "user1@test.com", CancellationToken.None);
            await userStore.SetUserNameAsync(user1, "user1", CancellationToken.None);
            await phoneNumberStore.SetPhoneNumberAsync(user1, phoneNumber, CancellationToken.None); 

            // add the first user
            var result1 = await userManager.CreateAsync(user1);
            Assert.True(result1.Succeeded);

            // create the second user
            var user2 = AuthHelper.CreateUser();

            await emailStore.SetEmailAsync(user2, "user2@test.com", CancellationToken.None);
            await userStore.SetUserNameAsync(user2, "user2", CancellationToken.None);
            // duplicate phone number
            await phoneNumberStore.SetPhoneNumberAsync(user2, phoneNumber, CancellationToken.None);

            Assert.NotNull(user2);

            // try to add the second user with a duplicate phone number
            var result2 = await userManager.CreateAsync(user2);
            Assert.False(result2.Succeeded);
            Assert.Contains("DuplicatePhoneNumber", result2.Errors.FirstOrDefault()?.Code);

            // change the second user's phone number so it's not a duplicate
            await phoneNumberStore.SetPhoneNumberAsync(user2, uniquePhoneNumber, CancellationToken.None);
            var result3 = await userManager.CreateAsync(user2);
            Assert.True(result3.Succeeded);

            // after registering the second user with a unique phone number - try to set change their phone number to a duplicate
            var token1 = await userManager.GenerateChangePhoneNumberTokenAsync(user2, phoneNumber);
            var result4 = await userManager.ChangePhoneNumberAsync(user2, phoneNumber, token1);
            Assert.False(result4.Succeeded);
            Assert.Contains("DuplicatePhoneNumber", result4.Errors.FirstOrDefault()?.Code);
        }
    }
}
