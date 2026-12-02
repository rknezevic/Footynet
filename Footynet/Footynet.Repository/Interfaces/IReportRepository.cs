using Footynet.Models;

namespace Footynet.Repository.Interfaces;

public interface IReportRepository
{
    Task CreateAsync(Report report);
    // An open report from this reporter about this user, sent after `since`
    Task<bool> HasRecentOpenReportAsync(Guid reporterId, Guid reportedUserId, DateTime since);
    // Newest first; users are included even if they have been deactivated since
    Task<(List<Report> Items, int TotalCount)> GetAsync(ReportStatus? status, int page, int pageSize);
    Task<Report?> GetByIdAsync(Guid id);
    Task UpdateAsync(Report report);
    Task<int> CountOpenAsync();
}
