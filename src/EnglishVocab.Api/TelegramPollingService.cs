using EnglishVocab.Core;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace EnglishVocab.Api;

public sealed class TelegramPollingService(
    ITelegramBotClient bot,
    TelegramOptions options,
    IServiceScopeFactory scopeFactory,
    ILogger<TelegramPollingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var offset = 0;
        logger.LogInformation("Telegram long polling started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var updates = await bot.GetUpdates(
                    offset: offset,
                    timeout: options.PollingTimeoutSeconds,
                    cancellationToken: stoppingToken);

                foreach (var update in updates)
                {
                    await ProcessAsync(update, stoppingToken);
                    offset = update.Id + 1;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Telegram polling failed; retrying");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ProcessAsync(Update update, CancellationToken cancellationToken)
    {
        var message = update.Message;
        if (message?.From is null || message.From.IsBot || message.Chat.Type != ChatType.Private)
            return;

        var photoFileId = message.Photo?.LastOrDefault()?.FileId;
        using var scope = scopeFactory.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<IncomingMessageHandler>();
        await handler.HandleAsync(new IncomingMessage(
            update.Id,
            message.From.Id,
            message.Chat.Id,
            message.From.FirstName,
            message.From.LastName,
            message.Text ?? message.Caption,
            photoFileId), cancellationToken);
    }
}
