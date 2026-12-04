using Footynet.Models;

namespace Footynet.DTOs;

public class CreateApplicationDto
{
    public Guid JobAdId { get; set; }
    public string? CoverLetter { get; set; }
}

public class PlayerProfileDto
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    // Calculated from DateOfBirth; older profiles without a date of birth show the age they entered
    public int Age { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string City { get; set; } = string.Empty;
    public string County { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public PrefeeredFootType PrefeeredFootType { get; set; }
    // In the player's chosen order; the first one is the main position
    public List<PositionType> Positions { get; set; } = [];
    public AvailabilityStatus Availability { get; set; }
    public List<CareerEntryDto> Career { get; set; } = [];
    public string? PhotoUrl { get; set; }
    public string? HnsProfileUrl { get; set; }
    // ISO 3166-1 alpha-2 code; null for older profiles that never set it
    public string? Nationality { get; set; }

    public static PlayerProfileDto From(Player player) => new()
    {
        Id = player.Id,
        PhotoUrl = PhotoUrls.For(player.Id, player.PhotoUpdatedAt),
        FirstName = player.FirstName,
        LastName = player.LastName,
        Age = player.AgeOn(DateOnly.FromDateTime(DateTime.UtcNow)),
        DateOfBirth = player.DateOfBirth,
        Description = player.Description ?? "",
        PrefeeredFootType = player.PrefeeredFootType,
        City = player.City,
        County = player.CountyName,
        Positions = player.Positions.OrderBy(p => p.SortOrder).Select(p => p.Position).ToList(),
        Availability = player.Availability,
        HnsProfileUrl = player.HnsProfileUrl,
        Nationality = player.Nationality,
        Career = player.CareerEntries
            .OrderBy(c => c.SortOrder)
            .Select(c => new CareerEntryDto { ClubName = c.ClubName, FromYear = c.FromYear, ToYear = c.ToYear })
            .ToList()
    };
}

public class CareerEntryDto
{
    public string ClubName { get; set; } = string.Empty;
    public int? FromYear { get; set; }
    public int? ToYear { get; set; }
}

public class UpdatePlayerProfileDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    // Null keeps the stored value (players who registered before the date of birth existed may leave it empty)
    public DateOnly? DateOfBirth { get; set; }
    public string Description { get; set; } = string.Empty;
    public PrefeeredFootType PrefeeredFootType { get; set; }
    public string City { get; set; } = string.Empty;
    public string County { get; set; } = string.Empty;
    // Replaces all positions, in the given order (first = main position)
    public List<PositionType> Positions { get; set; } = [];
    public AvailabilityStatus Availability { get; set; }
    // Null keeps the stored link (older app versions don't send it), an empty string removes it
    public string? HnsProfileUrl { get; set; }
    // ISO 3166-1 alpha-2 code; null keeps the stored value
    public string? Nationality { get; set; }
    // Replaces the whole career list, in the given order
    public List<CareerEntryDto> Career { get; set; } = [];
}

// Application as shown to the club, with the applicant's public profile (no email or password data)
public class ClubApplicationDto
{
    public Guid Id { get; set; }
    public Guid JobAdId { get; set; }
    public Guid PlayerId { get; set; }
    public string? CoverLetter { get; set; }
    public StatusType Status { get; set; }
    public DateTime AppliedAt { get; set; }
    public PlayerProfileDto Player { get; set; } = new();
}

public class JobApplicationResponseDto
{
    public Guid Id { get; set; }
    public Guid PlayerId { get; set; }
    public Guid JobAdId { get; set; }
    public DateTime AppliedAt { get; set; }
    public string Status { get; set; } = string.Empty;
}
