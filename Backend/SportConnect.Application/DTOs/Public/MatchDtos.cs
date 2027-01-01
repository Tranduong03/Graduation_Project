using System;
using System.Collections.Generic;

namespace SportConnect.Application.DTOs.Public;

public class MatchApprovalCriteriaDto
{
    public bool RequireSkillMatch { get; set; }
    public int? MinExperienceMonths { get; set; }
    public double? MinTrustScore { get; set; }
    public int? MinCompletedMatches { get; set; }
    public bool RequireGenderMatch { get; set; }
    public bool FallbackToManual { get; set; } = true;
}

public class MatchDto
{
    public Guid Id { get; set; }
    public Guid? BookingId { get; set; }
    public string? BookingStatus { get; set; }
    public bool IsVerifiedVenueBooking { get; set; }
    public Guid HostId { get; set; }
    public string HostName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? SkillLevel { get; set; }
    public int MaxPlayers { get; set; }
    public int CurrentPlayers { get; set; }
    public bool ShowPlayerCount { get; set; } = true;
    public bool IsPlayerCountHidden { get; set; }
    public bool IsFull { get; set; }
    public string ApprovalMode { get; set; } = "MANUAL";
    public MatchApprovalCriteriaDto? ApprovalCriteria { get; set; }
    public string? DetachedFromBookingReason { get; set; }
    public decimal FeePerPlayer { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    
    // Additional info
    public string VenueName { get; set; } = string.Empty;
    public string CourtName { get; set; } = string.Empty;
    public string VenueAddress { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    
    public string? Province { get; set; }
    public string? District { get; set; }
    public string? GoogleMapUrl { get; set; }
    public int CourtCount { get; set; }
    public string GenderPreference { get; set; } = "ALL";
    public decimal MaleFee { get; set; }
    public decimal FemaleFee { get; set; }
    public decimal FeeVariance { get; set; }
    public string? MaleSkillLevels { get; set; }
    public string? FemaleSkillLevels { get; set; }
    public string? MaleSkillNotes { get; set; }
    public string? FemaleSkillNotes { get; set; }
    
    public List<MatchPlayerDto> Players { get; set; } = new();
}

public class MatchPlayerDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
    public bool IsGuest { get; set; }
    public string? AutoApprovalNotes { get; set; }
    public double? TrustScore { get; set; }
    public int? NoShowCount { get; set; }
    public int? CompletedMatchesCount { get; set; }
    public string? SportsLevel { get; set; }
    public int? ExperienceMonths { get; set; }
}

public class CreateMatchDto
{
    public Guid? BookingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? SkillLevel { get; set; }
    public int MaxPlayers { get; set; }
    public decimal FeePerPlayer { get; set; }

    // Manual details for external venues
    public string? CustomVenueName { get; set; }
    public string? CustomCourtName { get; set; }
    public DateTime? CustomStartTime { get; set; }
    public DateTime? CustomEndTime { get; set; }
    public string? SportType { get; set; }

    public string? Province { get; set; }
    public string? District { get; set; }
    public string? GoogleMapUrl { get; set; }
    public int CourtCount { get; set; }
    public string GenderPreference { get; set; } = "ALL";
    public decimal MaleFee { get; set; }
    public decimal FemaleFee { get; set; }
    public decimal FeeVariance { get; set; }
    public string? MaleSkillLevels { get; set; }
    public string? FemaleSkillLevels { get; set; }
    public string? MaleSkillNotes { get; set; }
    public string? FemaleSkillNotes { get; set; }
    public bool ShowPlayerCount { get; set; } = true;
    public string ApprovalMode { get; set; } = "MANUAL";
    public MatchApprovalCriteriaDto? ApprovalCriteria { get; set; }
}

public class UpdateMatchDto
{
    public string Title { get; set; } = string.Empty;
    public string? SkillLevel { get; set; }
    public int MaxPlayers { get; set; }
    public decimal FeePerPlayer { get; set; }

    public string? CustomVenueName { get; set; }
    public string? CustomCourtName { get; set; }
    public DateTime? CustomStartTime { get; set; }
    public DateTime? CustomEndTime { get; set; }
    public string? SportType { get; set; }

    public string? Province { get; set; }
    public string? District { get; set; }
    public string? GoogleMapUrl { get; set; }
    public int CourtCount { get; set; }
    public string GenderPreference { get; set; } = "ALL";
    public decimal MaleFee { get; set; }
    public decimal FemaleFee { get; set; }
    public decimal FeeVariance { get; set; }
    public string? MaleSkillLevels { get; set; }
    public string? FemaleSkillLevels { get; set; }
    public string? MaleSkillNotes { get; set; }
    public string? FemaleSkillNotes { get; set; }
    public bool? ShowPlayerCount { get; set; }
    public string? ApprovalMode { get; set; }
    public MatchApprovalCriteriaDto? ApprovalCriteria { get; set; }
}
