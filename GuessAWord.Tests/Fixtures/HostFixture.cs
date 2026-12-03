using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Web.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace GuessAWord.Tests.Fixtures
{
    public class HostFixture : IDisposable
    {
        // question: I want to create a host builder that will be used to create a web host for testing purposes. What I want to test is the access to protected pages and local login functionality. I know what kind of services I need to register but I'm not sure how to protect certain endpoints to make sure that only authenticated users can access them. How can I achieve this? In ASP.NET Core (Blazor app) that's done by using the [Authorize] attribute on the page or component. But how can I achieve this in a test project? Also consider we don't have pages in the test project, so how can we secure certain endpoints in the test project (or how it's usually done in a test project if that's not an endpoint)? 

        // answer: In a test project, you can simulate the behavior of protected endpoints by creating a test server and configuring the authentication and authorization middleware. You can use the `TestServer` class from the `Microsoft.AspNetCore.TestHost` namespace to create an in-memory server that hosts your application. 
        public IHost Host { get; private set; }

        public HostFixture()
        {
            HostBuilder hostBuilder = new HostBuilder();

            hostBuilder.ConfigureWebHost(webHost =>
            {
                webHost.UseTestServer();

                webHost.ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddAuthentication()
                        .AddCookie(IdentityConstants.ApplicationScheme);
                    services.AddAuthorization();

                    // SQL Server migrations need a SQL Server database, isolated from application data.
                    var databaseName = $"GuessAWord_Test_{Guid.NewGuid():N}";

                    // Environment is ubuntu machine - we're trying to access connection string from its environment. That connection string won't be available when we run tests locally
                    string? testConString = Environment.GetEnvironmentVariable("GUESSAWORD_TEST_CONNECTION_STRING"); 

                    var conString = string.IsNullOrEmpty(testConString) ? $@"Server=(localdb)\MSSQLLocalDB;Database={databaseName};Integrated Security=true;TrustServerCertificate=true" : string.Join(";", [testConString, $"Database={databaseName}"]);

                    // NOTE: keep the database for now. it'll be necessary to have one when we'll be using a UserManager service to create / login a user (those operations require a sort of database schema which is created after applying migrations)
                    services.AddDbContext<ApplicationDbContext>(options =>
                    {
                        options.UseSqlServer(conString);
                    });

                    services.AddIdentityCore<ApplicationUser>(options =>
                    {
                        options.SignIn.RequireConfirmedEmail = false;
                        options.SignIn.RequireConfirmedAccount = false; 
                        options.Stores.SchemaVersion = IdentitySchemaVersions.Version1;

                        options.User.RequireUniqueEmail = true; 
                    })
                    .AddEntityFrameworkStores<ApplicationDbContext>()
                    .AddSignInManager()
                    // add this to be able to generate phone tokens when changing a phone number => `GenerateChangePhoneNumberTokenAsync()` will throw an error if you don't call `.AddDefaultTokenProviders()`
                    .AddDefaultTokenProviders()
                    .AddUserValidator<UniquePhoneNumberValidator>();
                });

                // add authentication middlewares
                webHost.Configure(app =>
                {
                    app.UseRouting();
                    app.UseAuthentication();
                    app.UseAuthorization();

                    // .UseEndpoints() must be preceded by .UseRouting()
                    app.UseEndpoints(endpoints =>
                    {
                        // public endpoints (can be accessed by anyone - don't require authentication)
                        endpoints.MapGet("/Home", async context =>
                        {
                            await context.Response.WriteAsync(context.Request.Path.ToString(), Encoding.UTF8);
                        });

                        // create a group
                        var accountGroup = endpoints.MapGroup("/Account");
                        // login
                        accountGroup.MapPost("/Login", async (HttpContext context, SignInManager<ApplicationUser> signInManager) =>
                        {
                            var form = await context.Request.ReadFormAsync();
                            var result = await signInManager.PasswordSignInAsync(form["username"]!, form["password"]!, false, true);

                            return result.Succeeded ? Results.Ok() : Results.Unauthorized();
                        });
                        // logout
                        accountGroup.MapPost("/Logout", async (SignInManager<ApplicationUser> signInManager) =>
                        {
                            await signInManager.SignOutAsync();
                            return Results.Ok();
                        });

                        // private endpoints (can be accessed only by authenticated users)
                        accountGroup.MapGet("/Auth", (HttpContext context, SignInManager<ApplicationUser> signInManager) =>
                        {
                            return signInManager.IsSignedIn(context.User) ? Results.Ok() : Results.Unauthorized();
                        });
                    });
                });
            });

            Host = hostBuilder.Build();
        }

        public void Dispose()
        {
            try
            {
                using var scope = Host.Services.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                dbContext.Database.EnsureDeleted();
            }
            finally
            {
                Host.Dispose();
            }
        }
    }
}
