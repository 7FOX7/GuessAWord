using GuessAWord.Data.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

HostApplicationBuilder builder = Host.CreateApplicationBuilder();

builder.Services.AddDbContext<ApplicationDbContext>((options) =>
{
    options.UseSqlServer();
});

builder.Build().Run(); 