using Footynet.Models;

namespace Footynet.DTOs;

public class CreateReportDto
{
    public Guid ReportedUserId { get; set; }
    public ReportReason Reason { get; set; }
    // Required when the reason is Other
    public string? Details { get; set; }
}

// A report as the administrator sees it, with both users' names
public class AdminReportDto
{
    public Guid Id { get; set; }
    public ReportReason Reason { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
    public ReportStatus Status { get; set; }
    public Guid ReporterId { get; set; }
    public string ReporterName { get; set; } = string.Empty;
    public string ReporterEmail { get; set; } = string.Empty;
    public Guid ReportedUserId { get; set; }
    public string ReportedName { get; set; } = string.Empty;
    public string ReportedEmail { get; set; } = string.Empty;
    public RoleType ReportedRole { get; set; }
    public bool ReportedIsActive { get; set; }
}
