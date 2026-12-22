using EnglishVocab.Core;
using EnglishVocab.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EnglishVocab.Tests;

public sealed class PostgresStoreIntegrationTests
{
    [PostgresFact]
    [Trait("Category", "Integration")]
    public async Task Registration_and_capture_work_against_postgres()
    {
        var connectionString = Environment.GetEnvironmentVariable("ENGLISH_VOCAB_TEST_POSTGRES")!;

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        await using var db = new AppDbContext(options);
        var users = new PostgresUserStore(db);
        var captures = new PostgresCaptureStore(db);
        var telegramId = Random.Shared.NextInt64(1_000_000_000, long.MaxValue);
        var updateId = Random.Shared.Next();

        var first = await users.GetOrCreateAsync(telegramId, "First", null, CancellationToken.None);
        var second = await users.GetOrCreateAsync(telegramId, "Updated", null, CancellationToken.None);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal("Updated", second.FirstName);

        var capture = new Capture
        {
            Id = Guid.NewGuid(),
            UserId = first.Id,
            TelegramUpdateId = updateId,
            OriginalText = "abate",
            Kind = CaptureKind.Text,
            Status = CaptureStatus.PendingAnalysis,
            CreatedAt = DateTime.UtcNow
        };

        Assert.True(await captures.SaveIfNewAsync(capture, CancellationToken.None));
        Assert.False(await captures.SaveIfNewAsync(capture, CancellationToken.None));
        Assert.Equal(1, await captures.CountAsync(first.Id, CancellationToken.None));
        Assert.Equal("abate", (await captures.GetRecentAsync(first.Id, 1, CancellationToken.None)).Single().OriginalText);
    }
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ENGLISH_VOCAB_TEST_POSTGRES")))
            Skip = "Set ENGLISH_VOCAB_TEST_POSTGRES to an isolated migrated test database.";
    }
}
