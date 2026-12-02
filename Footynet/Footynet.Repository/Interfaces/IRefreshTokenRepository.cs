using Footynet.Models;

namespace Footynet.Repository.Interfaces;

public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken token);
    // Includes the user even if deactivated, so the caller can refuse with the right reason
    Task<RefreshToken?> GetByHashAsync(string tokenHash);
    Task RevokeAllForUserAsync(Guid userId);
    Task SaveChangesAsync();
}
