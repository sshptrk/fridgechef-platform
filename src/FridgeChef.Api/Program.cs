using Npgsql;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();
app.UseCors();
app.UseHttpMetrics();

var dbHost = Environment.GetEnvironmentVariable("DB_HOST") ?? "db";
var dbPort = Environment.GetEnvironmentVariable("DB_PORT") ?? "5432";
var dbName = Environment.GetEnvironmentVariable("POSTGRES_DB") ?? "fridgechef_db";
var dbUser = Environment.GetEnvironmentVariable("POSTGRES_USER") ?? "fridgechef_user";
var dbPass = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? "";
var connString = $"Host={dbHost};Port={dbPort};Database={dbName};Username={dbUser};Password={dbPass}";

await InitDatabaseAsync(connString);

app.MapMetrics();

app.MapMethods("/health", new[] { "GET", "HEAD" }, async () =>
{
    try
    {
        await using var conn = new NpgsqlConnection(connString);
        await conn.OpenAsync();
        return Results.Ok(new { status = "Healthy", database = "Connected", timestamp = DateTime.UtcNow });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Database connection failed: {ex.Message}", statusCode: 503);
    }
});

app.MapGet("/api/fridge", async () =>
{
    var items = new List<object>();
    await using var conn = new NpgsqlConnection(connString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand("SELECT id, name, quantity_grams, expires_at FROM fridge_items ORDER BY expires_at ASC", conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        items.Add(new
        {
            id = reader.GetInt32(0),
            name = reader.GetString(1),
            quantityGrams = reader.GetInt32(2),
            expiresAt = reader.GetDateTime(3).ToString("yyyy-MM-dd")
        });
    }
    return Results.Ok(items);
});

app.MapGet("/api/recipes/match", async () =>
{
    await using var conn = new NpgsqlConnection(connString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM fridge_items", conn);
    var count = (long)(await cmd.ExecuteScalarAsync() ?? 0);

    var recipes = new[]
    {
        new { id = 1, title = "Омлет із сиром та томатами", matchPercent = count > 0 ? 100 : 40, calories = 320, cookTimeMin = 15 },
        new { id = 2, title = "Салат із курячим філе та овочами", matchPercent = count > 1 ? 85 : 30, calories = 280, cookTimeMin = 20 },
        new { id = 3, title = "Вівсянка з яблуком та корицею", matchPercent = 70, calories = 250, cookTimeMin = 10 }
    };
    return Results.Ok(recipes);
});

app.Run();

static async Task InitDatabaseAsync(string connectionString)
{
    for (int i = 0; i < 10; i++)
    {
        try
        {
            await using var conn = new NpgsqlConnection(connectionString);
            await conn.OpenAsync();
            var sql = """
                CREATE TABLE IF NOT EXISTS fridge_items (
                    id SERIAL PRIMARY KEY,
                    name VARCHAR(100) NOT NULL,
                    quantity_grams INT NOT NULL,
                    expires_at DATE NOT NULL
                );
                INSERT INTO fridge_items (name, quantity_grams, expires_at)
                SELECT 'Яйця курячі', 300, CURRENT_DATE + INTERVAL '2 days'
                WHERE NOT EXISTS (SELECT 1 FROM fridge_items);
                INSERT INTO fridge_items (name, quantity_grams, expires_at)
                SELECT 'Сир твердий', 150, CURRENT_DATE + INTERVAL '1 day'
                WHERE (SELECT COUNT(*) FROM fridge_items) = 1;
            """;
            await using var cmd = new NpgsqlCommand(sql, conn);
            await cmd.ExecuteNonQueryAsync();
            break;
        }
        catch
        {
            await Task.Delay(2000);
        }
    }
}
