using GuessAWord.Web;
using GuessAWord.Web.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using GuessAWord.Data.Contexts; 
using GuessAWord.Web.Components.Account;
using Microsoft.AspNetCore.Components.Authorization;
using GuessAWord.Data.Entities;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Add the SQL connection string from the Aspire-managed connection.
var connectionString = builder.Configuration.GetConnectionString("GuessAWord")
    ?? throw new InvalidOperationException("Connection string 'GuessAWord' was not found.");

// Register a DbContext factory.
// NOTE: we're registering a DbContext factory instead of a DbContext because the DbContext is registered as a scoped service and Blazor Server components are registered as singleton services. The DbContext factory allows us to create a new instance of the DbContext when needed, which is required for singleton services like Blazor Server components.
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
{
    options.UseSqlServer(connectionString);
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

    // set the lockout explicitly
    options.Lockout.MaxFailedAccessAttempts = 5; 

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