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

namespace GuessAWord.Tests.UserRegistration
{
    public class NoDuplicatePhoneNumbers : IClassFixture<HostFixture>
    {
        private readonly IHost host;

        public NoDuplicatePhoneNumbers(HostFixture hostFixture)
        {
            host = hostFixture.Host;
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

            var existingUser = PhoneNumberService.FindUserByPhoneNumber(userManager, phoneNumber);

            Assert.NotNull(existingUser);
            // user's phone numbers are the same
            Assert.Equal(user2.PhoneNumber, existingUser.PhoneNumber);
            // but these are still different users - we just found a duplicate
            Assert.NotEqual(user2.UserName, existingUser.UserName);
            Assert.NotEqual(user2.Email, existingUser.Email);
        }
    }
}
