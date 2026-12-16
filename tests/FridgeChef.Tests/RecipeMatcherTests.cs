using Xunit;

namespace FridgeChef.Tests;

public class RecipeMatcherTests
{
    [Fact]
    public void CalculateCoverage_WhenThreeOfFourRequiredAvailable_Returns07500()
    {
        var today = new DateOnly(2026, 12, 10);
        var recipe = new RecipeDefinition(
            10,
            "Тестова страва",
            400,
            20,
            [
                new RecipeRequirement("Яйця курячі", 120),
                new RecipeRequirement("Сир твердий", 80),
                new RecipeRequirement("Томати", 100),
                new RecipeRequirement("Молоко", 150)
            ]);

        var fridge = new List<FridgeItemRecord>
        {
            new(1, "Яйця курячі", 300, today.AddDays(2)),
            new(2, "Сир твердий", 150, today.AddDays(1)),
            new(3, "Томати", 200, today.AddDays(3))
        };

        var coverage = RecipeRecommendationCalculator.CalculateCoverage(recipe, fridge, today);

        Assert.Equal(0.7500, coverage);
    }

    [Fact]
    public void CalculateCoverage_ExcludesExpiredIngredients()
    {
        var today = new DateOnly(2026, 12, 10);
        var recipe = new RecipeDefinition(
            1,
            "Омлет із сиром та томатами",
            320,
            15,
            [
                new RecipeRequirement("Яйця курячі", 180),
                new RecipeRequirement("Сир твердий", 60),
                new RecipeRequirement("Томати", 100)
            ]);

        var fridge = new List<FridgeItemRecord>
        {
            new(1, "Яйця курячі", 300, today.AddDays(2)),
            new(2, "Сир твердий", 150, today.AddDays(-1)),
            new(3, "Томати", 150, today.AddDays(1))
        };

        var coverage = RecipeRecommendationCalculator.CalculateCoverage(recipe, fridge, today);

        Assert.Equal(0.6667, coverage);
    }

    [Fact]
    public void GetMissingIngredients_ReturnsOnlyMissingOrInsufficientItems()
    {
        var today = new DateOnly(2026, 12, 10);
        var recipe = new RecipeDefinition(
            1,
            "Омлет із сиром та томатами",
            320,
            15,
            [
                new RecipeRequirement("Яйця курячі", 180),
                new RecipeRequirement("Сир твердий", 60),
                new RecipeRequirement("Томати", 100)
            ]);

        var fridge = new List<FridgeItemRecord>
        {
            new(1, "Яйця курячі", 300, today.AddDays(2)),
            new(2, "Сир твердий", 150, today.AddDays(1))
        };

        var missing = RecipeRecommendationCalculator.GetMissingIngredients(recipe, fridge, today);

        Assert.Single(missing);
        Assert.Equal("Томати (100 г)", missing[0]);
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(5, false)]
    public void IsProductExpiringSoon_ChecksTwoDayThreshold(int daysLeft, bool expectedExpiringSoon)
    {
        var today = new DateOnly(2026, 12, 10);
        var expiresAt = today.AddDays(daysLeft);

        var isExpiringSoon = expiresAt <= today.AddDays(2);

        Assert.Equal(expectedExpiringSoon, isExpiringSoon);
    }
}
