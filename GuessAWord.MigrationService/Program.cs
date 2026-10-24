using GuessAWord.Data.Contexts;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddHostedService<Worker>();

builder.AddSqlServerDbContext<ApplicationDbContext>(connectionName: "GuessAWord"); 

var host = builder.Build();
host.Run();
