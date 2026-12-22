namespace EnglishVocab.Core;

public sealed class IncomingMessageHandler(
    IUserStore users,
    ICaptureStore captures,
    IBotMessenger messenger)
{
    public const string AddButton = "📥 Добавить слова";
    public const string EntriesButton = "📋 Мои записи";
    public const string HelpButton = "ℹ️ Помощь";

    public async Task HandleAsync(IncomingMessage message, CancellationToken cancellationToken)
    {
        var user = await users.GetOrCreateAsync(
            message.TelegramUserId,
            message.FirstName,
            message.LastName,
            cancellationToken);

        var text = message.Text?.Trim();
        var command = string.IsNullOrEmpty(text)
            ? null
            : text.Split(' ', 2)[0].Split('@', 2)[0].ToLowerInvariant();

        if (command is "/start" or "/menu")
        {
            await messenger.SendAsync(message.ChatId,
                "Привет! Отправьте английское слово, выражение, предложение или список. Я сохраню их для последующего анализа. Фото пока сохраняется без распознавания.",
                true, cancellationToken);
            return;
        }

        if (command is "/help" || text == HelpButton || text == AddButton)
        {
            await messenger.SendAsync(message.ChatId,
                "Отправьте текст или список слов одним сообщением. Записи можно посмотреть через /captures. Анализ значений и распознавание фото будут добавлены позже.",
                true, cancellationToken);
            return;
        }

        if (command is "/captures" || text == EntriesButton)
        {
            var count = await captures.CountAsync(user.Id, cancellationToken);
            var recent = await captures.GetRecentAsync(user.Id, 5, cancellationToken);
            var lines = recent.Select(c => c.Kind == CaptureKind.Photo
                ? "• Фото (ожидает загрузки и распознавания)"
                : $"• {Preview(c.OriginalText)}");
            var reply = count == 0
                ? "Пока нет сохранённых записей."
                : $"Сохранено записей: {count}. Последние:\n{string.Join("\n", lines)}";
            await messenger.SendAsync(message.ChatId, reply, true, cancellationToken);
            return;
        }

        if (text?.StartsWith('/') == true)
        {
            await messenger.SendAsync(message.ChatId,
                "Неизвестная команда. Доступны /start, /help, /menu и /captures.",
                true, cancellationToken);
            return;
        }

        if (string.IsNullOrWhiteSpace(text) && message.PhotoFileId is null)
        {
            await messenger.SendAsync(message.ChatId,
                "Пока принимаю только текст и фото. Используйте /help.",
                true, cancellationToken);
            return;
        }

        var capture = new Capture
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TelegramUpdateId = message.UpdateId,
            OriginalText = text,
            TelegramFileId = message.PhotoFileId,
            Kind = message.PhotoFileId is null ? CaptureKind.Text : CaptureKind.Photo,
            Status = message.PhotoFileId is null ? CaptureStatus.PendingAnalysis : CaptureStatus.PendingDownload,
            CreatedAt = DateTime.UtcNow
        };

        if (!await captures.SaveIfNewAsync(capture, cancellationToken))
            return;

        await messenger.SendAsync(message.ChatId,
            capture.Kind == CaptureKind.Photo
                ? "Получил фото и сохранил его идентификатор Telegram. Загрузка и распознавание появятся на следующем этапе."
                : "Текст сохранён. Анализ значений появится на следующем этапе.",
            true, cancellationToken);
    }

    private static string Preview(string? text)
    {
        var oneLine = (text ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
        return oneLine.Length <= 80 ? oneLine : oneLine[..80] + "…";
    }
}
