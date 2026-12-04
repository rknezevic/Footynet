using System.Data;
using Footynet.Data;
using Footynet.Models;
using Footynet.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;
using Dapper;
using Footynet.Localization;

namespace Footynet.Repository;

public class JobApplicationRepository : IJobApplicationRepository
{
    private readonly FootynetDbContext _context;
    private readonly IDbConnection _connection;

    // A withdrawn application stays in the club's list for this long after the club first saw it, so that
    // reloading or switching the ad filter during the same visit doesn't make it vanish mid-read
    public static readonly TimeSpan WithdrawnVisibleFor = TimeSpan.FromMinutes(30);

    public JobApplicationRepository(FootynetDbContext context, IDbConnection connection)
    {
        _context = context;
        _connection = connection;
    }

    private static DateTime WithdrawnCutoff() => DateTime.UtcNow - WithdrawnVisibleFor;

    public async Task<IEnumerable<JobApplication>> GetApplicationsByJobAdAsync(Guid jobAdId, StatusType? status = null, bool orderByDateDesc = true, int page = 1, int pageSize = 10, Guid? clubId = null)
    {
        var orderBy = orderByDateDesc ? "DESC" : "ASC";
        var offset = (page - 1) * pageSize;
        
        var sql = $@"
            SELECT ja.*, 
                   p.""Id"", p.""FirstName"", p.""LastName"", p.""Age"", p.""DateOfBirth"", p.""City"", p.""County"" AS CountyName, p.""Description"", p.""PrefeeredFootType"",
                   p.""Availability"", p.""PhotoUpdatedAt""
            FROM ""JobApplications"" ja
            JOIN ""Users"" p ON ja.""PlayerId"" = p.""Id""
            JOIN ""JobAds"" ad ON ja.""JobAdId"" = ad.""Id""
            WHERE ja.""JobAdId"" = @jobAdId
            AND (@clubId IS NULL OR ad.""ClubId"" = @clubId)
            AND p.""IsActive"" = true
            AND (@status IS NULL OR ja.""Status"" = @status)
            AND (ja.""Status"" <> @cancelled OR ja.""WithdrawalSeenAt"" IS NULL OR ja.""WithdrawalSeenAt"" > @withdrawnCutoff)
            ORDER BY ja.""AppliedAt"" {orderBy}
            LIMIT @pageSize OFFSET @offset";

        var applications = await _connection.QueryAsync<JobApplication, Player, JobApplication>(
            sql,
            (application, player) =>
            {
                application.Player = player;
                return application;
            },
            new { jobAdId, status, pageSize, offset, clubId, cancelled = StatusType.Cancelled, withdrawnCutoff = WithdrawnCutoff() },
            splitOn: "Id"
        );

        // Load the career history and positions of all listed players, one query each
        var list = applications.ToList();
        var playerIds = list.Select(a => a.PlayerId).Distinct().ToList();
        if (playerIds.Count > 0)
        {
            var career = await _context.PlayerCareerEntries
                .Where(c => playerIds.Contains(c.PlayerId))
                .ToListAsync();
            var positions = await _context.PlayerPositions
                .Where(p => playerIds.Contains(p.PlayerId))
                .ToListAsync();
            foreach (var application in list)
            {
                application.Player.CareerEntries = career.Where(c => c.PlayerId == application.PlayerId).ToList();
                application.Player.Positions = positions.Where(p => p.PlayerId == application.PlayerId).ToList();
            }
        }

        return list;
    }

    public async Task<int> GetApplicationsCountAsync(Guid jobAdId, StatusType? status = null, Guid? clubId = null, bool includeUnseenWithdrawn = false)
    {
        var sql = @"
            SELECT COUNT(*)
            FROM ""JobApplications"" ja
            JOIN ""Users"" p ON ja.""PlayerId"" = p.""Id""
            JOIN ""JobAds"" ad ON ja.""JobAdId"" = ad.""Id""
            WHERE ja.""JobAdId"" = @jobAdId
            AND (@clubId IS NULL OR ad.""ClubId"" = @clubId)
            AND p.""IsActive"" = true
            AND (@status IS NULL OR ja.""Status"" = @status)
            AND (ja.""Status"" <> @cancelled
                 OR (@includeUnseenWithdrawn AND (ja.""WithdrawalSeenAt"" IS NULL OR ja.""WithdrawalSeenAt"" > @withdrawnCutoff)))";

        return await _connection.ExecuteScalarAsync<int>(sql, new
        {
            jobAdId, status, clubId, includeUnseenWithdrawn,
            cancelled = StatusType.Cancelled,
            withdrawnCutoff = WithdrawnCutoff()
        });
    }

    public async Task MarkWithdrawalsSeenAsync(IEnumerable<Guid> applicationIds)
    {
        var ids = applicationIds.Distinct().ToArray();
        if (ids.Length == 0) return;

        await _connection.ExecuteAsync(@"
            UPDATE ""JobApplications"" SET ""WithdrawalSeenAt"" = @now
            WHERE ""Id"" = ANY(@ids) AND ""Status"" = @cancelled AND ""WithdrawalSeenAt"" IS NULL",
            new { ids, now = DateTime.UtcNow, cancelled = StatusType.Cancelled });
    }

    public async Task<JobApplication?> GetByIdAsync(Guid id)
    {
        return await _context.JobApplications
            .Include(a => a.Player)
            .Include(a => a.JobAd)
            .ThenInclude(ja => ja.Club)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<JobApplication> UpdateStatusAsync(Guid applicationId, StatusType status)
    {
        var application = await _context.JobApplications.FindAsync(applicationId);
        if (application == null)
            throw new InvalidOperationException(AppMessages.Application.NotFound);

        application.Status = status;
        await _context.SaveChangesAsync();
        return application;
    }
}
