namespace EnglishVocab.Core;

public interface IUserStore
{
    Task<AppUser> GetOrCreateAsync(long telegramUserId, string firstName, string? lastName, CancellationToken cancellationToken);
}
