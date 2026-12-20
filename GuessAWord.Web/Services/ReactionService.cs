using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Data.Enums;
using GuessAWord.Web.NotificationTypes;
using Microsoft.EntityFrameworkCore;
using static GuessAWord.Web.Constants; 

namespace GuessAWord.Web.Services
{
    public class ReactionService(IDbContextFactory<ApplicationDbContext> dbContextFactory, NotifyService<ReactionUpdateNotification> notifyService, ILogger<ReactionService> logger)
    {
        /// <summary>
        /// method will handle add/update/delete operations. you don't have to call appropriate methods individually
        /// </summary>
        /// <param name="newType"></param>
        /// <param name="userId"></param>
        /// <param name="submissionId"></param>
        /// <returns></returns>
        public async Task UpdateReaction(ReactionType newType, string userId, int submissionId)
        {
            ArgumentNullException.ThrowIfNullOrEmpty(userId, nameof(userId));

            using var dbContext = await dbContextFactory.CreateDbContextAsync();

            int dailyRoundId = await dbContext.TriedWords.AsNoTracking().Where(t => t.Id == submissionId).Select(t => t.DailyRoundId).SingleAsync();

            var reaction = await dbContext.Reactions.AsNoTracking().SingleOrDefaultAsync(r => r.UserId == userId && r.TriedWordId == submissionId); 

            // first reaction
            if (reaction is null)
            {
                dbContext.Reactions.Add(new Reaction()
                {
                    UserId = userId, 
                    TriedWordId = submissionId, 
                    ReactionType = newType
                }); 
            }
            // if types are the same (it might happen when a user clicks the same reaction) - remove it
            else if (reaction.ReactionType == newType)
            {
                dbContext.Reactions.Remove(reaction); 
            }
            // update the reaction
            else
            {
                reaction.ReactionType = newType;
                dbContext.Reactions.Update(reaction); 
            }
            // persist changes to db
            await dbContext.SaveChangesAsync();

            // notification fail shouldn't break the reaction update in the db, so we catch any exceptions and log them as warnings
            try
            {
                await notifyService.Update("reaction-updated", new ReactionUpdateNotification(dailyRoundId));
            }
            catch (Exception ex)
            {
                logger.LogWarning("Reaction was saved, but its update notification failed for submission {TriedWordId}. {exception}", submissionId, GetFormattedExceptionMessage(ex));
            }
        }
    }
}
