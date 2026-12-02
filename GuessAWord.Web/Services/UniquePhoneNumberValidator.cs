using GuessAWord.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GuessAWord.Web.Services;

public sealed class UniquePhoneNumberValidator : IUserValidator<ApplicationUser>
{
    public async Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user)
    {
        // get a phone number for the specified user
        var phoneNumber = await manager.GetPhoneNumberAsync(user);
        if (phoneNumber is null)
        {
            return IdentityResult.Success;
        }

        var userId = await manager.GetUserIdAsync(user);
        // check if there's another user registered with the same phone number
        var isRegistered = await manager.Users.AnyAsync(existingUser => existingUser.Id != userId && existingUser.PhoneNumber == phoneNumber);

        // if there's existing user with the same phone number - return an error
        return isRegistered
            ? IdentityResult.Failed(new IdentityError
            {
                Code = "DuplicatePhoneNumber",
                Description = "This phone number is already associated with another account."
            })
            : IdentityResult.Success;
    }
}
