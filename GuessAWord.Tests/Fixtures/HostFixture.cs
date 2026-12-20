using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Tests.Helpers;
using GuessAWord.Web.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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

                    string conString = DatabaseConnectionHelper.GetConnectionString(databaseName); 

                    // Question: with DbContextFactory registered, am I able to resolve DbContext individually (without using the factory) in my tests?
                    // answer: yes, you can still resolve the DbContext directly in your tests. The DbContextFactory is just an additional way to create instances of the DbContext, but it doesn't prevent you from resolving the DbContext directly from the DI container. However, using the factory is recommended when you need to create multiple instances of the DbContext in a single scope or when you want to control the lifetime of the DbContext more explicitly.
                    services.AddDbContextFactory<ApplicationDbContext>(options =>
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

                    // TODO: 'ReactionService' takes more than one parameter in its constructor, I have to think about how to register it properly in the DI container, so I could then test its methods

                    // services.AddSingleton<ReactionService>(); 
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
