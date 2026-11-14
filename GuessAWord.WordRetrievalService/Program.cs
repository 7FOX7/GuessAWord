using GuessAWord.Data.Contexts;
using GuessAWord.WordRetrievalService;
using Hangfire;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Polly;
using Polly.Retry;
using static GuessAWord.WordRetrievalService.Constants; 

var builder = Host.CreateApplicationBuilder();

builder.AddServiceDefaults();

builder.Services.AddHostedService<Worker>();

builder.AddSqlServerDbContext<ApplicationDbContext>(connectionName: "GuessAWord");
builder.Services.AddResiliencePipeline("wordRetrievalPipeline", config =>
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

// register the OpenAI client as a singleton
// NOTE: don't register the chat - we won't be able to resolve it (it returns us a useless interface we're not able to use for chatting)
builder.AddOpenAIClient(connectionName: "OpenAI-CHAT")
    .AddChatClient(); 

// add the SQL connection string from the Aspire-managed connection.
var hangfireConnectionString = builder.Configuration.GetConnectionString("Hangfire")
    ?? throw new InvalidOperationException("Connection string 'Hangfire' was not found.");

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
    options.Queues = [QUEUE_RETRIEVE_NEW_WORDS]; 
}); 

var host = builder.Build();
host.Run();