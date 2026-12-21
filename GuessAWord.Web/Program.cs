using Bit.BlazorUI;
using GuessAWord.Data.Contexts; 
using GuessAWord.Data.Entities;
using GuessAWord.Web.BackgroundServices;
using GuessAWord.Web.Components;
using GuessAWord.Web.Components.Account;
using GuessAWord.Web.NotificationTypes;
using GuessAWord.Web.Services;
using Hangfire;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Retry;
using static GuessAWord.Web.Constants;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

builder.Services.AddHostedService<DailyRoundRetrieval>();
builder.Services.AddHostedService<OnlinePlayersUpdate>(); 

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

// register a submission service which is the main service in handling word submissions and notifying other services on winning, round completion, etc.
builder.Services.AddSingleton<SubmissionService>();
// add memory cache (it's Redis alternative)
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<AttemptsService>(); 
builder.Services.AddSingleton<BalanceService>();
builder.Services.AddSingleton<ReactionService>();
builder.Services.AddSingleton<OnlinePlayersService>(); 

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
    .AddGitHub(options =>
    {
        options.ClientId = Environment.GetEnvironmentVariable("GitHub-Client-Id--GuessAWord") ?? throw new InvalidOperationException("GitHub-Client-Id--GuessAWord was not found");

        options.ClientSecret = Environment.GetEnvironmentVariable("GitHub-Client-Secret--GuessAWord") ?? throw new InvalidOperationException("GitHub-Client-Secret--GuessAWord was not found");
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
    .AddDefaultTokenProviders()
    .AddUserValidator<UniquePhoneNumberValidator>();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentitySendGridEmailSender>();
builder.Services.AddSingleton<SMSMessageService>(); 

// Register a custom notify service to send a daily round from a background service and then receive it on the subscriber
builder.Services.AddSingleton<NotifyService<DailyRound>>();
// Register a custom notify service to send owner-scoped balance and transaction updates after withdrawing
builder.Services.AddSingleton<NotifyService<BalanceUpdateNotification>>();
// Register a custom notify service to send a revealed letter and its position.
builder.Services.AddSingleton<NotifyService<LetterRevealNotification>>();
builder.Services.AddSingleton<NotifyService<ReactionUpdateNotification>>();
// Register a custom notify service to send the number of players online
builder.Services.AddSingleton<NotifyService<OnlinePlayersNotification>>(); 
builder.Services.AddSingleton<LetterRevealService>();

builder.Services.AddResiliencePipeline("webResiliencePipeline", config =>
{
    RetryStrategyOptions options = new RetryStrategyOptions
    {
        Delay = TimeSpan.FromSeconds(3),
        MaxRetryAttempts = 3,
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
builder.Services.AddHangfireServer(options =>
{
    options.Queues = [QUEUE_RETRIEVE_DAILY_ROUND, QUEUE_REVEAL_LETTER]; 
});

builder.Services.AddBitBlazorUIExtrasServices();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// in short: what does the below UseHttpsRedirection() middleware do? 
// answer: The `UseHttpsRedirection()` middleware in an ASP.NET Core application automatically redirects HTTP requests to HTTPS. When a client makes an HTTP request to the server, this middleware intercepts the request and issues a redirect response (HTTP status code 301 or 302) to the same URL but with the HTTPS scheme. This ensures that all communication between the client and server is encrypted and secure, helping to protect sensitive data from being intercepted or tampered with during transmission.

// follow-up question: so, if I have a Blazor server app running on some random ip iddress, and I access it via http://<ip-address>:<port>, then the UseHttpsRedirection() middleware will automatically redirect me to https://<ip-address>:<port> (assuming that the server is configured to support HTTPS on that port). Is that correct?

// answer: Yes, that's correct. If your Blazor Server app is running on a server that supports HTTPS and you access it via an HTTP URL (e.g., http://<ip-address>:<port>), the `UseHttpsRedirection()` middleware will automatically redirect your request to the HTTPS version of the URL (e.g., https://<ip-address>:<port>). This ensures that your connection is secure and encrypted. However, for this to work, the server must be properly configured with an SSL/TLS certificate for HTTPS support on the specified port.

// follow-up question: what do you think is the purpose of reverse proxy services like Caddy, Nginx, or others in this context? 

// answer: Reverse proxy services like Caddy, Nginx, or others serve several purposes in the context of web applications, including Blazor Server apps:
// 1. SSL/TLS Termination: They can handle SSL/TLS encryption and decryption, allowing the backend application to run without needing to manage certificates directly. This simplifies the configuration and management of HTTPS.
// 2. Load Balancing: They can distribute incoming traffic across multiple instances of the application, improving performance and availability.
// 3. Security: They can provide additional security features, such as request filtering, rate limiting, and protection against certain types of attacks (e.g., DDoS).
// 4. URL Rewriting and Routing: They can rewrite URLs, redirect traffic, and route requests to different backend services based on specific rules.

// follow-up question: ok, now I'm a bit confused. Let's say I have a Blazor server app running on some random ip address, and in the browser I access it via http://<ip-address>:<port>. Now, if I have a reverse proxy service like Caddy or Nginx running on the same server, and it's configured to listen on port 80 (HTTP) and port 443 (HTTPS), what will happen when I access the app via http://<ip-address>:<port>? Will the reverse proxy service intercept the request and redirect me to https://<ip-address>:<port>, or will the UseHttpsRedirection() middleware in the Blazor server app handle the redirection?

// answer: In this scenario, the behavior depends on how the reverse proxy is configured and how the request is routed. If you access the Blazor Server app directly via http://<ip-address>:<port>, the request will go directly to the Blazor app, bypassing the reverse proxy. In this case, the `UseHttpsRedirection()` middleware in the Blazor app will handle the redirection to HTTPS (https://<ip-address>:<port>), assuming that the Blazor app is configured to support HTTPS on that port. 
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



// goal: Figure out how to implement the notification service that would be notified by the background service when a daily round gets extracted at midnight, and then all services subscribed to this notification service will receive the daily round

// this is how I think we'll implement this based on my knowledge: 

// class NotificationService : BuiltInNotificationService
// {
//      protected override IAmWhatTheSenderNeeds(content)
//      protected override IAmWhatSubsciberNeeds(out content)
// }

// 2. Register the notification service thus making it available - background services can use it through which a notfication will be sent, while subscribers will use it to subscribe to notifications

// builder.Services.AddNotificationService(NotificationService)

// 3. In razor pages (subscriber), inject the service, and in the initialize method subscribe to receive notifications

// InitializeAsync()
// {
//      content = NotificationService.IAmWhatSubsciberNeeds()
// }

// 4. In a background service (sender), inject the service, and after a daily round record was extract it - send a notification

// NotificationService.IAmWhatTheSenderNeeds(dailyRound)


// in short and simple words: what's a blazor syncronization context and how it's related to the notification service?
// answer: A Blazor synchronization context is a mechanism that ensures that UI updates and component rendering happen on the correct thread, typically the main UI thread. In Blazor, when you perform asynchronous operations (like fetching data or receiving notifications), the synchronization context helps to marshal the execution back to the UI thread so that you can safely update the UI components without running into threading issues.

// follow-up question: so, that's not unique to Blazor, right? if it all comes down to ensuring that the UI thread doesn't get blocked, while doing async operations, then it's a general concept that applies to anything. Am I oversimplifying it? 

// answer: You're correct that the concept of a synchronization context is not unique to Blazor. It is a general concept in programming that applies to any environment where you have a UI thread and need to perform asynchronous operations. The synchronization context ensures that after an asynchronous operation completes, the continuation (the code that runs after the async operation) is executed on the appropriate thread, typically the UI thread, to avoid threading issues and ensure that the UI remains responsive. So, while Blazor has its own implementation of a synchronization context, the underlying principle is applicable across different frameworks and platforms.