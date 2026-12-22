namespace EnglishVocab.Core;

public interface IBotMessenger
{
    Task SendAsync(long chatId, string text, bool showMenu, CancellationToken cancellationToken);
}
