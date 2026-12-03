using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Footynet.DTOs;
using Footynet.Models;
using Footynet.Service.Interfaces;

namespace Footynet.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IReportService _reportService;

    public AdminController(IAdminService adminService, IReportService reportService)
    {
        _adminService = adminService;
        _reportService = reportService;
    }

    private Guid GetUserId() => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    [HttpGet("dashboard")]
    public async Task<ActionResult<AdminDashboardDto>> GetDashboard()
    {
        var dashboard = await _adminService.GetDashboardAsync();
        return Ok(dashboard);
    }

    [HttpGet("clubs/pending")]
    public async Task<ActionResult<PaginatedResult<PendingClubDto>>> GetPendingClubs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _adminService.GetPendingClubsAsync(page, pageSize);
        return Ok(result);
    }

    // A file the club attached at registration. Always sent as a download, never shown as a page of
    // this site; the type comes from the file's own bytes (PDF or image), checked at upload
    [HttpGet("clubs/{clubId:guid}/documents/{documentId:guid}")]
    public async Task<IActionResult> GetClubDocument(Guid clubId, Guid documentId)
    {
        var document = await _adminService.GetClubDocumentAsync(clubId, documentId);
        Response.Headers.CacheControl = "private, no-store";
        return File(document.Data, document.ContentType, document.FileName);
    }

    [HttpPut("clubs/{id}/approve")]
    public async Task<IActionResult> ApproveClub(Guid id)
    {
        await _adminService.ApproveClubAsync(id);
        return Ok();
    }

    [HttpPut("clubs/{id}/reject")]
    public async Task<IActionResult> RejectClub(Guid id)
    {
        await _adminService.RejectClubAsync(id);
        return Ok();
    }

    [HttpGet("users")]
    public async Task<ActionResult<PaginatedResult<AdminUserDto>>> GetUsers(
        [FromQuery] string? search = null,
        [FromQuery] RoleType? role = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _adminService.GetUsersAsync(search, role, page, pageSize);
        return Ok(result);
    }

    [HttpPut("users/{id}/deactivate")]
    public async Task<IActionResult> DeactivateUser(Guid id)
    {
        await _adminService.DeactivateUserAsync(id, GetUserId());
        return Ok();
    }

    [HttpPut("users/{id}/reactivate")]
    public async Task<IActionResult> ReactivateUser(Guid id)
    {
        await _adminService.ReactivateUserAsync(id);
        return Ok();
    }

    [HttpGet("job-ads")]
    public async Task<ActionResult<PaginatedResult<AdminJobAdDto>>> GetJobAds(
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _adminService.GetJobAdsAsync(search, page, pageSize);
        return Ok(result);
    }

    [HttpGet("reports")]
    public async Task<ActionResult<PaginatedResult<AdminReportDto>>> GetReports(
        [FromQuery] ReportStatus? status = ReportStatus.Open,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        return Ok(await _reportService.GetReportsAsync(status, page, pageSize));
    }

    [HttpPut("reports/{id}/resolve")]
    public async Task<IActionResult> ResolveReport(Guid id)
    {
        await _reportService.ResolveAsync(id, GetUserId());
        return NoContent();
    }

    [HttpDelete("job-ads/{id}")]
    public async Task<IActionResult> DeleteJobAd(Guid id)
    {
        await _adminService.DeleteJobAdAsync(id);
        return Ok();
    }
}
