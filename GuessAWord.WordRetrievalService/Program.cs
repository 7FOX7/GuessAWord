using GuessAWord.Data.Contexts;
using GuessAWord.WordRetrievalService;
using Hangfire;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using OpenAI.Chat;
using Polly;
using Polly.Retry;

var builder = Host.CreateApplicationBuilder();

builder.AddServiceDefaults();
builder.Services.AddHostedService<Worker>();

builder.AddSqlServerDbContext<ApplicationDbContext>(connectionName: "GuessAWord");
builder.Services.AddResiliencePipeline("wordRetrievalPipeline", config =>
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

// register the OpenAI chat client as a singleton
builder.AddOpenAIClient(connectionName: "OpenAI-CHAT")
    .AddChatClient(); 

// add the SQL connection string from the Aspire-managed connection.
var hangfireConnectionString = builder.Configuration.GetConnectionString("Hangfire")
    ?? throw new InvalidOperationException("Connection string 'Hangfire' was not found.");

// set Hangfire-specific configurations
GlobalConfiguration.Configuration
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(hangfireConnectionString);

var host = builder.Build();
host.Run();