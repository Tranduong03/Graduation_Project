namespace SportConnect.Application.DTOs.User;

public class PublicUserProfileDto
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? AvatarUrl { get; set; }
    public double TrustScore { get; set; }
    public string? FavPosition { get; set; }
    public string? SportsLevel { get; set; }
    public string? PreferredSports { get; set; }
    public string? PreferredLocations { get; set; }
    public DateTime CreatedAt { get; set; }
}
