using System.Security.Claims;
using Footynet.DTOs;
using Footynet.Security;
using Footynet.Service.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Footynet.Controllers;

// Players and clubs report inappropriate behaviour; administrators review it in AdminController
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Player,Club")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpPost]
    // Each report emails the administrators; the same user can't be reported twice in 24 hours anyway
    [EnableRateLimiting(RateLimits.Auth)]
    public async Task<IActionResult> Create(CreateReportDto dto)
    {
        await _reportService.CreateAsync(Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value), dto);
        return NoContent();
    }
}
