using GuessAWord.Web;
using GuessAWord.Web.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using GuessAWord.Data.Contexts; 
using GuessAWord.Web.Components.Account;
using Microsoft.AspNetCore.Components.Authorization;
using GuessAWord.Data.Entities;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Add an SQL connection service (will be used as a source to connection string)
builder.AddSqlServerClient(connectionName: "GuessAWord");

// Register a DbContext factory 
// NOTE: we're registering a DbContext factory instead of a DbContext because the DbContext is registered as a scoped service and Blazor Server components are registered as singleton services. The DbContext factory allows us to create a new instance of the DbContext when needed, which is required for singleton services like Blazor Server components.
builder.Services.AddDbContextFactory<ApplicationDbContext>((serviceProvider, options) =>
{
    string conString = serviceProvider.GetRequiredService<SqlConnection>().ConnectionString;
    options.UseSqlServer(conString);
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

builder.Services.AddCascadingAuthenticationState();

builder.Services.AddScoped<IdentityRedirectManager>();

builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

//app.UseRouting(); 

//app.UseAuthentication(); 

app.UseAntiforgery();

app.UseOutputCache();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapDefaultEndpoints();

app.MapAdditionalIdentityEndpoints();;

app.Run();