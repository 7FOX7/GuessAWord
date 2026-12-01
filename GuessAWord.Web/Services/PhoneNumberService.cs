using GuessAWord.Data.Entities;
using Microsoft.AspNetCore.Identity;

namespace GuessAWord.Web.Services
{
    public static class PhoneNumberService
    {
        public static ApplicationUser? FindUserByPhoneNumber(UserManager<ApplicationUser> userManager, string phoneNumber)
        {
            // get all registered users
            var users = userManager.Users.ToList();
            // count how many users have the exact same phone number as in the input field
            int sameCount = users.Count(u => string.Equals(u.PhoneNumber, phoneNumber, StringComparison.OrdinalIgnoreCase));
            // if there's more than 1 user with the same phone number
            if (sameCount > 1)
            {
                throw new Exception("Error: There are several users registered with the same phone number.");
            }

            // get a user by their phone number
            var user = users.FirstOrDefault(u => string.Equals(u.PhoneNumber, phoneNumber, StringComparison.OrdinalIgnoreCase));

            return user; 
        }

        public static bool PhoneNumberRegistered(UserManager<ApplicationUser> userManager, string phoneNumber) => FindUserByPhoneNumber(userManager, phoneNumber) is not null;
    }
}
