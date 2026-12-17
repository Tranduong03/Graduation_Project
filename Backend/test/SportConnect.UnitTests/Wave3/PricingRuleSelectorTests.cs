using FluentAssertions;
using SportConnect.Core.Entities;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Services.Bookings;

namespace SportConnect.UnitTests.Wave3;

public class PricingRuleSelectorTests
{
    [Fact]
    public void SelectRule_And_CalculateBlockPrice_ApplyDayOfWeekAndNarrowestRangePrecedence()
    {
        IPricingRuleSelector selector = new PricingRuleSelector();
        var wideDayRule = new PriceRule { DayOfWeek = (int)DayOfWeek.Saturday, StartHour = TimeSpan.FromHours(16), EndHour = TimeSpan.FromHours(21), Price = 120000m };
        var narrowDayRule = new PriceRule { DayOfWeek = (int)DayOfWeek.Saturday, StartHour = TimeSpan.FromHours(17), EndHour = TimeSpan.FromHours(19), Price = 150000m };
        var narrowAllDayRule = new PriceRule { DayOfWeek = null, StartHour = TimeSpan.FromHours(17), EndHour = TimeSpan.FromHours(18), Price = 90000m };
        var wideAllDayRule = new PriceRule { DayOfWeek = null, StartHour = TimeSpan.FromHours(6), EndHour = TimeSpan.FromHours(22), Price = 70000m };

        var rules = new[] { wideDayRule, narrowAllDayRule, wideAllDayRule, narrowDayRule };

        // Exact day narrowest rule wins over exact day wide rule & all-day rules
        var selectedSat1730 = selector.SelectRule(new TimeSpan(17, 0, 0), new TimeSpan(17, 30, 0), rules, (int)DayOfWeek.Saturday);
        selectedSat1730.Should().BeSameAs(narrowDayRule);
        selector.CalculateBlockPrice(new TimeSpan(17, 0, 0), new TimeSpan(17, 30, 0), rules, (int)DayOfWeek.Saturday).Should().Be(75000m);

        // Exact day wide rule still wins over narrow null-day rule on Saturday 19:00-19:30
        var selectedSat1900 = selector.SelectRule(new TimeSpan(19, 0, 0), new TimeSpan(19, 30, 0), rules, (int)DayOfWeek.Saturday);
        selectedSat1900.Should().BeSameAs(wideDayRule);

        // On Monday (no day-specific rule), narrow all-day rule wins at 17:00-17:30, wide all-day wins at 08:00-08:30
        selector.SelectRule(new TimeSpan(17, 0, 0), new TimeSpan(17, 30, 0), rules, (int)DayOfWeek.Monday).Should().BeSameAs(narrowAllDayRule);
        selector.SelectRule(new TimeSpan(8, 0, 0), new TimeSpan(8, 30, 0), rules, (int)DayOfWeek.Monday).Should().BeSameAs(wideAllDayRule);

        // Odd 15-min closing block scales linearly (150k * 0.25h = 37,500)
        selector.CalculateBlockPrice(new TimeSpan(17, 0, 0), new TimeSpan(17, 15, 0), rules, (int)DayOfWeek.Saturday).Should().Be(37500m);

        // Outside all rules -> null & 0 price
        selector.SelectRule(new TimeSpan(23, 0, 0), new TimeSpan(23, 30, 0), rules, (int)DayOfWeek.Monday).Should().BeNull();
        selector.CalculateBlockPrice(new TimeSpan(23, 0, 0), new TimeSpan(23, 30, 0), rules, (int)DayOfWeek.Monday).Should().Be(0m);
    }

    [Fact]
    public void CalculateTotalPrice_Accumulates30MinuteAndOddTrailingBlocksAcrossRules()
    {
        IPricingRuleSelector selector = new PricingRuleSelector();
        var morningRule = new PriceRule { DayOfWeek = null, StartHour = TimeSpan.FromHours(6), EndHour = TimeSpan.FromHours(12), Price = 80000m };
        var noonRule = new PriceRule { DayOfWeek = null, StartHour = TimeSpan.FromHours(12), EndHour = TimeSpan.FromHours(17), Price = 100000m };
        var day = new DateTime(2026, 8, 12, 0, 0, 0, DateTimeKind.Utc);

        // 11:30 -> 12:45 = 30m @ 80k (40k) + 30m @ 100k (50k) + 15m @ 100k (25k) = 115k
        var total = selector.CalculateTotalPrice(day.AddHours(11).AddMinutes(30), day.AddHours(12).AddMinutes(45), new[] { morningRule, noonRule });
        total.Should().Be(115000m);

        selector.CalculateTotalPrice(day.AddHours(12), day.AddHours(12), new[] { morningRule }).Should().Be(0m);
        selector.CalculateTotalPrice(day.AddHours(13), day.AddHours(12), new[] { morningRule }).Should().Be(0m);
        Assert.Throws<ArgumentNullException>(() => selector.SelectRule(TimeSpan.Zero, TimeSpan.FromMinutes(30), null!, 1));
        Assert.Throws<ArgumentNullException>(() => selector.CalculateBlockPrice(TimeSpan.Zero, TimeSpan.FromMinutes(30), null!, 1));
        Assert.Throws<ArgumentNullException>(() => selector.CalculateTotalPrice(day, day.AddHours(1), null!));

        // Inverted block or rule covering only half of block returns null / 0m
        var partialRule = new PriceRule { DayOfWeek = null, StartHour = TimeSpan.FromHours(17), EndHour = new TimeSpan(17, 15, 0), Price = 100000m };
        selector.SelectRule(TimeSpan.FromHours(17), new TimeSpan(17, 30, 0), new[] { partialRule }, 1).Should().BeNull();
        selector.CalculateBlockPrice(new TimeSpan(17, 30, 0), TimeSpan.FromHours(17), new[] { morningRule }, 1).Should().Be(0m);
    }

    [Fact]
    public void CalculateTotalPrice_HandlesMidnightEndingAndMultiDayCrossMidnightBookings()
    {
        IPricingRuleSelector selector = new PricingRuleSelector();
        var saturday = new DateTime(2026, 8, 15, 0, 0, 0, DateTimeKind.Utc); // Saturday
        var satLateRule = new PriceRule { DayOfWeek = (int)DayOfWeek.Saturday, StartHour = TimeSpan.FromHours(22), EndHour = TimeSpan.FromHours(24), Price = 140000m };
        var sunEarlyRule = new PriceRule { DayOfWeek = (int)DayOfWeek.Sunday, StartHour = TimeSpan.Zero, EndHour = TimeSpan.FromHours(6), Price = 80000m };

        // Booking ending exactly at midnight 22:00 -> 00:00 next day must NOT return 0!
        var midnightTotal = selector.CalculateTotalPrice(saturday.AddHours(22), saturday.AddDays(1), new[] { satLateRule, sunEarlyRule });
        midnightTotal.Should().Be(280000m); // 2h * 140k

        // Multi-day crossing midnight: Sat 23:00 -> Sun 01:00 (1h Sat @ 140k + 1h Sun @ 80k = 220k)
        var crossDayTotal = selector.CalculateTotalPrice(saturday.AddHours(23), saturday.AddDays(1).AddHours(1), new[] { satLateRule, sunEarlyRule });
        crossDayTotal.Should().Be(220000m);
    }
}
