using GuessAWord.Data.Contexts;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddHostedService<Worker>();

builder.AddSqlServerDbContext<ApplicationDbContext>(connectionName: "GuessAWord");
builder.AddSqlServerDbContext<DbContext>(connectionName: "Hangfire"); 

var host = builder.Build();
host.Run();
