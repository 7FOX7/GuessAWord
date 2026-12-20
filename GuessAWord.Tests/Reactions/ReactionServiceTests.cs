/*
TODO: I have to think about how to register it properly in the DI container, so I could then test its methods. 

using GuessAWord.Data.Contexts;
using GuessAWord.Data.Entities;
using GuessAWord.Data.Enums;
using GuessAWord.Tests.Fixtures;
using GuessAWord.Tests.Shared;
using GuessAWord.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GuessAWord.Tests.Reactions;

public class ReactionServiceTests(HostFixture hostFixture) : DbSetUp, IClassFixture<HostFixture>
{
    private const string UserId = "reaction_service_test_user";

    private int SubmissionId { get; set; }

    [Fact]
    public async Task UpdateReaction_AddsChangesAndRemovesReaction()
    {
        Assert.True(await PrepareDataAsync(), "Data is not prepared");

        var service = hostFixture.Host.Services.GetRequiredService<ReactionService>();
        // get the context factory from using an interface rather than the concrete implementation to avoid issues related with XUnit internal / public APIs
        var dbContextFactory = hostFixture.Host.Services.GetRequiredService<IDbContextFactory<ApplicationDbContext>>();
        var cancellationToken = TestContext.Current.CancellationToken;

        // add first reaction
        await service.UpdateReaction(ReactionType.ThumbUp, UserId, SubmissionId);
        var addedReaction = await GetReactionAsync(dbContextFactory, cancellationToken);

        Assert.NotNull(addedReaction);
        Assert.Equal(ReactionType.ThumbUp, addedReaction.ReactionType);

        // update the reaction to a different type
        await service.UpdateReaction(ReactionType.Joy, UserId, SubmissionId);
        var updatedReaction = await GetReactionAsync(dbContextFactory, cancellationToken);

        Assert.NotNull(updatedReaction);
        Assert.Equal(addedReaction.Id, updatedReaction.Id);
        Assert.Equal(ReactionType.Joy, updatedReaction.ReactionType);

        // remove the reaction by clicking the same type again
        await service.UpdateReaction(ReactionType.Joy, UserId, SubmissionId);
        Assert.Null(await GetReactionAsync(dbContextFactory, cancellationToken));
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
            UserName = "reaction_service_test_user",
            Email = "reaction_service_test_user@example.com"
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

        var triedWord = new TriedWord
        {
            UserId = UserId,
            DailyRound = dailyRound
        }; 

        // TriedWord entity has a navigation property to DailyRound, which in turn has a navigation property to Word. When you add the TriedWord entity to the dbContext, EF Core will automatically track the related DailyRound and Word entities as well, and will insert them into the database if they don't already exist
        dbContext.TriedWords.Add(triedWord);

        // Save changes to the database (this will insert the TriedWord, DailyRound, and Word entities into the database)
        await dbContext.SaveChangesAsync(cancellationToken);

        SubmissionId = triedWord.Id;
        return true;
    }

    private async Task<Reaction?> GetReactionAsync(IDbContextFactory<ApplicationDbContext> dbContextFactory, CancellationToken cancellationToken)
    {
        using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        // return a single reaction for the given user and submission, or null if it doesn't exist
        return await dbContext.Reactions.AsNoTracking().SingleOrDefaultAsync(r => r.UserId == UserId && r.TriedWordId == SubmissionId, cancellationToken);
    }
}
*/