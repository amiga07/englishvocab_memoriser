using EnglishVocab.Core;
using Telegram.Bot;
using Telegram.Bot.Types.ReplyMarkups;

namespace EnglishVocab.Api;

public sealed class TelegramMessenger(ITelegramBotClient bot) : IBotMessenger
{
    private static readonly ReplyKeyboardMarkup MainMenu = new(new[]
    {
        new[] { new KeyboardButton(IncomingMessageHandler.AddButton) },
        new[] { new KeyboardButton(IncomingMessageHandler.EntriesButton) },
        new[] { new KeyboardButton(IncomingMessageHandler.HelpButton) }
    }) { ResizeKeyboard = true };

    public async Task SendAsync(long chatId, string text, bool showMenu, CancellationToken cancellationToken)
    {
        await bot.SendMessage(chatId, text,
            replyMarkup: showMenu ? MainMenu : null,
            cancellationToken: cancellationToken);
    }
}
