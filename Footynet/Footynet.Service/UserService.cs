using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Footynet.DTOs;
using Footynet.Exceptions;
using Footynet.Models;
using BCrypt.Net;
using Footynet.Repository.Interfaces;
using Footynet.Service.Email;
using Footynet.Service.Interfaces;
using Microsoft.Extensions.Options;
using Footynet.Localization;

namespace Footynet.Service;

public class UserService : IUserService
{
    private static readonly TimeSpan ConfirmationLifetime = TimeSpan.FromHours(24);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan ResetLifetime = TimeSpan.FromHours(1);
    // How long a signed-in device stays signed in without being used
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(30);

    private readonly IUserRepository _userRepository;
    private readonly IJwtService _jwtService;
    private readonly IEmailQueue _emailQueue;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly AppOptions _appOptions;

    public UserService(IUserRepository userRepository, IJwtService jwtService, IEmailQueue emailQueue,
        IRefreshTokenRepository refreshTokens, IOptions<AppOptions> appOptions)
    {
        _refreshTokens = refreshTokens;
        _userRepository = userRepository;
        _jwtService = jwtService;
        _emailQueue = emailQueue;
        _appOptions = appOptions.Value;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        var existingUser = await _userRepository.GetByEmailAsync(dto.Email);
        if (existingUser != null)
            throw new InvalidOperationException(AppMessages.Auth.EmailTaken);

        User user = dto.Role switch
        {
            RoleType.Player => new Player
            {
                Id = Guid.NewGuid(),
                Email = User.NormalizeEmail(dto.Email),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                FirstName = dto.FirstName ?? string.Empty,
                LastName = dto.LastName ?? string.Empty,
                DateOfBirth = dto.DateOfBirth,
                Age = dto.DateOfBirth is { } born ? Player.YearsBetween(born, DateOnly.FromDateTime(DateTime.UtcNow)) : 0,
                Description = dto.Description ?? string.Empty,
                City = dto.City ?? string.Empty,
                CountyName = dto.County ?? string.Empty,
                PrefeeredFootType = dto.PrefeeredFootType ?? PrefeeredFootType.Right,
                Nationality = Countries.Normalize(dto.Nationality),
                HnsProfileUrl = string.IsNullOrWhiteSpace(dto.HnsProfileUrl) ? null : dto.HnsProfileUrl.Trim()
            },
            RoleType.Club => new Club
            {
                Id = Guid.NewGuid(),
                Email = User.NormalizeEmail(dto.Email),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Name = dto.Name ?? string.Empty,
                Description = dto.Description ?? string.Empty,
                City = dto.City ?? string.Empty,
                CountyName = dto.County ?? string.Empty,
                LeagueId = dto.LeagueId ?? Guid.Empty,
                IsApproved = false,
                Documents = (dto.Documents ?? []).Select(ToClubDocument).ToList()
            },
            RoleType.Admin => throw new InvalidOperationException(AppMessages.Auth.AdminRegistrationNotAllowed),
            _ => throw new ArgumentException(AppMessages.Auth.InvalidRole)
        };

        user.EmailConfirmed = false;
        user.PreferredLanguage = CurrentLanguage();
        user.TermsAcceptedAt = DateTime.UtcNow;
        var token = IssueConfirmationToken(user);

        await _userRepository.CreateAsync(user);
        SendConfirmationEmail(user, token);

        // No JWT yet: the account can only be used after the email address is confirmed
        return new AuthResponseDto
        {
            Role = user.Role,
            UserId = user.Id,
            RequiresEmailConfirmation = true
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _userRepository.GetByEmailAsync(dto.Email);
        if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedAccessException(AppMessages.Auth.InvalidCredentials);

        if (!user.IsActive)
            throw new UnauthorizedAccessException(AppMessages.Auth.AccountDeactivated);

        if (!user.EmailConfirmed)
            throw new ForbiddenException(AppMessages.Auth.EmailNotConfirmed);

        // Remember the language the user is using, for emails sent to them later
        var language = CurrentLanguage();
        if (user.PreferredLanguage != language)
        {
            user.PreferredLanguage = language;
            await _userRepository.UpdateAsync(user);
        }

        return await CreateAuthResponseAsync(user);
    }

    public async Task<AuthResponseDto> RefreshAsync(string refreshToken)
    {
        var stored = string.IsNullOrWhiteSpace(refreshToken) ? null : await _refreshTokens.GetByHashAsync(HashToken(refreshToken));
        if (stored == null)
            throw new UnauthorizedAccessException(AppMessages.Auth.SessionExpired);

        if (stored.RevokedAt != null)
        {
            // A token that was already exchanged for a new one is being used again: someone else has a copy.
            // Sign that user out everywhere.
            if (stored.ReplacedByHash != null)
                await _refreshTokens.RevokeAllForUserAsync(stored.UserId);
            throw new UnauthorizedAccessException(AppMessages.Auth.SessionExpired);
        }
        if (stored.ExpiresAt < DateTime.UtcNow || !stored.User.IsActive || !stored.User.EmailConfirmed)
            throw new UnauthorizedAccessException(AppMessages.Auth.SessionExpired);

        // Rotation: this token is used up and replaced by the one in the response
        var response = await CreateAuthResponseAsync(stored.User);
        stored.RevokedAt = DateTime.UtcNow;
        stored.ReplacedByHash = HashToken(response.RefreshToken);
        await _refreshTokens.SaveChangesAsync();
        return response;
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var stored = string.IsNullOrWhiteSpace(refreshToken) ? null : await _refreshTokens.GetByHashAsync(HashToken(refreshToken));
        if (stored == null || stored.RevokedAt != null)
            return;
        stored.RevokedAt = DateTime.UtcNow;
        await _refreshTokens.SaveChangesAsync();
    }

    public async Task<AuthResponseDto> VerifyEmailAsync(string token)
    {
        var user = string.IsNullOrWhiteSpace(token)
            ? null
            : await _userRepository.GetByEmailConfirmationTokenHashAsync(HashToken(token));

        if (user == null || user.EmailConfirmationExpiresAt < DateTime.UtcNow)
            throw new InvalidOperationException(AppMessages.Auth.InvalidConfirmationLink);

        var firstConfirmation = !user.EmailConfirmed;
        user.EmailConfirmed = true;
        user.EmailConfirmationTokenHash = null;
        user.EmailConfirmationExpiresAt = null;
        await _userRepository.UpdateAsync(user);

        // A club is a real registration only once its email is confirmed: that is when admins hear about it
        if (firstConfirmation && user is Club { IsApproved: false } club)
            await NotifyAdminsAboutClubAsync(club);

        // Confirming the email also signs the user in
        return await CreateAuthResponseAsync(user);
    }

    public async Task ResendConfirmationAsync(string email)
    {
        // Always "succeeds" so the endpoint can't be used to find out which emails are registered
        var user = await _userRepository.GetByEmailAsync(email);
        if (user == null || user.EmailConfirmed)
            return;
        if (user.EmailConfirmationSentAt > DateTime.UtcNow - ResendCooldown)
            return;

        var token = IssueConfirmationToken(user);
        await _userRepository.UpdateAsync(user);
        SendConfirmationEmail(user, token);
    }

    public async Task ForgotPasswordAsync(string email)
    {
        // Like resend: always "succeeds", so it doesn't reveal which emails have an account
        var user = await _userRepository.GetByEmailAsync(email);
        if (user == null || !user.IsActive)
            return;
        if (user.PasswordResetSentAt > DateTime.UtcNow - ResendCooldown)
            return;

        var token = NewToken();
        user.PasswordResetTokenHash = HashToken(token);
        user.PasswordResetExpiresAt = DateTime.UtcNow.Add(ResetLifetime);
        user.PasswordResetSentAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user);

        var link = $"{_appOptions.FrontendUrl.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(token)}";
        _emailQueue.Enqueue(EmailTemplates.PasswordReset(user.Email, user.PreferredLanguage ?? CurrentLanguage(), DisplayName(user), link));
    }

    public async Task ResetPasswordAsync(ResetPasswordDto dto)
    {
        var user = string.IsNullOrWhiteSpace(dto.Token)
            ? null
            : await _userRepository.GetByPasswordResetTokenHashAsync(HashToken(dto.Token));

        if (user == null || user.PasswordResetExpiresAt < DateTime.UtcNow)
            throw new InvalidOperationException(AppMessages.Auth.InvalidResetLink);

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
        // The link is single-use
        user.PasswordResetTokenHash = null;
        user.PasswordResetExpiresAt = null;
        // Opening the link proves the user owns the address
        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            user.EmailConfirmationTokenHash = null;
            user.EmailConfirmationExpiresAt = null;
        }
        await _userRepository.UpdateAsync(user);
        // A new password signs out every device that was signed in with the old one
        await _refreshTokens.RevokeAllForUserAsync(user.Id);
    }

    public async Task<NotificationSettingsDto> GetNotificationSettingsAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException(AppMessages.User.NotFound);
        return new NotificationSettingsDto { MessageEmails = user.MessageEmailsEnabled };
    }

    public async Task UpdateNotificationSettingsAsync(Guid userId, NotificationSettingsDto dto)
    {
        var user = await _userRepository.GetByIdAsync(userId)
            ?? throw new KeyNotFoundException(AppMessages.User.NotFound);
        user.MessageEmailsEnabled = dto.MessageEmails;
        await _userRepository.UpdateAsync(user);
    }

    public async Task<User?> GetUserByIdAsync(Guid id)
    {
        return await _userRepository.GetByIdAsync(id);
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        return await _userRepository.GetByEmailAsync(email);
    }

    private async Task NotifyAdminsAboutClubAsync(Club club)
    {
        var link = $"{_appOptions.FrontendUrl.TrimEnd('/')}/admin/clubs";
        foreach (var (email, language) in await AdminRecipients.GetAsync(_appOptions, _userRepository))
            _emailQueue.Enqueue(EmailTemplates.AdminNewClub(email, language, club.Name, club.Email, link));
    }

    private async Task<AuthResponseDto> CreateAuthResponseAsync(User user)
    {
        var refreshToken = NewToken();
        await _refreshTokens.AddAsync(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = HashToken(refreshToken),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.Add(RefreshTokenLifetime)
        });

        var response = new AuthResponseDto
        {
            Token = _jwtService.GenerateToken(user),
            RefreshToken = refreshToken,
            Role = user.Role,
            UserId = user.Id
        };
        if (user is Club club)
            response.IsApproved = club.IsApproved;
        return response;
    }

    // Generates a new random token, stores only its hash on the user and returns the raw token for the link
    // The validator has already checked count, size and type
    private static ClubDocument ToClubDocument(RegisterDocumentDto file)
    {
        var contentType = ClubDocumentRules.DetectType(file.Data) ?? throw new ArgumentException(AppMessages.ClubDocument.InvalidType);
        return new ClubDocument
        {
            Id = Guid.NewGuid(),
            FileName = ClubDocumentRules.CleanFileName(file.FileName, contentType),
            ContentType = contentType,
            SizeBytes = file.Data.Length,
            Data = file.Data,
            UploadedAt = DateTime.UtcNow
        };
    }

    private static string IssueConfirmationToken(User user)
    {
        var token = NewToken();
        user.EmailConfirmationTokenHash = HashToken(token);
        user.EmailConfirmationExpiresAt = DateTime.UtcNow.Add(ConfirmationLifetime);
        user.EmailConfirmationSentAt = DateTime.UtcNow;
        return token;
    }

    // 256 random bits, URL-safe
    private static string NewToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    private void SendConfirmationEmail(User user, string token)
    {
        var link = $"{_appOptions.FrontendUrl.TrimEnd('/')}/verify-email?token={Uri.EscapeDataString(token)}";
        _emailQueue.Enqueue(EmailTemplates.Verification(user.Email, user.PreferredLanguage, DisplayName(user), link));
    }

    // Set by the request localization middleware from the Accept-Language header the frontend sends
    private static string CurrentLanguage() =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? "en" : "hr";

    public static string DisplayName(User user) => user switch
    {
        Player p => p.FirstName,
        Club c => c.Name,
        _ => user.Email
    };
}
