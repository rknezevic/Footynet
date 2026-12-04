using Footynet.Models;

namespace Footynet.DTOs;

public class LoginDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class RegisterDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
    public RoleType Role { get; set; }
    // Must be true: the user accepts the Terms of Use and Privacy Policy
    public bool AcceptTerms { get; set; }

    // Player fields
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Description { get; set; }
    public string? City { get; set; }
    public string? County { get; set; }
    public PrefeeredFootType? PrefeeredFootType { get; set; }
    public string? HnsProfileUrl { get; set; }
    // ISO 3166-1 alpha-2 code; Croatia ("HR") when not sent
    public string? Nationality { get; set; }

    // Club fields
    public string? Name { get; set; }
    public Guid? LeagueId { get; set; }
    // Proof that the person may register the club (1 to ClubDocumentRules.MaxFiles files)
    public List<RegisterDocumentDto>? Documents { get; set; }
}

public class RegisterDocumentDto
{
    public string FileName { get; set; } = string.Empty;
    // The file's bytes, sent as a base64 string in the JSON
    public byte[] Data { get; set; } = [];
}

public class AuthResponseDto
{
    // Short-lived access token (JWT) sent with every request
    public string Token { get; set; } = string.Empty;
    // Long-lived token for POST /api/Auth/refresh, which returns a new pair
    public string RefreshToken { get; set; } = string.Empty;
    public RoleType Role { get; set; }
    public Guid UserId { get; set; }
    public bool? IsApproved { get; set; }
    // True after registration: no token is issued until the email address is confirmed
    public bool RequiresEmailConfirmation { get; set; }
}

public class VerifyEmailDto
{
    public string Token { get; set; } = string.Empty;
}

public class ResendVerificationDto
{
    public string Email { get; set; } = string.Empty;
}

public class RefreshTokenDto
{
    public string RefreshToken { get; set; } = string.Empty;
}

public class ForgotPasswordDto
{
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordDto
{
    // Raw token from the link in the email
    public string Token { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}
