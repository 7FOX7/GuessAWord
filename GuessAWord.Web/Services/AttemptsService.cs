using GuessAWord.Data.Contexts;
using Microsoft.EntityFrameworkCore;

namespace GuessAWord.Web.Services
{
    public class AttemptsService(IDbContextFactory<ApplicationDbContext> dbContextFactory)
    {
        public async Task<int> GetAttemptsUsed(int userId, int dailyRoundId)
        {
            using var dbContext = await dbContextFactory.CreateDbContextAsync();

            return dbContext.TriedWords.Where(tw => tw.UserId == userId.ToString() && tw.DailyRoundId == dailyRoundId).Count(); 
        }
    }
}
