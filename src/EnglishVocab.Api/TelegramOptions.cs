namespace EnglishVocab.Api;

public sealed class TelegramOptions
{
    public bool Enabled { get; set; }
    public string BotToken { get; set; } = string.Empty;
    public int PollingTimeoutSeconds { get; set; } = 25;
}
