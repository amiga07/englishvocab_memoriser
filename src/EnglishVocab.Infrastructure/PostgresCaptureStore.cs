using EnglishVocab.Core;
using Microsoft.EntityFrameworkCore;

namespace EnglishVocab.Infrastructure;

public sealed class PostgresCaptureStore(AppDbContext db) : ICaptureStore
{
    public async Task<bool> SaveIfNewAsync(Capture capture, CancellationToken cancellationToken)
    {
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO captures
                (id, user_id, telegram_update_id, original_text, telegram_file_id, kind, status, created_at)
            VALUES
                ({capture.Id}, {capture.UserId}, {capture.TelegramUpdateId}, {capture.OriginalText},
                 {capture.TelegramFileId}, {capture.Kind.ToString()}, {capture.Status.ToString()}, {capture.CreatedAt})
            ON CONFLICT (telegram_update_id) DO NOTHING
            """, cancellationToken);
        return inserted == 1;
    }

    public Task<int> CountAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Captures.CountAsync(capture => capture.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Capture>> GetRecentAsync(Guid userId, int take, CancellationToken cancellationToken) =>
        await db.Captures.AsNoTracking()
            .Where(capture => capture.UserId == userId)
            .OrderByDescending(capture => capture.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
}
