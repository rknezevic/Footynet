namespace Footynet.Models;

public class Club : User
{
    public override RoleType Role => RoleType.Club;
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string CountyName { get; set; } = string.Empty;
    public Guid LeagueId { get; set; }
    public string? Phone { get; set; }

    public League League { get; set; } = null!;
    public bool IsApproved { get; set; } = true;

    public ICollection<JobAd> JobAds { get; set; } = [];
    // Proof sent at registration; only for admins (never Include it outside the admin pages)
    public ICollection<ClubDocument> Documents { get; set; } = [];
}
