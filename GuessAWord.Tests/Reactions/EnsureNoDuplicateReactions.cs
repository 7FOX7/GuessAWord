using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Data.Enums;
using GuessAWord.Tests.Fixtures;
using GuessAWord.Tests.Shared;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GuessAWord.Tests.Reactions;

public class EnsureNoDuplicateReactions(HostFixture hostFixture) : DbSetUp, IClassFixture<HostFixture>
{
    private const string UserId = "reaction_test_user";

    [Fact]
    public async Task AddReaction_ThrowWhenDuplicate()
    {
        Assert.True(await PrepareDataAsync(), "Data is not prepared");

        using var scope = hostFixture.Host.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cancellationToken = TestContext.Current.CancellationToken;
        
        var triedWord = await dbContext.TriedWords.AsNoTracking().SingleAsync(t => t.UserId == UserId, cancellationToken);

        dbContext.Reactions.Add(new Reaction
        {
            ReactionType = ReactionType.ThumbUp,
            UserId = UserId,
            TriedWordId = triedWord.Id
        });

        // Save the first reaction
        Assert.Equal(1, await dbContext.SaveChangesAsync(cancellationToken));

        dbContext.Reactions.Add(new Reaction
        {
            ReactionType = ReactionType.Joy,
            UserId = UserId,
            TriedWordId = triedWord.Id
        });

        // Duplicate reaction for the same user and tried word - must throw an exception
        await Assert.ThrowsAsync<DbUpdateException>(async () => await dbContext.SaveChangesAsync(cancellationToken));
    }

    public override async Task<bool> PrepareDataAsync()
    {
        using var scope = hostFixture.Host.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cancellationToken = TestContext.Current.CancellationToken;

        await dbContext.Database.MigrateAsync(cancellationToken);

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var userResult = await userManager.CreateAsync(new ApplicationUser
        {
            Id = UserId,
            UserName = "reaction_test_user",
            Email = "reaction_test_user@example.com"
        });

        if (!userResult.Succeeded)
        {
            throw new InvalidOperationException($"Unable to create test user: {string.Join(", ", userResult.Errors.Select(error => error.Description))}");
        }

        // Create a new word and daily round before adding a TriedWord entity
        var word = new Word
        {
            Text = "tests",
            Category = "test",
            MonthIndex = 1,
            YearIndex = 2026
        };
        var dailyRound = new DailyRound
        {
            Word = word,
            RoundDateUTC = new DateOnly(2026, 1, 1),
            StartsAtUTC = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            EndsAtUTC = new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero)
        };

        // TriedWord entity has a navigation property to DailyRound, which in turn has a navigation property to Word. When you add the TriedWord entity to the dbContext, EF Core will automatically track the related DailyRound and Word entities as well, and will insert them into the database if they don't already exist
        dbContext.TriedWords.Add(new TriedWord
        {
            UserId = UserId,
            DailyRound = dailyRound
        });

        // Save changes to the database (this will insert the TriedWord, DailyRound, and Word entities into the database)
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
