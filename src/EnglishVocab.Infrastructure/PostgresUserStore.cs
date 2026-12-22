using EnglishVocab.Core;
using Microsoft.EntityFrameworkCore;

namespace EnglishVocab.Infrastructure;

public sealed class PostgresUserStore(AppDbContext db) : IUserStore
{
    public async Task<AppUser> GetOrCreateAsync(
        long telegramUserId,
        string firstName,
        string? lastName,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var now = DateTime.UtcNow;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO app_users (id, telegram_user_id, first_name, last_name, created_at)
            VALUES ({id}, {telegramUserId}, {firstName}, {lastName}, {now})
            ON CONFLICT (telegram_user_id) DO UPDATE
            SET first_name = EXCLUDED.first_name, last_name = EXCLUDED.last_name
            """, cancellationToken);

        return await db.Users.AsNoTracking()
            .SingleAsync(user => user.TelegramUserId == telegramUserId, cancellationToken);
    }
}
