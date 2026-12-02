using System.Security.Cryptography;
using System.Text;
using Footynet.DTOs;
using Footynet.Localization;
using Footynet.Models;
using Footynet.Repository.Interfaces;
using Footynet.Service;
using Footynet.Service.Email;
using Footynet.Service.Interfaces;
using Microsoft.Extensions.Options;
using Moq;

namespace Footynet.Tests.Services;

public class RefreshTokenTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
    private readonly List<RefreshToken> _stored = [];
    private readonly UserService _service;

    public RefreshTokenTests()
    {
        var jwt = new Mock<IJwtService>();
        jwt.Setup(j => j.GenerateToken(It.IsAny<User>())).Returns("access");
        _refreshTokens.Setup(r => r.AddAsync(It.IsAny<RefreshToken>())).Callback<RefreshToken>(_stored.Add).Returns(Task.CompletedTask);
        _refreshTokens.Setup(r => r.GetByHashAsync(It.IsAny<string>()))
            .ReturnsAsync((string hash) => _stored.FirstOrDefault(t => t.TokenHash == hash));
        _service = new UserService(_users.Object, jwt.Object, new Mock<IEmailQueue>().Object, _refreshTokens.Object,
            Options.Create(new AppOptions()));
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    private async Task<(Player Player, AuthResponseDto Login)> SignIn()
    {
        var player = new Player { Id = Guid.NewGuid(), Email = "igrac@example.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Lozinka123"), EmailConfirmed = true };
        _users.Setup(u => u.GetByEmailAsync(player.Email)).ReturnsAsync(player);
        var login = await _service.LoginAsync(new LoginDto { Email = player.Email, Password = "Lozinka123" });
        foreach (var t in _stored) t.User = player;
        return (player, login);
    }

    [Fact]
    public async Task Login_ReturnsRefreshToken_StoredOnlyAsHash()
    {
        var (_, login) = await SignIn();

        Assert.False(string.IsNullOrEmpty(login.RefreshToken));
        var stored = Assert.Single(_stored);
        Assert.Equal(Hash(login.RefreshToken), stored.TokenHash);
        Assert.True(stored.ExpiresAt > DateTime.UtcNow.AddDays(29));
    }

    [Fact]
    public async Task Refresh_RotatesTheToken()
    {
        var (player, login) = await SignIn();

        var refreshed = await _service.RefreshAsync(login.RefreshToken);
        foreach (var t in _stored) t.User = player;

        Assert.Equal("access", refreshed.Token);
        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);
        var old = _stored.Single(t => t.TokenHash == Hash(login.RefreshToken));
        Assert.NotNull(old.RevokedAt);
        Assert.Equal(Hash(refreshed.RefreshToken), old.ReplacedByHash);
    }

    [Fact]
    public async Task Refresh_WithAnAlreadyUsedToken_SignsOutEverywhere()
    {
        var (player, login) = await SignIn();
        await _service.RefreshAsync(login.RefreshToken);

        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.RefreshAsync(login.RefreshToken));

        Assert.Equal(AppMessages.Auth.SessionExpired, ex.Message);
        _refreshTokens.Verify(r => r.RevokeAllForUserAsync(player.Id), Times.Once);
    }

    [Fact]
    public async Task Refresh_ForDeactivatedUser_Fails()
    {
        var (player, login) = await SignIn();
        player.IsActive = false;

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.RefreshAsync(login.RefreshToken));
    }

    [Fact]
    public async Task Refresh_UnknownToken_Fails()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.RefreshAsync("nepostojeci"));
    }

    [Fact]
    public async Task Logout_RevokesTheToken()
    {
        var (_, login) = await SignIn();

        await _service.LogoutAsync(login.RefreshToken);

        Assert.NotNull(_stored.Single().RevokedAt);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.RefreshAsync(login.RefreshToken));
    }

    [Fact]
    public async Task ResetPassword_SignsOutAllDevices()
    {
        var player = new Player { Id = Guid.NewGuid(), Email = "igrac@example.com", EmailConfirmed = true, PasswordResetTokenHash = Hash("link"), PasswordResetExpiresAt = DateTime.UtcNow.AddMinutes(30) };
        _users.Setup(u => u.GetByPasswordResetTokenHashAsync(Hash("link"))).ReturnsAsync(player);

        await _service.ResetPasswordAsync(new ResetPasswordDto { Token = "link", Password = "NovaLozinka1", ConfirmPassword = "NovaLozinka1" });

        _refreshTokens.Verify(r => r.RevokeAllForUserAsync(player.Id), Times.Once);
    }
}
