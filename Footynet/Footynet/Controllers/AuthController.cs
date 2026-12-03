using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Footynet.DTOs;
using Footynet.Security;
using Footynet.Service.Interfaces;

namespace Footynet.Controllers;

// Every endpoint here is limited per IP address (see RateLimits); the ones that send an email more strictly
[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting(RateLimits.Auth)]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;

    public AuthController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpPost("register")]
    [EnableRateLimiting(RateLimits.SendsEmail)]
    // Clubs attach up to 3 documents of 4 MB each, sent as base64 (a third larger)
    [RequestSizeLimit(17 * 1024 * 1024)]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
    {
        var response = await _userService.RegisterAsync(dto);
        return Ok(response);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
    {
        var response = await _userService.LoginAsync(dto);
        return Ok(response);
    }

    // New access + refresh token in exchange for a valid refresh token (no access token needed)
    [HttpPost("refresh")]
    // Not limited per IP: many users can share one address (mobile networks), a refresh token can't be
    // guessed, and a refused refresh would sign people out
    [DisableRateLimiting]
    public async Task<ActionResult<AuthResponseDto>> Refresh(RefreshTokenDto dto)
    {
        return Ok(await _userService.RefreshAsync(dto.RefreshToken));
    }

    [HttpPost("logout")]
    [DisableRateLimiting]
    public async Task<IActionResult> Logout(RefreshTokenDto dto)
    {
        await _userService.LogoutAsync(dto.RefreshToken);
        return NoContent();
    }

    [HttpPost("verify-email")]
    public async Task<ActionResult<AuthResponseDto>> VerifyEmail(VerifyEmailDto dto)
    {
        return Ok(await _userService.VerifyEmailAsync(dto.Token));
    }

    [HttpPost("resend-verification")]
    [EnableRateLimiting(RateLimits.SendsEmail)]
    public async Task<IActionResult> ResendVerification(ResendVerificationDto dto)
    {
        await _userService.ResendConfirmationAsync(dto.Email);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimits.SendsEmail)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
    {
        await _userService.ForgotPasswordAsync(dto.Email);
        return NoContent();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
    {
        await _userService.ResetPasswordAsync(dto);
        return NoContent();
    }

    [HttpGet("check-email")]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public async Task<IActionResult> CheckEmail([FromQuery] string email)
    {
        var user = await _userService.GetUserByEmailAsync(email);
        return Ok(new { exists = user != null });
    }
}
