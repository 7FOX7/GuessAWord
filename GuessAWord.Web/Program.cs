using GuessAWord.Web;
using GuessAWord.Web.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using GuessAWord.Data.Contexts; 
using GuessAWord.Web.Components.Account;
using Microsoft.AspNetCore.Components.Authorization;
using GuessAWord.Data.Entities;
using Hangfire;
using Polly;
using Polly.Retry;
using GuessAWord.Web.BackgroundServices;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

builder.Services.AddHostedService<DailyRoundRetrieval>();

// Add the SQL connection string from the Aspire-managed connection.
var connectionString = builder.Configuration.GetConnectionString("GuessAWord")
    ?? throw new InvalidOperationException("Connection string 'GuessAWord' was not found.");

// Add the SQL connection string from the Aspire-managed connection.
var hangfireConnectionString = builder.Configuration.GetConnectionString("Hangfire")
    ?? throw new InvalidOperationException("Connection string 'Hangfire' was not found.");

// Register a DbContext factory.
// NOTE: we're registering a DbContext factory instead of a DbContext because the DbContext is registered as a scoped service and Blazor Server components are registered as singleton services. The DbContext factory allows us to create a new instance of the DbContext when needed, which is required for singleton services like Blazor Server components.
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddOutputCache();

builder.Services.Configure<IdentityOptions>(options =>
{
    // password configuration
    options.Password.RequireDigit = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8;

    // set the lockout explicitly
    options.Lockout.MaxFailedAccessAttempts = 5; 

    // user configuration
    options.User.RequireUniqueEmail = true;
}); 

builder.Services.AddCascadingAuthenticationState();

builder.Services.AddScoped<IdentityRedirectManager>();

// IdentityRevalidatingAuthenticationStateProvider inherits from a class which inherits from AuthenticationStateProvider. So, "IdentityRevalidatingAuthenticationStateProvider" is an enhanced, 'Identity'-specific version of "AuthenticationStateProvider"

// question: what's an authentication state? 
// answer: An authentication state represents the current status of a user's authentication in an application. It indicates whether the user is authenticated (logged in) or not, and it may also include information about the user's identity, roles, and claims. In web applications, the authentication state is often used to control access to resources, display user-specific content, and manage user sessions.
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddGoogleOpenIdConnect(options =>
    {
        options.ClientId = Environment.GetEnvironmentVariable("Google-Client-Id--GuessAWord") ?? throw new InvalidOperationException("Google-Client-Id--GuessAWord was not found");
        options.ClientSecret = Environment.GetEnvironmentVariable("Google-Client-Secret--GuessAWord") ?? throw new InvalidOperationException("Google-Client-Secret--GuessAWord was not found");
    })
    // question: if I comment out the following line, will I be able to perform operations with cookies? For example, in IdentityRedirectManager, will I be able to use CookieBuilder to create a cookie? Or, it has nothing to do with that? 

    // answer: If you comment out the line `AddIdentityCookies()`, you will not be able to perform operations with cookies related to Identity. The `AddIdentityCookies()` method configures the cookie authentication for Identity, which is necessary for managing user sessions, sign-ins, and other cookie-based operations. Without it, the application won't have the necessary cookie authentication setup, and any attempts to create or manage cookies for Identity will likely fail.
    .AddIdentityCookies();


// the below code allows us to configure Identity options for the specified user (in this case ApplicationUser) and register the necessary services for Identity, including the DbContext for storing user data, the SignInManager for handling sign-in operations, and the default token providers for generating tokens for password resets, email confirmations, etc.

// .AddIdentityCore<>() is just a wrapper method inside of which we're registering other services related to Identity.
builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentitySendGridEmailSender>();

builder.Services.AddResiliencePipeline("webResiliencePipeline", config =>
{
    RetryStrategyOptions options = new RetryStrategyOptions
    {
        Delay = TimeSpan.FromSeconds(3),
        MaxRetryAttempts = 2,
        // set this to false to make sure 'Delay' is not affected
        UseJitter = false
    };

    config.AddRetry(options);
});

// set hangfire configuration
builder.Services.AddHangfire(config =>
{
    config
        .UseSqlServerStorage(hangfireConnectionString)
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseRecommendedSerializerSettings();
});

// register a hangfire server
builder.Services.AddHangfireServer();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization(); 

app.UseAntiforgery();

app.UseOutputCache();

app.MapStaticAssets();

// this middleware makes endpoints like /Home, /Counter, /Auth (the ones in the navigation bar) accessible (that is, without this middleware you won't be able to navigate to pages defined in App)
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapDefaultEndpoints();

// this will add the endpoints defined in the IdentityComponentsEndpointRouteBuilderExtensions.cs file, which includes endpoints for logging out, passkey creation, etc.
app.MapAdditionalIdentityEndpoints();

app.Run();