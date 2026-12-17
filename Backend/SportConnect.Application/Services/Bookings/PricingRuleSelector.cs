using SportConnect.Core.Entities;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Bookings;

public class PricingRuleSelector : IPricingRuleSelector
{
    private static readonly TimeSpan BlockDuration = TimeSpan.FromMinutes(30);

    public PriceRule? SelectRule(
        TimeSpan blockStart,
        TimeSpan blockEnd,
        IReadOnlyCollection<PriceRule> rules,
        int dayOfWeek)
    {
        ArgumentNullException.ThrowIfNull(rules);

        if (blockEnd <= blockStart || rules.Count == 0)
        {
            return null;
        }

        return SelectFromSortedRules(blockStart, blockEnd, SortRules(rules), dayOfWeek);
    }

    public decimal CalculateBlockPrice(
        TimeSpan blockStart,
        TimeSpan blockEnd,
        IReadOnlyCollection<PriceRule> rules,
        int dayOfWeek)
    {
        ArgumentNullException.ThrowIfNull(rules);

        if (blockEnd <= blockStart || rules.Count == 0)
        {
            return 0m;
        }

        var applicableRule = SelectFromSortedRules(blockStart, blockEnd, SortRules(rules), dayOfWeek);
        if (applicableRule == null)
        {
            return 0m;
        }

        var durationHours = (decimal)(blockEnd - blockStart).TotalHours;
        return applicableRule.Price * durationHours;
    }

    public decimal CalculateTotalPrice(
        DateTime startTime,
        DateTime endTime,
        IReadOnlyCollection<PriceRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        if (endTime <= startTime || rules.Count == 0)
        {
            return 0m;
        }

        var sortedRules = SortRules(rules);
        var totalPrice = 0m;
        var cursor = startTime;

        // Duyệt theo DateTime và ngắt tại 00:00 để xử lý đúng đặt sân qua nửa đêm hoặc nhiều ngày
        while (cursor < endTime)
        {
            var dayStart = cursor.Date;
            var nextMidnight = dayStart.AddDays(1);
            var dayOfWeek = (int)dayStart.DayOfWeek;

            var nextCursor = cursor.Add(BlockDuration);
            if (nextCursor > endTime)
            {
                nextCursor = endTime;
            }

            if (nextCursor > nextMidnight)
            {
                nextCursor = nextMidnight;
            }

            var blockStart = cursor.TimeOfDay;
            var blockEnd = nextCursor == nextMidnight
                ? TimeSpan.FromHours(24)
                : nextCursor.TimeOfDay;

            var applicableRule = SelectFromSortedRules(blockStart, blockEnd, sortedRules, dayOfWeek);
            if (applicableRule != null)
            {
                var durationHours = (decimal)(blockEnd - blockStart).TotalHours;
                totalPrice += applicableRule.Price * durationHours;
            }

            cursor = nextCursor;
        }

        return totalPrice;
    }

    private static List<PriceRule> SortRules(IReadOnlyCollection<PriceRule> rules) =>
        rules.OrderBy(r => r.EndHour - r.StartHour)
            .ThenBy(r => r.StartHour)
            .ThenBy(r => r.Id)
            .ToList();

    private static PriceRule? SelectFromSortedRules(
        TimeSpan blockStart,
        TimeSpan blockEnd,
        IReadOnlyList<PriceRule> sortedRules,
        int dayOfWeek)
    {
        return sortedRules.FirstOrDefault(r =>
                   r.DayOfWeek == dayOfWeek &&
                   r.StartHour <= blockStart &&
                   r.EndHour >= blockEnd)
               ?? sortedRules.FirstOrDefault(r =>
                   r.DayOfWeek == null &&
                   r.StartHour <= blockStart &&
                   r.EndHour >= blockEnd);
    }
}
