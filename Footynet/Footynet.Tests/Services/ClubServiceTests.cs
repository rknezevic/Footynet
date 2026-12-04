using Footynet.Models;
using Footynet.Repository.Interfaces;
using Footynet.Service;
using Moq;

namespace Footynet.Tests.Services;

public class ClubServiceTests
{
    private readonly Mock<IJobApplicationRepository> _applications = new();
    private readonly ClubService _service;
    private readonly Guid _clubId = Guid.NewGuid();
    private readonly Guid _jobAdId = Guid.NewGuid();

    public ClubServiceTests()
    {
        _service = new ClubService(_applications.Object, new Mock<IMessageRepository>().Object, new Mock<IClubRepository>().Object);
    }

    private JobApplication Application(StatusType status, DateTime? withdrawalSeenAt = null) => new()
    {
        Id = Guid.NewGuid(),
        JobAdId = _jobAdId,
        Status = status,
        WithdrawalSeenAt = withdrawalSeenAt,
        Player = new Player { Id = Guid.NewGuid(), FirstName = "Ana", LastName = "Test" }
    };

    [Fact]
    public async Task ListingApplications_MarksOnlyNewlySeenWithdrawals()
    {
        var pending = Application(StatusType.Pending);
        var withdrawnNew = Application(StatusType.Cancelled);
        var withdrawnSeen = Application(StatusType.Cancelled, DateTime.UtcNow.AddMinutes(-5));
        _applications.Setup(r => r.GetApplicationsByJobAdAsync(_jobAdId, null, true, 1, 10, _clubId))
            .ReturnsAsync(new[] { pending, withdrawnNew, withdrawnSeen });
        IEnumerable<Guid>? marked = null;
        _applications.Setup(r => r.MarkWithdrawalsSeenAsync(It.IsAny<IEnumerable<Guid>>()))
            .Callback<IEnumerable<Guid>>(ids => marked = ids.ToList())
            .Returns(Task.CompletedTask);

        var result = await _service.GetJobApplicationsAsync(_clubId, _jobAdId);

        // Still shown this time, with its status, so the club learns the player withdrew
        Assert.Equal(3, result.Items.Count());
        Assert.Contains(result.Items, a => a.Id == withdrawnNew.Id && a.Status == StatusType.Cancelled);
        Assert.Equal(new[] { withdrawnNew.Id }, marked);
        // Paging counts the withdrawn applications the list still shows
        _applications.Verify(r => r.GetApplicationsCountAsync(_jobAdId, null, _clubId, true), Times.Once);
    }
}
