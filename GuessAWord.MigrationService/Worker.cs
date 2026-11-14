using System.Diagnostics;
using GuessAWord.Data.Contexts;
using Microsoft.EntityFrameworkCore;

public class Worker(
    IServiceProvider serviceProvider,
    IHostApplicationLifetime hostApplicationLifetime) : BackgroundService
{
    public const string ActivitySourceName = "Migrations";
    private static readonly ActivitySource s_activitySource = new(ActivitySourceName);

    protected override async Task ExecuteAsync(
        CancellationToken cancellationToken)
    {
        using var activity = s_activitySource.StartActivity("Migrations", ActivityKind.Client);

        try
        {
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            // ensure hangfire database is created
            var hangfireDbContext = scope.ServiceProvider.GetRequiredService<DbContext>();

            // question: are tasks executing in parallel or sequentially? answer: they are executing in parallel, but we are waiting for both to finish before continuing

            // question: does the below code make sense? i'm afraid how it will behave with cancellation token passed to both tasks. answer: yes, it makes sense. if the cancellation token is triggered, both tasks will be cancelled and the exception will be thrown. if one task finishes before the other, the other task will continue executing until it finishes or is cancelled.
            await Task.WhenAll(new Task[]
            {
                RunMigrationAsync(dbContext, cancellationToken),
                hangfireDbContext.Database.EnsureCreatedAsync(cancellationToken)
            });  
        }
        catch (Exception ex)
        {
            activity?.AddException(ex);
            throw;
        }

        hostApplicationLifetime.StopApplication();
    }

    private static async Task RunMigrationAsync(ApplicationDbContext dbContext, CancellationToken cancellationToken)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            // Run migration in a transaction to avoid partial migration if it fails.
            await dbContext.Database.MigrateAsync(cancellationToken);
        });
    }
}