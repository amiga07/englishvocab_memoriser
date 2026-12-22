namespace EnglishVocab.Core;

public sealed class Capture
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public int TelegramUpdateId { get; set; }
    public string? OriginalText { get; set; }
    public string? TelegramFileId { get; set; }
    public CaptureKind Kind { get; set; }
    public CaptureStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}

public enum CaptureKind
{
    Text,
    Photo
}

public enum CaptureStatus
{
    PendingAnalysis,
    PendingDownload
}
