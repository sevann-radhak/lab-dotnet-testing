using LabDotnetTesting.Api;
using Moq;

namespace LabDotnetTesting.Tests;

public sealed class DiscountTests
{
    private readonly DiscountRule _rule = new();

    [Fact]
    public void AppliesTenPercentBeforeNoon()
    {
        Mock<IClock> clock = new();
        _ = clock.Setup(item => item.Now).Returns(At(11));

        decimal total = _rule.Total(100m, clock.Object);

        Assert.Equal(90m, total);
    }

    [Fact]
    public void NoDiscountAfterNoon()
    {
        Mock<IClock> clock = new();
        _ = clock.Setup(item => item.Now).Returns(At(13));

        decimal total = _rule.Total(100m, clock.Object);

        Assert.Equal(100m, total);
    }

    [Theory]
    [InlineData(11, 59, 90)]
    [InlineData(12, 0, 100)]
    [InlineData(12, 1, 100)]
    public void NoonBoundary(int hour, int minute, int expected)
    {
        Mock<IClock> clock = new();
        _ = clock.Setup(item => item.Now).Returns(At(hour, minute));

        decimal total = _rule.Total(100m, clock.Object);

        Assert.Equal(expected, total);
    }

    [Theory]
    [InlineData(-3, 90)]
    [InlineData(0, 100)]
    public void HourIsReadInTheClockOffset(int offsetHours, int expected)
    {
        DateTimeOffset instant = new(2026, 6, 1, 14, 30, 0, TimeSpan.Zero);
        Mock<IClock> clock = new();
        _ = clock.Setup(item => item.Now).Returns(instant.ToOffset(TimeSpan.FromHours(offsetHours)));

        decimal total = _rule.Total(100m, clock.Object);

        Assert.Equal(expected, total);
    }

    private static DateTimeOffset At(int hour, int minute = 0)
    {
        return new DateTimeOffset(2026, 6, 1, hour, minute, 0, TimeSpan.Zero);
    }
}
