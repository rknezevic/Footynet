namespace Footynet.Models;

// Long-lived token the frontend trades for a new short-lived access token (JWT). Only its SHA-256 hash is
// stored. Each use replaces it with a new one (rotation); a replaced token used again means it was stolen.
public class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    // Set on logout, password reset, or when the token is replaced by a newer one
    public DateTime? RevokedAt { get; set; }
    // Set only when the token was replaced (rotated), not when it was revoked for another reason
    public string? ReplacedByHash { get; set; }

    public User User { get; set; } = null!;
}
