namespace Footynet.Models;

// A user's report of another user's behaviour, reviewed by an administrator
public class Report
{
    public Guid Id { get; set; }
    public Guid ReporterId { get; set; }
    public Guid ReportedUserId { get; set; }
    public ReportReason Reason { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
    public ReportStatus Status { get; set; } = ReportStatus.Open;
    public DateTime? ResolvedAt { get; set; }
    public Guid? ResolvedById { get; set; }

    public User Reporter { get; set; } = null!;
    public User ReportedUser { get; set; } = null!;
}

public enum ReportReason
{
    Harassment = 0,
    Spam = 1,
    FakeProfile = 2,
    InappropriateContent = 3,
    Other = 4
}

public enum ReportStatus
{
    Open = 0,
    Resolved = 1
}
