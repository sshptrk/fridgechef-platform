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
    var items = await LoadFridgeItemsAsync(connString);
    return Results.Ok(items.Select(i => new
    {
        id = i.Id,
        name = i.Name,
        quantityGrams = i.QuantityGrams,
        expiresAt = i.ExpiresAt.ToString("yyyy-MM-dd"),
        isExpired = i.ExpiresAt < DateOnly.FromDateTime(DateTime.UtcNow)
    }));
});

app.MapPost("/api/fridge", async (AddFridgeItemRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Name) || request.QuantityGrams <= 0)
    {
        return Results.BadRequest(new { error = "Вкажіть коректну назву продукту та кількість у грамах." });
    }

    var expiresAt = DateOnly.TryParse(request.ExpiresAt, out var parsedDate)
        ? parsedDate
        : DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3));

    await using var conn = new NpgsqlConnection(connString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand(
        "INSERT INTO fridge_items (name, quantity_grams, expires_at) VALUES (@name, @qty, @exp) RETURNING id", conn);
    cmd.Parameters.AddWithValue("name", request.Name.Trim());
    cmd.Parameters.AddWithValue("qty", request.QuantityGrams);
    cmd.Parameters.AddWithValue("exp", expiresAt.ToDateTime(TimeOnly.MinValue));

    var newId = (int)(await cmd.ExecuteScalarAsync() ?? 0);
    return Results.Created($"/api/fridge/{newId}", new
    {
        id = newId,
        name = request.Name.Trim(),
        quantityGrams = request.QuantityGrams,
        expiresAt = expiresAt.ToString("yyyy-MM-dd"),
        isExpired = expiresAt < DateOnly.FromDateTime(DateTime.UtcNow)
    });
});

app.MapDelete("/api/fridge/{id:int}", async (int id) =>
{
    await using var conn = new NpgsqlConnection(connString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand("DELETE FROM fridge_items WHERE id = @id", conn);
    cmd.Parameters.AddWithValue("id", id);
    var affected = await cmd.ExecuteNonQueryAsync();
    return affected > 0 ? Results.NoContent() : Results.NotFound();
});

app.MapGet("/api/recipes/match", async () => Results.Ok(await GetRankedRecipesAsync(connString)));
app.MapGet("/api/recipes/recommendations", async () => Results.Ok(await GetRankedRecipesAsync(connString)));

app.Run();

static async Task<List<FridgeItemRecord>> LoadFridgeItemsAsync(string connectionString)
{
    var items = new List<FridgeItemRecord>();
    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();
    await using var cmd = new NpgsqlCommand(
        "SELECT id, name, quantity_grams, expires_at FROM fridge_items ORDER BY expires_at ASC", conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        items.Add(new FridgeItemRecord(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetInt32(2),
            DateOnly.FromDateTime(reader.GetDateTime(3))));
    }

    return items;
}

static async Task<IReadOnlyList<object>> GetRankedRecipesAsync(string connectionString)
{
    var fridgeItems = await LoadFridgeItemsAsync(connectionString);
    var today = DateOnly.FromDateTime(DateTime.UtcNow);
    var catalog = RecipeRecommendationCalculator.GetDefaultCatalog();

    return catalog
        .Select(recipe =>
        {
            var coverage = RecipeRecommendationCalculator.CalculateCoverage(recipe, fridgeItems, today);
            var missing = RecipeRecommendationCalculator.GetMissingIngredients(recipe, fridgeItems, today);
            return new
            {
                id = recipe.Id,
                title = recipe.Title,
                coverageCoefficient = coverage,
                matchPercent = (int)Math.Round(coverage * 100),
                calories = recipe.Calories,
                cookTimeMin = recipe.CookTimeMin,
                missingIngredients = missing
            };
        })
        .OrderByDescending(r => r.coverageCoefficient)
        .ThenBy(r => r.cookTimeMin)
        .ToList();
}

static async Task InitDatabaseAsync(string connectionString)
{
    for (var i = 0; i < 10; i++)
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

public record AddFridgeItemRequest(string Name, int QuantityGrams, string? ExpiresAt);

public record FridgeItemRecord(int Id, string Name, int QuantityGrams, DateOnly ExpiresAt);

public record RecipeRequirement(string IngredientName, int RequiredGrams, bool IsOptional = false);

public record RecipeDefinition(
    int Id,
    string Title,
    int Calories,
    int CookTimeMin,
    IReadOnlyList<RecipeRequirement> Ingredients);

public static class RecipeRecommendationCalculator
{
    public static IReadOnlyList<RecipeDefinition> GetDefaultCatalog() =>
    [
        new RecipeDefinition(
            1,
            "Омлет із сиром та томатами",
            320,
            15,
            [
                new RecipeRequirement("Яйця курячі", 180),
                new RecipeRequirement("Сир твердий", 60),
                new RecipeRequirement("Томати", 100)
            ]),
        new RecipeDefinition(
            2,
            "Салат із курячим філе та овочами",
            280,
            20,
            [
                new RecipeRequirement("Куряче філе", 200),
                new RecipeRequirement("Томати", 120),
                new RecipeRequirement("Огірки", 100),
                new RecipeRequirement("Оливкова олія", 15, IsOptional: true)
            ]),
        new RecipeDefinition(
            3,
            "Вівсянка з яблуком та корицею",
            250,
            10,
            [
                new RecipeRequirement("Вівсяні пластівці", 80),
                new RecipeRequirement("Яблуко", 120),
                new RecipeRequirement("Молоко", 150)
            ]),
        new RecipeDefinition(
            4,
            "Сирники класичні зі сметаною",
            390,
            25,
            [
                new RecipeRequirement("Сир кисломолочний", 250),
                new RecipeRequirement("Яйця курячі", 60),
                new RecipeRequirement("Борошно пшеничне", 40)
            ])
    ];

    public static double CalculateCoverage(
        RecipeDefinition recipe,
        IReadOnlyCollection<FridgeItemRecord> availableItems,
        DateOnly currentDate)
    {
        var required = recipe.Ingredients.Where(i => !i.IsOptional).ToList();
        if (required.Count == 0)
        {
            return 1.0;
        }

        var validStock = availableItems
            .Where(f => f.QuantityGrams > 0 && f.ExpiresAt >= currentDate)
            .GroupBy(f => f.Name.Trim().ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.Sum(x => x.QuantityGrams));

        var matchedCount = required.Count(req =>
            validStock.TryGetValue(req.IngredientName.Trim().ToLowerInvariant(), out var qty)
            && qty >= req.RequiredGrams);

        return Math.Round((double)matchedCount / required.Count, 4);
    }

    public static IReadOnlyList<string> GetMissingIngredients(
        RecipeDefinition recipe,
        IReadOnlyCollection<FridgeItemRecord> availableItems,
        DateOnly currentDate)
    {
        var validStock = availableItems
            .Where(f => f.QuantityGrams > 0 && f.ExpiresAt >= currentDate)
            .GroupBy(f => f.Name.Trim().ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.Sum(x => x.QuantityGrams));

        return recipe.Ingredients
            .Where(i => !i.IsOptional)
            .Where(req =>
                !validStock.TryGetValue(req.IngredientName.Trim().ToLowerInvariant(), out var qty)
                || qty < req.RequiredGrams)
            .Select(req => $"{req.IngredientName} ({req.RequiredGrams} г)")
            .ToList();
    }
}
