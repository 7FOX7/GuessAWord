using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace GuessAWord.Data
{
    public static class Ensurer
    {
        // a generic method for verifying if a record of a certain entity type exists in the database
        public async static Task<T> RecordCreated<T>(ApplicationDbContext dbContext, DbSet<T> recordsSource)
            where T : class
        {
            throw new NotImplementedException(); 
        }

        // ensure if a daily round matching a specific date exists. If not - create it
        public async static Task<DailyRound> DailyRoundCreated(ApplicationDbContext dbContext, DateOnly date) 
        {
            // include a 'Word', so we coud reference it later (for example, when retrieving a word text) via 'dailyRound.Word' 
            var dailyRound = await dbContext.DailyRounds.AsNoTracking().Where(r => r.RoundDateUTC == date).Include(d => d.Word).FirstOrDefaultAsync();

            // if daily round already exists just return it
            if (dailyRound != null)
            {
                return dailyRound;
            }

            // extract a unique word id which is not already in DailyRounds
            int wordId = await dbContext.Words.AsNoTracking().Select(w => w.Id).Where(id => !dbContext.DailyRounds.AsNoTracking().Any(d => d.WordId == id)).FirstAsync(); 

            var newDailyRound = new DailyRound
            {
                RoundDateUTC = date,
                StartsAtUTC = new DateTimeOffset(date, new TimeOnly(0, 0, 0), TimeSpan.Zero), 
                EndsAtUTC = new DateTimeOffset(date.AddDays(1), new TimeOnly(0, 0, 0), TimeSpan.Zero),
                WordId = wordId
            };

            dbContext.DailyRounds.Add(newDailyRound); 

            // save just created daily round
            await dbContext.SaveChangesAsync();

            // explicitly load the 'Word' navigation, so 'newDailyRound' also has access to this navigation property
            await dbContext.Entry(newDailyRound)
                .Reference(d => d.Word)
                .LoadAsync();
            
            // return a daily round
            return newDailyRound; 
        }

        public static bool WordAlreadyTried(ApplicationDbContext dbContext, string text, int dailyRoundId)
        {
            return dbContext.TriedWords.Where(tw => tw.Text == text && tw.DailyRoundId == dailyRoundId).Any();
        }

        public static int[] GetRandomPositions(int sourceLength, int maxPositions)
        {
            // source length can't be less than or equal to max positions
            if (sourceLength <= maxPositions)
            {
                throw new ArgumentException("Source length can't be less than or equal to max positions."); 
            }

            List<int> randomPositions = [];

            while (randomPositions.Count < maxPositions)
            {
                // get a random position
                int position = new Random().Next(sourceLength);
                // we want to make sure all positions are unique
                if (randomPositions.Contains(position))
                {
                    continue;
                }

                randomPositions.Add(position);
            }

            return [.. randomPositions];
        }
    }
}
