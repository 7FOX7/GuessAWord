var builder = DistributedApplication.CreateBuilder(args);

// Add an sql server resource to the app model (builder). This will create a new instance of sql server
// NOTE: The sql server user and password is already handled for you
var sql = builder.AddSqlServer("sql")
    .WithLifetime(ContainerLifetime.Persistent);

// Add a database resource to the app model (builder). This will create a database if it doesn't already exist
var db = sql.AddDatabase("db"); 

var apiService = builder.AddProject<Projects.GuessAWord_ApiService>("apiservice")
    .WithHttpHealthCheck("/health");

builder.AddProject<Projects.GuessAWord_Web>("webfrontend")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(apiService)
    .WaitFor(apiService)
    // Injects the connection string and other db credentials as environment variables in the source (the source in this case is GuessAWord_Web). You can view the environment variables in the dashboard
    .WithReference(db)
    .WaitFor(db); 

builder.Build().Run();
