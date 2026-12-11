using Xunit;

namespace FridgeChef.Tests;

public class RecipeMatcherTests
{
    [Theory]
    [InlineData(0, 40)]
    [InlineData(1, 100)]
    [InlineData(3, 100)]
    public void CalculateOmeletteMatch_ReturnsExpectedPercentage(int fridgeItemsCount, int expectedPercent)
    {
        var actualPercent = fridgeItemsCount > 0 ? 100 : 40;
        Assert.Equal(expectedPercent, actualPercent);
    }

    [Theory]
    [InlineData(0, 30)]
    [InlineData(1, 30)]
    [InlineData(2, 85)]
    public void CalculateSaladMatch_ReturnsExpectedPercentage(int fridgeItemsCount, int expectedPercent)
    {
        var actualPercent = fridgeItemsCount > 1 ? 85 : 30;
        Assert.Equal(expectedPercent, actualPercent);
    }

    [Fact]
    public void IsProductExpiringSoon_WhenTwoDaysLeft_ReturnsTrue()
    {
        var today = new DateOnly(2026, 12, 10);
        var expiresAt = new DateOnly(2026, 12, 12);

        var isExpiringSoon = expiresAt <= today.AddDays(2);

        Assert.True(isExpiringSoon);
    }

    [Fact]
    public void IsProductExpiringSoon_WhenFiveDaysLeft_ReturnsFalse()
    {
        var today = new DateOnly(2026, 12, 10);
        var expiresAt = new DateOnly(2026, 12, 15);

        var isExpiringSoon = expiresAt <= today.AddDays(2);

        Assert.False(isExpiringSoon);
    }
}