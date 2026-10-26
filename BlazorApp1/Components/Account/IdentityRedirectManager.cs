using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using BlazorApp1.Data;

namespace BlazorApp1.Components.Account;

internal sealed class IdentityRedirectManager(NavigationManager navigationManager)
{
    public const string StatusCookieName = "Identity.StatusMessage";

    private static readonly CookieBuilder StatusCookieBuilder = new()
    {
        SameSite = SameSiteMode.Strict,
        HttpOnly = true,
        IsEssential = true,
        MaxAge = TimeSpan.FromSeconds(5),
    };

    public void RedirectTo(string? uri)
    {
        uri ??= "";

        // Prevent open redirects.
        if (!Uri.IsWellFormedUriString(uri, UriKind.Relative)
            || uri.StartsWith("//", StringComparison.Ordinal))
        {
            uri = navigationManager.ToBaseRelativePath(uri);
        }

        navigationManager.NavigateTo(uri);
    }

    public void RedirectTo(string uri, Dictionary<string, object?> queryParameters)
    {
        var uriWithoutQuery = navigationManager.ToAbsoluteUri(uri).GetLeftPart(UriPartial.Path);
        var newUri = navigationManager.GetUriWithQueryParameters(uriWithoutQuery, queryParameters);
        RedirectTo(newUri);
    }

    public void RedirectToWithStatus(string uri, string message, HttpContext context)
    {
        // question: if I comment out '.AddIdentityCookies()' in Program.cs, will this still work? If not, does it mean that '.AddIdentityCookies()' is required to perform ANY cookie operations in the app? 
        // answer: If you comment out '.AddIdentityCookies()' in Program.cs, this code may not work as expected. The '.AddIdentityCookies()' method configures the cookie authentication for Identity, which is necessary for managing user sessions and other cookie-based operations. Without it, the application won't have the necessary cookie authentication setup, and any attempts to create or manage cookies for Identity may fail. However, if you are only using cookies for non-Identity purposes, you may still be able to perform cookie operations, but it is generally recommended to keep '.AddIdentityCookies()' if you are using Identity features.


        // follow-up question: but how do you differenciate between Identity cookies and non-Identity cookies? 'RedirectToWithStatus()' is currently simply creating a cookie with the name 'Identity.StatusMessage', and passes httpContext to the 'CookieBuilder.Build()' method. So, how do you know if this is an Identity cookie or not?
        // answer: The differentiation between Identity cookies and non-Identity cookies is primarily based on how they are configured and used within the application. 


        // follow-up question: so, if I have '.AddIdentityCookies()' enabled in Program.cs it means cookies are Identity cookies, and if I don't have it enabled, it means cookies are non-Identity cookies?
        // answer: Not exactly. The presence of '.AddIdentityCookies()' in Program.cs configures the application to use Identity-specific cookies for authentication and session management. These cookies are typically used by the Identity framework to manage user sign-ins, security stamps, and other authentication-related data. However, you can still create and manage non-Identity cookies in your application regardless of whether '.AddIdentityCookies()' is enabled or not. Non-Identity cookies can be used for various purposes, such as storing user preferences, status messages, or other application-specific data.


        // question: show me the difference between Identity cookies and non-Identity cookies in code. 
        // answer:
        // 
        // Identity Cookie Example (requires .AddIdentityCookies() in Program.cs): 
        // This cookie is used by the Identity framework for authentication and session management.
        // The cookie name is typically prefixed with "Identity." and is managed by the Identity framework.
        // Example: Identity cookie for user authentication
        // context.Response.Cookies.Append("Identity.Application", "encrypted_authentication_ticket", new CookieOptions
        // 
        // Non-Identity Cookie Example (does not require .AddIdentityCookies() in Program.cs):
        // This cookie is used for application-specific purposes and is not managed by the Identity framework.
        // The cookie name can be anything and is managed by the application code.
        // Example: Non-Identity cookie for storing a status message
        // context.Response.Cookies.Append("MyApp.StatusMessage", "Your changes have been saved.", new CookieOptions


        // question: so, it's all about the cookie name? If the cookie name starts with "Identity.", then it's an Identity cookie, otherwise it's a non-Identity cookie?
        // answer: Yes, the cookie name is a key factor in differentiating between Identity cookies and non-Identity cookies. Identity cookies typically have names that start with "Identity." and are managed by the Identity framework for authentication and session management. Non-Identity cookies can have any name and are managed by the application code for various purposes unrelated to authentication.
        context.Response.Cookies.Append(StatusCookieName, message, StatusCookieBuilder.Build(context));
        RedirectTo(uri);
    }

    private string CurrentPath => navigationManager.ToAbsoluteUri(navigationManager.Uri).GetLeftPart(UriPartial.Path);

    public void RedirectToCurrentPage() => RedirectTo(CurrentPath);

    public void RedirectToCurrentPageWithStatus(string message, HttpContext context)
        => RedirectToWithStatus(CurrentPath, message, context);

    public void RedirectToInvalidUser(UserManager<ApplicationUser> userManager, HttpContext context)
        => RedirectToWithStatus("Account/InvalidUser", $"Error: Unable to load user with ID '{userManager.GetUserId(context.User)}'.", context);
}
