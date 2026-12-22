using EnglishVocab.Core;

namespace EnglishVocab.Tests;

public sealed class IncomingMessageHandlerTests
{
    [Fact]
    public async Task Start_registers_user_and_shows_menu()
    {
        var users = new MemoryUsers();
        var captures = new MemoryCaptures();
        var messenger = new MemoryMessenger();
        var handler = new IncomingMessageHandler(users, captures, messenger);

        await handler.HandleAsync(Message(1, "/start"), CancellationToken.None);

        Assert.Single(users.ByTelegramId);
        Assert.Empty(captures.Items);
        Assert.Single(messenger.Messages);
        Assert.True(messenger.Messages[0].ShowMenu);
    }

    [Fact]
    public async Task Help_shows_instructions_without_saving_a_capture()
    {
        var captures = new MemoryCaptures();
        var messenger = new MemoryMessenger();
        var handler = new IncomingMessageHandler(new MemoryUsers(), captures, messenger);

        await handler.HandleAsync(Message(7, "/help"), CancellationToken.None);

        Assert.Empty(captures.Items);
        Assert.Contains("/captures", messenger.Messages.Single().Text);
    }

    [Fact]
    public async Task Text_is_saved_once_when_update_is_retried()
    {
        var users = new MemoryUsers();
        var captures = new MemoryCaptures();
        var handler = new IncomingMessageHandler(users, captures, new MemoryMessenger());

        await handler.HandleAsync(Message(42, "abate\nby and large"), CancellationToken.None);
        await handler.HandleAsync(Message(42, "abate\nby and large"), CancellationToken.None);

        var saved = Assert.Single(captures.Items);
        Assert.Equal("abate\nby and large", saved.OriginalText);
        Assert.Equal(CaptureKind.Text, saved.Kind);
        Assert.Equal(CaptureStatus.PendingAnalysis, saved.Status);
        Assert.Equal(users.ByTelegramId[123].Id, saved.UserId);
    }

    [Fact]
    public async Task Photo_file_id_is_saved_without_claiming_ocr_is_done()
    {
        var captures = new MemoryCaptures();
        var messenger = new MemoryMessenger();
        var handler = new IncomingMessageHandler(new MemoryUsers(), captures, messenger);

        await handler.HandleAsync(Message(9, null, "telegram-file-id"), CancellationToken.None);

        var saved = Assert.Single(captures.Items);
        Assert.Equal(CaptureKind.Photo, saved.Kind);
        Assert.Equal(CaptureStatus.PendingDownload, saved.Status);
        Assert.Equal("telegram-file-id", saved.TelegramFileId);
        Assert.Contains("распознавание", messenger.Messages.Single().Text);
    }

    [Fact]
    public async Task Menu_lists_only_users_saved_entries()
    {
        var messenger = new MemoryMessenger();
        var handler = new IncomingMessageHandler(new MemoryUsers(), new MemoryCaptures(), messenger);
        await handler.HandleAsync(Message(1, "abate"), CancellationToken.None);
        await handler.HandleAsync(Message(2, "by and large", userId: 456), CancellationToken.None);
        await handler.HandleAsync(Message(3, "/captures"), CancellationToken.None);

        var reply = messenger.Messages.Last().Text;
        Assert.Contains("abate", reply);
        Assert.DoesNotContain("by and large", reply);
        Assert.Contains("Сохранено записей: 1", reply);
    }

    private static IncomingMessage Message(int updateId, string? text, string? photoId = null, long userId = 123) =>
        new(updateId, userId, userId, "Test", null, text, photoId);

    private sealed class MemoryUsers : IUserStore
    {
        public Dictionary<long, AppUser> ByTelegramId { get; } = [];

        public Task<AppUser> GetOrCreateAsync(long telegramUserId, string firstName, string? lastName, CancellationToken cancellationToken)
        {
            if (!ByTelegramId.TryGetValue(telegramUserId, out var user))
            {
                user = new AppUser { Id = Guid.NewGuid(), TelegramUserId = telegramUserId, FirstName = firstName };
                ByTelegramId.Add(telegramUserId, user);
            }
            return Task.FromResult(user);
        }
    }

    private sealed class MemoryCaptures : ICaptureStore
    {
        public List<Capture> Items { get; } = [];

        public Task<bool> SaveIfNewAsync(Capture capture, CancellationToken cancellationToken)
        {
            if (Items.Any(item => item.TelegramUpdateId == capture.TelegramUpdateId))
                return Task.FromResult(false);
            Items.Add(capture);
            return Task.FromResult(true);
        }

        public Task<int> CountAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.Count(item => item.UserId == userId));

        public Task<IReadOnlyList<Capture>> GetRecentAsync(Guid userId, int take, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Capture>>(Items.Where(item => item.UserId == userId)
                .OrderByDescending(item => item.CreatedAt).Take(take).ToList());
    }

    private sealed class MemoryMessenger : IBotMessenger
    {
        public List<(long ChatId, string Text, bool ShowMenu)> Messages { get; } = [];

        public Task SendAsync(long chatId, string text, bool showMenu, CancellationToken cancellationToken)
        {
            Messages.Add((chatId, text, showMenu));
            return Task.CompletedTask;
        }
    }
}
