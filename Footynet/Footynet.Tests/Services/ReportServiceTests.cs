using Footynet.DTOs;
using Footynet.Localization;
using Footynet.Models;
using Footynet.Repository.Interfaces;
using Footynet.Service;
using Footynet.Service.Email;
using Microsoft.Extensions.Options;
using Moq;

namespace Footynet.Tests.Services;

public class ReportServiceTests
{
    private readonly Mock<IReportRepository> _reports = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly List<EmailMessage> _sentEmails = [];
    private readonly ReportService _service;
    private readonly Player _player = new() { Id = Guid.NewGuid(), Email = "igrac@example.com", FirstName = "Ivan", LastName = "Horvat" };
    private readonly Club _club = new() { Id = Guid.NewGuid(), Email = "klub@example.com", Name = "NK Primjer" };

    public ReportServiceTests()
    {
        _users.Setup(u => u.GetByIdAsync(_player.Id)).ReturnsAsync(_player);
        _users.Setup(u => u.GetByIdAsync(_club.Id)).ReturnsAsync(_club);
        var queue = new Mock<IEmailQueue>();
        queue.Setup(q => q.Enqueue(It.IsAny<EmailMessage>())).Callback<EmailMessage>(_sentEmails.Add);
        _service = new ReportService(_reports.Object, _users.Object, queue.Object,
            Options.Create(new AppOptions { FrontendUrl = "https://pojacanje.test", AdminNotificationEmails = ["admin@pojacanje.test"] }));
    }

    [Fact]
    public async Task Create_SavesReportAndEmailsAdmin()
    {
        await _service.CreateAsync(_player.Id, new CreateReportDto { ReportedUserId = _club.Id, Reason = ReportReason.Harassment, Details = " Vrijeđali su me u porukama " });

        _reports.Verify(r => r.CreateAsync(It.Is<Report>(x =>
            x.ReporterId == _player.Id && x.ReportedUserId == _club.Id && x.Status == ReportStatus.Open &&
            x.Details == "Vrijeđali su me u porukama")), Times.Once);
        var email = Assert.Single(_sentEmails);
        Assert.Equal("admin@pojacanje.test", email.To);
        Assert.Equal("Nova prijava: NK Primjer", email.Subject);
        Assert.Contains("Uznemiravanje ili vrijeđanje", email.TextBody);
        Assert.Contains("Ivan Horvat", email.TextBody);
        Assert.Contains("https://pojacanje.test/admin/reports", email.TextBody);
    }

    [Fact]
    public async Task Create_ReportingYourself_IsRefused()
    {
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.CreateAsync(_player.Id, new CreateReportDto { ReportedUserId = _player.Id, Reason = ReportReason.Spam }));

        Assert.Equal(AppMessages.Report.Self, ex.Message);
    }

    [Fact]
    public async Task Create_SameUserAgainWhileOpen_IsRefused()
    {
        _reports.Setup(r => r.HasRecentOpenReportAsync(_player.Id, _club.Id, It.IsAny<DateTime>())).ReturnsAsync(true);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.CreateAsync(_player.Id, new CreateReportDto { ReportedUserId = _club.Id, Reason = ReportReason.Spam }));

        Assert.Equal(AppMessages.Report.AlreadyReported, ex.Message);
        Assert.Empty(_sentEmails);
    }

    [Fact]
    public async Task Resolve_MarksReportResolvedByAdmin()
    {
        var report = new Report { Id = Guid.NewGuid(), Status = ReportStatus.Open };
        _reports.Setup(r => r.GetByIdAsync(report.Id)).ReturnsAsync(report);
        var adminId = Guid.NewGuid();

        await _service.ResolveAsync(report.Id, adminId);

        Assert.Equal(ReportStatus.Resolved, report.Status);
        Assert.Equal(adminId, report.ResolvedById);
        Assert.NotNull(report.ResolvedAt);
    }
}
