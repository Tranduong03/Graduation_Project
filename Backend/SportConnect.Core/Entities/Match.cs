using SportConnect.Core.Constants;

namespace SportConnect.Core.Entities;

public class Match
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? BookingId { get; set; }
    public Guid HostId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? SkillLevel { get; set; } // Ví dụ: BEGINNER, INTERMEDIATE, ADVANCED
    public int MaxPlayers { get; set; }
    public decimal FeePerPlayer { get; set; }

    /// <summary>
    /// Trạng thái: OPEN, FULL, COMPLETED, CANCELLED
    /// </summary>
    public string Status { get; set; } = "OPEN";

    public bool ShowPlayerCount { get; set; } = true;
    public string ApprovalMode { get; set; } = MatchApprovalModes.Manual;
    public string? ApprovalCriteriaJson { get; set; }
    public string? DetachedFromBookingReason { get; set; }
    public string? MetadataJson { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Manual details for external venues (used if BookingId is null)
    public string? CustomVenueName { get; set; }
    public string? CustomCourtName { get; set; }
    public DateTime? CustomStartTime { get; set; }
    public DateTime? CustomEndTime { get; set; }
    public string? SportType { get; set; }

    // New fields for detailed match settings
    public string? Province { get; set; }
    public string? District { get; set; }
    public string? GoogleMapUrl { get; set; }
    public int CourtCount { get; set; } = 1;
    public string GenderPreference { get; set; } = "ALL";
    public decimal MaleFee { get; set; }
    public decimal FemaleFee { get; set; }
    public decimal FeeVariance { get; set; }
    public string? MaleSkillLevels { get; set; }
    public string? FemaleSkillLevels { get; set; }
    public string? MaleSkillNotes { get; set; }
    public string? FemaleSkillNotes { get; set; }

    // Navigation properties
    public Booking? Booking { get; set; }
    public User Host { get; set; } = null!;
    public ICollection<MatchPlayer> MatchPlayers { get; set; } = new List<MatchPlayer>();
}