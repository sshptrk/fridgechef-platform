using Npgsql;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<ExpirationCheckWorker>();
var host = builder.Build();
host.Run();

public class ExpirationCheckWorker(ILogger<ExpirationCheckWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var dbHost = Environment.GetEnvironmentVariable("DB_HOST") ?? "db";
        var dbPort = Environment.GetEnvironmentVariable("DB_PORT") ?? "5432";
        var dbName = Environment.GetEnvironmentVariable("POSTGRES_DB") ?? "fridgechef_db";
        var dbUser = Environment.GetEnvironmentVariable("POSTGRES_USER") ?? "fridgechef_user";
        var dbPass = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? "";
        var intervalSec = int.TryParse(Environment.GetEnvironmentVariable("WORKER_CHECK_INTERVAL_SECONDS"), out var s) ? s : 60;
        var provider = Environment.GetEnvironmentVariable("NOTIFICATION_PROVIDER") ?? "Mock";

        var connString = $"Host={dbHost};Port={dbPort};Database={dbName};Username={dbUser};Password={dbPass}";

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var conn = new NpgsqlConnection(connString);
                await conn.OpenAsync(stoppingToken);
                await using var cmd = new NpgsqlCommand(
                    "SELECT name, expires_at FROM fridge_items WHERE expires_at <= CURRENT_DATE + INTERVAL '2 days'", conn);
                await using var reader = await cmd.ExecuteReaderAsync(stoppingToken);

                while (await reader.ReadAsync(stoppingToken))
                {
                    var name = reader.GetString(0);
                    var expires = reader.GetDateTime(1).ToString("yyyy-MM-dd");
                    logger.LogInformation("[{Provider} Notification] Увага! Термін придатності продукту '{Name}' спливає {Expires}.", provider, name, expires);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning("Помилка перевірки бази даних у воркері: {Message}", ex.Message);
            }

            await Task.Delay(TimeSpan.FromSeconds(intervalSec), stoppingToken);
        }
    }
}