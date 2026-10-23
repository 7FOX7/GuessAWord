using GuessAWord.Web;
using GuessAWord.Web.Components;
using GuessAWord.Web.Data.Contexts;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Add an SQL connection service (will be used as a source to connection string)
builder.AddSqlServerClient(connectionName: "GuessAWord");

// This will create an instance of ApplicationDbContext; 
builder.Services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
{
    var connection = serviceProvider.GetRequiredService<SqlConnection>();
    options.UseSqlServer(connection.ConnectionString);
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

    // user configuration
    options.User.RequireUniqueEmail = true;
}); 

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseAuthentication(); 

app.UseAntiforgery();

app.UseOutputCache();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapDefaultEndpoints();

app.Run();