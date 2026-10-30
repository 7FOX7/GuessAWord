using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Tests.Fixtures;
using GuessAWord.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Web;

namespace GuessAWord.Tests.ProtectedPageAccessAndLocalLogin
{
    public class ProtectedPageAccessAndLocalLogin : IClassFixture<HostFixture>
    {
        private readonly IHost host;

        public ProtectedPageAccessAndLocalLogin(HostFixture hostFixture) 
        {
            this.host = hostFixture.Host;
        }

        [Fact] 
        public async Task AccessPublicEndpoint()
        {
            // start the server host before getting a client
            await host.StartAsync();
            HttpClient client = host.GetTestServer().CreateClient();

            var response = await client.GetAsync("/Home");
            string message = await response.Content.ReadAsStringAsync();
            // server is expected to return the full path
            Assert.Equal("/Home", message);  
        }

        [Fact]
        public async Task AccessSecuredEndpoint()
        {
            const string USERNAME = "testuser";
            const string EMAIL = "testemail@gmail.com";
            // make sure password is complex enough, otherwise validation will fail when creating a user
            const string PASSWORD = "testpasswordT123*";

            // start the server host before getting a client
            await host.StartAsync();
            HttpClient client = host.GetTestServer().CreateClient();

            // create a new scope
            using var scope = host.Services.CreateScope();
            // create an instance of a db context for the current scope
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await dbContext.Database.MigrateAsync();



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

            // an anonymous request is rejected by the endpoint
            var response = await client.GetAsync("/Account/Auth");

            // make sure a user doen't have access to the endpoint
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

            // sign in through the request pipeline so SignInManager has an HttpContext
            // and can issue the authentication cookie used by subsequent requests.
            using var loginContent = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["username"] = USERNAME,
                ["password"] = PASSWORD
            });

            // sign in a user through the request pipeline
            var signInResponse = await client.PostAsync("/Account/Login", loginContent);
            // make sure sign in was successful
            Assert.Equal(HttpStatusCode.OK, signInResponse.StatusCode);
            client.DefaultRequestHeaders.Add("Cookie", string.Join("; ", signInResponse.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';', 2)[0])));

            // an authorized request is approved by the endpoint
            var response2 = await client.GetAsync("/Account/Auth");
            Assert.Equal(HttpStatusCode.OK, response2.StatusCode);

            // log out a user through the request pipeline
            var signOutResponse = await client.PostAsync("/Account/Logout", content: null);
            Assert.Equal(HttpStatusCode.OK, signOutResponse.StatusCode);
            client.DefaultRequestHeaders.Remove("Cookie");

            // an anonymous request is rejected by the endpoint
            var response3 = await client.GetAsync("/Account/Auth");
            Assert.Equal(HttpStatusCode.Unauthorized, response3.StatusCode);
        }
    }
}
