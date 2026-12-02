using Footynet.DTOs;
using Footynet.Models;

namespace Footynet.Service.Interfaces;

public interface IReportService
{
    Task CreateAsync(Guid reporterId, CreateReportDto dto);
    Task<PaginatedResult<AdminReportDto>> GetReportsAsync(ReportStatus? status, int page, int pageSize);
    Task ResolveAsync(Guid reportId, Guid adminId);
}
