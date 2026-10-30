using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Tests.MigrationsAndIdentityPersistence
{
    // this class will serve as a source for getting all service (like UserManager)
    public class HostFixture : IDisposable
    {
        public IHost Host { get; private set; } 

        public HostFixture()
        {
            // initialize app builder
            HostApplicationBuilder appBuilder = new HostApplicationBuilder();

            // SQL Server migrations need a SQL Server database, isolated from application data.
            var databaseName = $"GuessAWord_Test_{Guid.NewGuid():N}";

            var conString = $@"Server=(localdb)\MSSQLLocalDB;Database={databaseName};Integrated Security=true;TrustServerCertificate=true";

            appBuilder.Services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseSqlServer(conString);
            });
            
            appBuilder.Services.AddIdentityCore<ApplicationUser>(options =>
                {
                    options.SignIn.RequireConfirmedEmail = false; 
                    options.SignIn.RequireConfirmedAccount = false;
                    // Match the Identity schema in the existing migration snapshot.
                    options.Stores.SchemaVersion = IdentitySchemaVersions.Version1;
                })
                .AddEntityFrameworkStores<ApplicationDbContext>();

            // assign a host
            Host = appBuilder.Build(); 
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
