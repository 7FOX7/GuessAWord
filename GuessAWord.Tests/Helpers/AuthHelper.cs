using GuessAWord.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Tests.Helpers
{
    public static class AuthHelper
    {
        public static ApplicationUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<ApplicationUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(ApplicationUser)}'. " +
                    $"Ensure that '{nameof(ApplicationUser)}' is not an abstract class and has a parameterless constructor.");
            }
        }

        public static IUserEmailStore<ApplicationUser> GetEmailStore(UserManager<ApplicationUser> userManager, IUserStore<ApplicationUser> userStore)
        {
            // pass 'UserManager' and 'UserStore' as instances rather than passing 'IHost' alone and accessing services from it. The reason why is because both services are scoped; we create a new scope from unit test methods, and therefore must have a reference to services created in the same scope
            if (!userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }

            return (IUserEmailStore <ApplicationUser>)userStore;
        }

        public static IUserPhoneNumberStore<ApplicationUser> GetPhoneNumberStore(UserManager<ApplicationUser> userManager, IUserStore<ApplicationUser> userStore)
        {
            // pass 'UserManager' and 'UserStore' as instances rather than passing 'IHost' alone and accessing services from it. The reason why is because both services are scoped; we create a new scope from unit test methods, and therefore must have a reference to services created in the same scope
            if (!userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }

            return (IUserPhoneNumberStore<ApplicationUser>)userStore;
        }
    }
}
