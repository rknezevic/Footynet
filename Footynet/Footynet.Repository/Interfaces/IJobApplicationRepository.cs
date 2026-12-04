using Footynet.Models;

namespace Footynet.Repository.Interfaces;

public interface IJobApplicationRepository
{
    // clubId, when given, restricts results to job ads owned by that club. Withdrawn applications are listed
    // only until the club has seen them (see WithdrawnVisibleFor)
    Task<IEnumerable<JobApplication>> GetApplicationsByJobAdAsync(Guid jobAdId, StatusType? status = null, bool orderByDateDesc = true, int page = 1, int pageSize = 10, Guid? clubId = null);
    // includeUnseenWithdrawn: count the withdrawn applications the list still shows (for paging); otherwise
    // only real applications are counted
    Task<int> GetApplicationsCountAsync(Guid jobAdId, StatusType? status = null, Guid? clubId = null, bool includeUnseenWithdrawn = false);
    // Records that the club has now seen these withdrawn applications
    Task MarkWithdrawalsSeenAsync(IEnumerable<Guid> applicationIds);
    Task<JobApplication?> GetByIdAsync(Guid id);
    Task<JobApplication> UpdateStatusAsync(Guid applicationId, StatusType status);
}
