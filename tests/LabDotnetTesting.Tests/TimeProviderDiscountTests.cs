using LabDotnetTesting.Api;
using Microsoft.Extensions.Time.Testing;

namespace LabDotnetTesting.Tests;

public sealed class TimeProviderDiscountTests
{
    private readonly DiscountRule _rule = new();

    [Fact]
    public void AppliesTenPercentBeforeNoon()
    {
        FakeTimeProvider time = new(new DateTimeOffset(2026, 6, 1, 11, 0, 0, TimeSpan.Zero));

        decimal total = _rule.Total(100m, time);

        Assert.Equal(90m, total);
    }

    [Fact]
    public void AdvancePastNoonRemovesDiscount()
    {
        FakeTimeProvider time = new(new DateTimeOffset(2026, 6, 1, 11, 59, 0, TimeSpan.Zero));
        Assert.Equal(90m, _rule.Total(100m, time));

        time.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(100m, _rule.Total(100m, time));
    }

    [Fact]
    public void ClockAdapterReadsTheProviderOnEveryCall()
    {
        FakeTimeProvider time = new(new DateTimeOffset(2026, 6, 1, 11, 0, 0, TimeSpan.Zero));
        IClock clock = new TimeProviderClock(time);
        Assert.Equal(90m, _rule.Total(100m, clock));

        time.Advance(TimeSpan.FromHours(2));

        Assert.Equal(100m, _rule.Total(100m, clock));
    }
}
