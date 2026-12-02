using GuessAWord.Web.Components.Account;

namespace GuessAWord.Web.Services
{
    internal static class CustomRedirect
    {
        internal static void RedirectTo(IdentityRedirectManager manager, string message, string uri = "Account/Login", bool sendMessageInParams = false, HttpContext? httpContext = null)
        {
            if (sendMessageInParams)
            {
                manager.RedirectTo(uri, new() { ["statusMessage"] = message }); 
            }
            else
            {
                if (httpContext is null)
                {
                    throw new InvalidOperationException("HttpContext should not be null when sending a status message in params"); 
                }

                manager.RedirectToWithStatus(uri, message, httpContext); 
            }
        }
    }
}
