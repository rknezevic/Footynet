using Footynet.Data;
using Footynet.Models;
using Footynet.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Footynet.Repository;

public class ReportRepository : IReportRepository
{
    private readonly FootynetDbContext _context;

    public ReportRepository(FootynetDbContext context)
    {
        _context = context;
    }

    public async Task CreateAsync(Report report)
    {
        _context.Reports.Add(report);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> HasRecentOpenReportAsync(Guid reporterId, Guid reportedUserId, DateTime since)
    {
        return await _context.Reports.AnyAsync(r =>
            r.ReporterId == reporterId && r.ReportedUserId == reportedUserId &&
            r.Status == ReportStatus.Open && r.CreatedAt >= since);
    }

    public async Task<(List<Report> Items, int TotalCount)> GetAsync(ReportStatus? status, int page, int pageSize)
    {
        // IgnoreQueryFilters: a reported user may already be deactivated, and the report must still show
        var query = _context.Reports.IgnoreQueryFilters()
            .Where(r => status == null || r.Status == status);

        var total = await query.CountAsync();
        var items = await query
            .Include(r => r.Reporter)
            .Include(r => r.ReportedUser)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync();
        return (items, total);
    }

    public async Task<Report?> GetByIdAsync(Guid id)
    {
        return await _context.Reports.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task UpdateAsync(Report report)
    {
        await _context.SaveChangesAsync();
    }

    public async Task<int> CountOpenAsync()
    {
        return await _context.Reports.CountAsync(r => r.Status == ReportStatus.Open);
    }
}
