using DotNetEnv;
using Microsoft.Extensions.DependencyInjection;

Env.Load(".env"); 

var builder = DistributedApplication.CreateBuilder(args);

const string PROJECT_NAME = "GuessAWord";
const string OPEN_AI_MODEL = "gpt-4o-mini";

// NOTE: 
// use 'Development' volume all the time, unless you need to check production data records
const string DEVELOPMENT_VOLUME = $"{PROJECT_NAME}-VOLUME";
const string PRODUCTION_COPY_VOLUME = $"PRODUCTION-COPY--{PROJECT_NAME}-VOLUME";

var otlpApiKey = builder.AddParameter("OTLP-API-KEY", Environment.GetEnvironmentVariable("OTLP-API-KEY") ?? throw new InvalidOperationException("OTLP-API-KEY was not found"), secret: true);

// NOTE: 
// OTLP dashboard will require each request to contain API key we specify in their headers. This is to make sure our endpoint is secure and our services (which will have API key in their headers) can add a telemetry that will be displayed in the dashboard. 
builder.AddDockerComposeEnvironment("docker-compose-env")
    .WithDashboard(dashboard =>
    {
        dashboard
            .WithEnvironment("DASHBOARD__OTLP__AUTHMODE", "ApiKey")
            .WithEnvironment("DASHBOARD__OTLP__PRIMARYAPIKEY", otlpApiKey);
    });

// create a header containing an OTLP API key
// NOTE: we want OTLP headers to be created only when we're publishing our application (production). while in development mode, OTLP headers are created by Aspire for us
var otlpHeaders = ReferenceExpression.Create($"x-otlp-api-key={otlpApiKey}");

var apiKey = builder.AddParameter("API-KEY-OpenAI", Environment.GetEnvironmentVariable("API-KEY--OpenAI") ?? throw new InvalidOperationException("API-KEY--OpenAI was not found"), secret: true);

var sqlPassword = builder.AddParameter("SQL-PASSWORD", Environment.GetEnvironmentVariable("SQL_PASSWORD") ?? throw new InvalidOperationException("SQL_PASSWORD was not found"), secret: true);

// add open ai resource
var openai = builder.AddOpenAI($"{PROJECT_NAME}-OpenAI")
    .WithApiKey(apiKey);

// add a child model resource
// NOTE: this will expose an IChatClient interface on which you can directly call '.GetResponseAsync()' without needing to create a ChatComplete (less code) 
var chat = openai.AddModel("OpenAI-CHAT", OPEN_AI_MODEL);
// Add an sql server resource to the app model (builder). This will create a new instance of sql server
// NOTE: The sql server user and password are already handled for you
var sql = builder.AddSqlServer($"{PROJECT_NAME}-SQL", sqlPassword)
    .WithLifetime(ContainerLifetime.Persistent)      // switch to Persistent in production to keep all the databases. we're doing this in development to get rid of all junk databases
    .WithDataVolume(DEVELOPMENT_VOLUME);

// Add a database resource to the app model (builder). This will create a database if it doesn't already exist
// NOTE: a container for the database won't be created because: a: it doens't make sense to create a container for the database, and b: because its a child of an sql server (which is a container)
var db = sql.AddDatabase($"{PROJECT_NAME}");

// create a database for hangfire - it'll be storing background job related data
var hangfireDb = sql.AddDatabase("Hangfire");

var migrations = builder.AddDotnetProject($"{PROJECT_NAME}-MIGRATIONS", "../GuessAWord.MigrationService/GuessAWord.MigrationService.csproj")
    // Injects the connection string and other db credentials as environment variables in the source (the source in this case is GuessAWord_MigrationService). You can view the environment variables in the dashboard
    .WithReference(db)
    .WithReference(hangfireDb)
    .WaitFor(db)
    .WaitFor(hangfireDb);

var sourceWordsRetrieval = builder.AddDotnetProject($"{PROJECT_NAME}-WORDS-RETRIEVAL", "../GuessAWord.WordRetrievalService/GuessAWord.WordRetrievalService.csproj")
    // get direct access to chat
    .WithReference(chat)
    // get access to the hangfire database connection string
    .WithReference(hangfireDb)
    // make sure the database is running before we add new words to it
    .WithReference(db)
    .WaitForCompletion(migrations);

var apiKeySendGrid = builder.AddParameter("API-KEY-SendGrid-GuessAWord", Environment.GetEnvironmentVariable("API-KEY--SendGrid--GuessAWord") ?? throw new InvalidOperationException("API-KEY--SendGrid--GuessAWord was not found"), secret: true);

// Google OpenID Connect:
var googleClientId = builder.AddParameter("Google-Client-Id-GuessAWord", Environment.GetEnvironmentVariable("Google-Client-Id--GuessAWord") ?? throw new InvalidOperationException("Google-Client-Id--GuessAWord was not found"), secret: true);

var googleClientSecret = builder.AddParameter("Google-Client-Secret-GuessAWord", Environment.GetEnvironmentVariable("Google-Client-Secret--GuessAWord") ?? throw new InvalidOperationException("Google-Client-Secret--GuessAWord was not found"), secret: true);

// GitHub OAuth 2.0 (doesn't provide OpenID Connect): 
var githubClientId = builder.AddParameter("GitHub-Client-Id-GuessAWord", Environment.GetEnvironmentVariable("GitHub-Client-Id--GuessAWord") ?? throw new InvalidOperationException("GitHub-Client-Id--GuessAWord was not found"), secret: true);

var githubClientSecret = builder.AddParameter("GitHub-Client-Secret-GuessAWord", Environment.GetEnvironmentVariable("GitHub-Client-Secret--GuessAWord") ?? throw new InvalidOperationException("GitHub-Client-Secret--GuessAWord was not found"), secret: true);

// Twilio credentials for sending SMS messages
var twilioAccountSid = builder.AddParameter("Twilio-Account-Sid", Environment.GetEnvironmentVariable("ACCOUNT-SID--TWILIO") ?? throw new InvalidOperationException("ACCOUNT-SID--TWILIO was not found"), secret: true);

var twilioAuthToken = builder.AddParameter("Twilio-Auth-Token", Environment.GetEnvironmentVariable("AUTH-TOKEN--TWILIO") ?? throw new InvalidOperationException("AUTH-TOKEN--TWILIO was not found"), secret: true);

var twilioPathServiceSid = builder.AddParameter("Path-Service-Sid-Twilio", Environment.GetEnvironmentVariable("Path-Service-Sid--Twilio") ?? throw new InvalidOperationException("Path-Service-Sid--Twilio was not found"), secret: true);

var fromEmailAddress = builder.AddParameter("From-Email-Address", Environment.GetEnvironmentVariable("From-Email-Address") ?? throw new InvalidOperationException("From-Email-Address was not found"), secret: true);

var web = builder.AddDotnetProject($"{PROJECT_NAME}-WEB", "../GuessAWord.Web/GuessAWord.Web.csproj")
    // NOTE: keep .WithExternalHttpEndpoints commented out when creating new container images for production. we want to make sure a web app is NOT accessible on the Internet. Instead, we have a Caddy which proxies all requests to 'guessaword.online' to the web app

    // .WithExternalHttpEndpoints()
    // Injects the connection string and other db credentials as environment variables in the source (the source in this case is GuessAWord_Web). You can view the environment variables in the dashboard
    .WithReference(db)
    // get access to the hangfire database connection string
    .WithReference(hangfireDb)
    .WithEnvironment("API-KEY--SendGrid--GuessAWord", apiKeySendGrid)
    .WithEnvironment("Google-Client-Id--GuessAWord", googleClientId)
    .WithEnvironment("Google-Client-Secret--GuessAWord", googleClientSecret)
    .WithEnvironment("GitHub-Client-Id--GuessAWord", githubClientId)
    .WithEnvironment("GitHub-Client-Secret--GuessAWord", githubClientSecret)
    .WithEnvironment("ACCOUNT-SID--TWILIO", twilioAccountSid)
    .WithEnvironment("AUTH-TOKEN--TWILIO", twilioAuthToken)
    .WithEnvironment("Path-Service-Sid--Twilio", twilioPathServiceSid)
    .WithEnvironment("From-Email-Address", fromEmailAddress)
    // Make sure to wait for the service that adds new words to the database to start
    .WaitFor(sourceWordsRetrieval);

// If we're in publish mode (production)
if (builder.ExecutionContext.IsPublishMode)
{
    // Services will be sending requests to the OTLP Dashboard and those requests will have headers containing OTLP API key. (In development, OTLP headers are handled for us by Aspire)
    migrations.WithEnvironment("OTEL_EXPORTER_OTLP_HEADERS", otlpHeaders);
    sourceWordsRetrieval.WithEnvironment("OTEL_EXPORTER_OTLP_HEADERS", otlpHeaders);
    web.WithEnvironment("OTEL_EXPORTER_OTLP_HEADERS", otlpHeaders);
}

builder.Build().Run();
