namespace EnglishVocab.Core;

public sealed class AppUser
{
    public Guid Id { get; set; }
    public long TelegramUserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public DateTime CreatedAt { get; set; }
}
