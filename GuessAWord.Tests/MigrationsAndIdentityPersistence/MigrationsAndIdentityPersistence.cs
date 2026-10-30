using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Tests.Fixtures;
using GuessAWord.Tests.Helpers;
using GuessAWord.Tests.MigrationsAndIdentityPersistence; 
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace GuessAWord.Tests.MigrationsAndIdentityPersistence
{
    public class MigrationsAndIdentityPersistence : IClassFixture<HostFixture>
    {
        private readonly IHost host;

        public MigrationsAndIdentityPersistence(HostFixture hostFixture)
        {
            this.host = hostFixture.Host;
        }

        // question: below you can see two methods where I create a scope, and access the db context from the scope. Now, as far as I know dbcontext is registered as a scoped service. so, my question is: will creating a new scope and accessing the db context from that scope create a new instance of the db context? 

        // answer: Yes, creating a new scope and accessing the DbContext from that scope will create a new instance of the DbContext. In ASP.NET Core, services registered with a scoped lifetime are created once per request (or per scope). When you create a new scope using `host.Services.CreateScope()`, it establishes a new lifetime scope for the services, and any scoped services resolved within that scope will be instantiated anew. Therefore, each time you create a new scope and resolve the DbContext, you will get a fresh instance of it.

        // question: does it mean I can execute two methods in parallel? as long as a new dbcontext instance is created? 
        // answer: Yes, you can execute two methods in parallel as long as each method creates its own scope and resolves a new instance of the DbContext. Since each DbContext instance is independent and operates within its own scope, they can safely run concurrently without interfering with each other. However, you should be cautious about potential database conflicts or race conditions if both methods are trying to modify the same data simultaneously.
        [Fact]
        public async Task ApplyMigrationsAndManageIdentity()
        {
            const string USERNAME = "testuser";
            const string EMAIL = "testemail@gmail.com";
            // make sure password is complex enough, otherwise validation will fail when creating a user
            const string PASSWORD = "testpasswordT123*";

            // create a new scope
            using var scope = host.Services.CreateScope();
            // create an instance of a db context for the current scope
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await dbContext.Database.MigrateAsync();

            bool migrationApplied = dbContext.Database.GetAppliedMigrations().Any();

            // make sure a migration was applied
            Assert.True(migrationApplied);
            Assert.Empty(await dbContext.Database.GetPendingMigrationsAsync());



            // -------------------
            // NOTE: copied directly from Blazor Web/Account/Pages/Register.razor "Register()" method
            // -------------------
            var user = AuthHelper.CreateUser();

            // create an instance of user manager for the current scope
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var userStore = scope.ServiceProvider.GetRequiredService<IUserStore<ApplicationUser>>(); 
            // attach username to 'user'
            await userStore.SetUserNameAsync(user, USERNAME, CancellationToken.None);

            var emailStore = AuthHelper.GetEmailStore(userManager, userStore);
            // attach email to 'user' 
            await emailStore.SetEmailAsync(user, EMAIL, CancellationToken.None); 

            // create a new user
            var resultCreate = await userManager.CreateAsync(user, PASSWORD);
            // make sure a user was created successfully
            Assert.True(resultCreate.Succeeded);

            // retrieve the user from the database
            ApplicationUser foundUser = await userManager.FindByNameAsync(USERNAME) ?? new ApplicationUser(); 

            // make sure the user was retrieved successfully
            Assert.Equal(USERNAME, foundUser.UserName);

            // delete the user
            var resultDelete = await userManager.DeleteAsync(foundUser);

            // make sure the user was deleted successfully
            Assert.True(resultDelete.Succeeded);

            // make sure the user was deleted from the database
            ApplicationUser? deletedUser = await userManager.FindByNameAsync(USERNAME); 

            // make sure the deleted user is null
            Assert.Null(deletedUser);
        }
    }
}
