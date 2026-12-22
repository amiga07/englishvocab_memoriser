using EnglishVocab.Api;
using EnglishVocab.Core;
using EnglishVocab.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Telegram.Bot;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var connectionString = builder.Configuration.GetConnectionString("Postgres");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:Postgres is required.");

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IUserStore, PostgresUserStore>();
builder.Services.AddScoped<ICaptureStore, PostgresCaptureStore>();

var telegram = builder.Configuration.GetSection("Telegram").Get<TelegramOptions>() ?? new TelegramOptions();
if (telegram.Enabled)
{
    if (string.IsNullOrWhiteSpace(telegram.BotToken))
        throw new InvalidOperationException("Telegram:BotToken is required when Telegram:Enabled is true.");
    if (telegram.PollingTimeoutSeconds is < 1 or > 50)
        throw new InvalidOperationException("Telegram:PollingTimeoutSeconds must be between 1 and 50.");

    builder.Services.AddSingleton(telegram);
    builder.Services.AddSingleton<ITelegramBotClient>(_ => new TelegramBotClient(telegram.BotToken));
    builder.Services.AddScoped<IBotMessenger, TelegramMessenger>();
    builder.Services.AddScoped<IncomingMessageHandler>();
    builder.Services.AddHostedService<TelegramPollingService>();
}

var app = builder.Build();

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("UnhandledException");
    logger.LogError(context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error,
        "Unhandled HTTP error");
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new { error = "Внутренняя ошибка сервера" });
}));

app.MapGet("/health/live", () => Results.Ok(new { status = "alive" }));
app.MapGet("/health/ready", async (AppDbContext db, ILoggerFactory loggerFactory, CancellationToken cancellationToken) =>
{
    try
    {
        if (!await db.Database.CanConnectAsync(cancellationToken))
            return Results.StatusCode(503);

        var pendingMigrations = await db.Database.GetPendingMigrationsAsync(cancellationToken);
        return pendingMigrations.Any()
            ? Results.StatusCode(503)
            : Results.Ok(new { status = "ready" });
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
        loggerFactory.CreateLogger("Readiness").LogWarning(exception, "Database is not ready");
        return Results.StatusCode(503);
    }
});

app.Run();
