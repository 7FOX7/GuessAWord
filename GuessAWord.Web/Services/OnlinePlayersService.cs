using GuessAWord.Data.Contexts;
using Microsoft.EntityFrameworkCore;
using static GuessAWord.Web.Constants; 

namespace GuessAWord.Web.Services
{
    public sealed class OnlinePlayersService(IDbContextFactory<ApplicationDbContext> dbContextFactory)
    {
        public async Task UpdateLastActivityAsync(string userId)
        {
            using var dbContext = await dbContextFactory.CreateDbContextAsync();

            var user = await dbContext.Users.SingleAsync(u => u.Id == userId);
            // update last activity time
            user.LastActivity = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(); 
        }

        public async Task UpdateLastActivityLogoutAsync(string userId)
        {
            using var dbContext = await dbContextFactory.CreateDbContextAsync();

            var user = await dbContext.Users.SingleAsync(u => u.Id == userId);
            // update last activity time
            user.LastActivity = DateTimeOffset.MinValue;
            await dbContext.SaveChangesAsync();
        }

        public async Task<int> GetOnlineCountAsync()
        {
            using var dbContext = await dbContextFactory.CreateDbContextAsync();

            // get the number of players whose last activity was LAST_ACTIVITY_THRESHOLD or less minutes ago from now
            int onlineCount = dbContext.Users.AsNoTracking().Count(u => u.LastActivity >= DateTimeOffset.UtcNow.AddMinutes(LAST_ACTIVITY_THRESHOLD)); 

            return onlineCount;
        }
    }
}
