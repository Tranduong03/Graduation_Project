namespace SportConnect.Application.DTOs.Admin;

public class AdminDailyStatDto
{
    public string Date { get; set; } = string.Empty;
    public int BookingsCount { get; set; }
    public decimal Revenue { get; set; }
    public int NewUsersCount { get; set; }
}

public class AdminDashboardStatsDto
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int LockedUsers { get; set; }
    public int NewUsersLast30Days { get; set; }

    public int TotalVenues { get; set; }
    public int ActiveVenues { get; set; }
    public int InactiveVenues { get; set; }
    public int PendingVenues { get; set; }

    public int PendingOwnerRequests { get; set; }

    public int TotalBookings { get; set; }
    public int ConfirmedBookings { get; set; }
    public int TodayBookings { get; set; }
    public decimal TotalRevenue { get; set; }

    public int TotalMatches { get; set; }
    public int OpenMatches { get; set; }
    public int ActiveTeams { get; set; }

    public List<AdminDailyStatDto> Last7Days { get; set; } = [];
    public List<UserListItemDto> RecentUsers { get; set; } = [];
}
