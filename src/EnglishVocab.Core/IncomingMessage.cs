namespace EnglishVocab.Core;

public sealed record IncomingMessage(
    int UpdateId,
    long TelegramUserId,
    long ChatId,
    string FirstName,
    string? LastName,
    string? Text,
    string? PhotoFileId);
