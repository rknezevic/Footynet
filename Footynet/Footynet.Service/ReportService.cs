using Footynet.DTOs;
using Footynet.Localization;
using Footynet.Models;
using Footynet.Repository.Interfaces;
using Footynet.Service.Email;
using Footynet.Service.Interfaces;
using Microsoft.Extensions.Options;

namespace Footynet.Service;

public class ReportService : IReportService
{
    // The same user can't be reported again by the same person while an earlier report is open and this recent
    private static readonly TimeSpan RepeatWindow = TimeSpan.FromHours(24);

    private readonly IReportRepository _reportRepository;
    private readonly IUserRepository _userRepository;
    private readonly IEmailQueue _emailQueue;
    private readonly AppOptions _appOptions;

    public ReportService(IReportRepository reportRepository, IUserRepository userRepository, IEmailQueue emailQueue, IOptions<AppOptions> appOptions)
    {
        _reportRepository = reportRepository;
        _userRepository = userRepository;
        _emailQueue = emailQueue;
        _appOptions = appOptions.Value;
    }

    public async Task CreateAsync(Guid reporterId, CreateReportDto dto)
    {
        if (dto.ReportedUserId == reporterId)
            throw new InvalidOperationException(AppMessages.Report.Self);

        var reporter = await _userRepository.GetByIdAsync(reporterId)
            ?? throw new KeyNotFoundException(AppMessages.User.NotFound);
        var reported = await _userRepository.GetByIdAsync(dto.ReportedUserId)
            ?? throw new KeyNotFoundException(AppMessages.User.NotFound);

        if (await _reportRepository.HasRecentOpenReportAsync(reporterId, reported.Id, DateTime.UtcNow - RepeatWindow))
            throw new InvalidOperationException(AppMessages.Report.AlreadyReported);

        var report = new Report
        {
            Id = Guid.NewGuid(),
            ReporterId = reporterId,
            ReportedUserId = reported.Id,
            Reason = dto.Reason,
            Details = string.IsNullOrWhiteSpace(dto.Details) ? null : dto.Details.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        await _reportRepository.CreateAsync(report);

        var link = $"{_appOptions.FrontendUrl.TrimEnd('/')}/admin/reports";
        foreach (var (email, language) in await AdminRecipients.GetAsync(_appOptions, _userRepository))
            _emailQueue.Enqueue(EmailTemplates.ReportCreated(email, language,
                AdminRecipients.DisplayName(reporter), AdminRecipients.DisplayName(reported), report.Reason, report.Details, link));
    }

    public async Task<PaginatedResult<AdminReportDto>> GetReportsAsync(ReportStatus? status, int page, int pageSize)
    {
        var (items, total) = await _reportRepository.GetAsync(status, page, pageSize);
        return new PaginatedResult<AdminReportDto>
        {
            Items = items.Select(r => new AdminReportDto
            {
                Id = r.Id,
                Reason = r.Reason,
                Details = r.Details,
                CreatedAt = r.CreatedAt,
                Status = r.Status,
                ReporterId = r.ReporterId,
                ReporterName = AdminRecipients.DisplayName(r.Reporter),
                ReporterEmail = r.Reporter.Email,
                ReportedUserId = r.ReportedUserId,
                ReportedName = AdminRecipients.DisplayName(r.ReportedUser),
                ReportedEmail = r.ReportedUser.Email,
                ReportedRole = r.ReportedUser.Role,
                ReportedIsActive = r.ReportedUser.IsActive
            }),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task ResolveAsync(Guid reportId, Guid adminId)
    {
        var report = await _reportRepository.GetByIdAsync(reportId)
            ?? throw new KeyNotFoundException(AppMessages.Report.NotFound);
        if (report.Status == ReportStatus.Resolved)
            return;

        report.Status = ReportStatus.Resolved;
        report.ResolvedAt = DateTime.UtcNow;
        report.ResolvedById = adminId;
        await _reportRepository.UpdateAsync(report);
    }
}
