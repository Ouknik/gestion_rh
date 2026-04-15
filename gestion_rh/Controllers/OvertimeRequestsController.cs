using System.Security.Claims;
using gestion_rh.Configuration;
using gestion_rh.Data;
using gestion_rh.Models;
using gestion_rh.Services;
using gestion_rh.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace gestion_rh.Controllers;

[Authorize]
public class OvertimeRequestsController(
    ApplicationDbContext context,
    IOptions<WorkflowOptions> workflowOptions,
    ILogger<OvertimeRequestsController> logger,
    IHistoryService historyService) : Controller
{
    private const int PageSize = 10;
    private readonly decimal hoursForOneLeaveDay = workflowOptions.Value.OvertimeHoursPerLeaveDay > 0
        ? workflowOptions.Value.OvertimeHoursPerLeaveDay
        : 8m;

    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> MyRequests(string? status, int page = 1)
    {
        var userId = GetCurrentUserId();
        var currentEmployee = await context.Employees
            .AsNoTracking()
            .FirstAsync(e => e.Id == userId);

        var query = context.OvertimeRequests
            .Include(o => o.Employee)
            .Include(o => o.ApprovedByManager)
            .ThenInclude(m => m!.Role)
            .Include(o => o.ApprovedByRH)
            .ThenInclude(r => r!.Role)
            .Where(o => o.EmployeeId == userId)
            .AsQueryable();

        if (Enum.TryParse<RequestStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(o => o.Status == parsedStatus);
        }

        var totalItems = await query.CountAsync();
        var items = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        ViewBag.Status = status;
        ViewBag.LeaveBalance = currentEmployee.LeaveBalanceDays;
        ViewBag.HoursForOneLeaveDay = hoursForOneLeaveDay;
        return View(PagedResult<OvertimeRequest>.Create(items, totalItems, page, PageSize));
    }

    [Authorize(Roles = "Employee")]
    public IActionResult Create()
    {
        return View(new OvertimeRequest { Date = DateTime.Today, Hours = 1 });
    }

    [HttpPost]
    [Authorize(Roles = "Employee")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OvertimeRequest model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.EmployeeId = GetCurrentUserId();
        model.CreatedAt = DateTime.UtcNow;
        model.Status = RequestStatus.Pending;

        context.OvertimeRequests.Add(model);
        await context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Overtime request submitted successfully.";
        return RedirectToAction(nameof(MyRequests));
    }

    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> TeamRequests(string? search, int page = 1)
    {
        var managerId = GetCurrentUserId();
        var manager = await context.Employees.FindAsync(managerId);
        if (manager is null)
        {
            return Unauthorized();
        }

        var query = context.OvertimeRequests
            .Include(o => o.Employee)
            .Where(o => o.Employee!.Department == manager.Department &&
                        o.EmployeeId != managerId &&
                        o.Status == RequestStatus.Pending &&
                        o.ApprovedByManagerId == null)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(o => o.Employee!.FullName.Contains(search) || o.Reason.Contains(search));
        }

        var totalItems = await query.CountAsync();
        var items = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        ViewBag.Search = search;
        return View(PagedResult<OvertimeRequest>.Create(items, totalItems, page, PageSize));
    }

    [HttpPost]
    [Authorize(Roles = "Manager")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveByManager(int id)
    {
        var request = await context.OvertimeRequests.FirstOrDefaultAsync(o => o.Id == id);
        if (request is null || request.Status != RequestStatus.Pending || request.ApprovedByManagerId != null)
        {
            return NotFound();
        }

        request.ApprovedByManagerId = GetCurrentUserId();
        await context.SaveChangesAsync();

        await historyService.LogAsync(
            request.ApprovedByManagerId.Value,
            GetCurrentRoleName(),
            "Approve",
            "OvertimeRequest",
            request.Id,
            $"Manager approved overtime request #{request.Id} for employee id {request.EmployeeId}.");

        TempData["SuccessMessage"] = "Overtime request approved at manager level.";
        return RedirectToAction(nameof(TeamRequests));
    }

    [HttpPost]
    [Authorize(Roles = "Manager")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectByManager(int id)
    {
        var request = await context.OvertimeRequests.FirstOrDefaultAsync(o => o.Id == id);
        if (request is null || request.Status != RequestStatus.Pending)
        {
            return NotFound();
        }

        request.ApprovedByManagerId = GetCurrentUserId();
        request.Status = RequestStatus.Rejected;
        await context.SaveChangesAsync();

        await historyService.LogAsync(
            request.ApprovedByManagerId.Value,
            GetCurrentRoleName(),
            "Reject",
            "OvertimeRequest",
            request.Id,
            $"Manager rejected overtime request #{request.Id} for employee id {request.EmployeeId}.");

        TempData["ErrorMessage"] = "Overtime request rejected by manager.";
        return RedirectToAction(nameof(TeamRequests));
    }

    [Authorize(Roles = "RH")]
    public async Task<IActionResult> RhValidation(string? search, int page = 1)
    {
        var query = context.OvertimeRequests
            .Include(o => o.Employee)
            .Include(o => o.ApprovedByManager)
            .ThenInclude(m => m!.Role)
            .Where(o => o.Status == RequestStatus.Pending && o.ApprovedByManagerId != null)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(o => o.Employee!.FullName.Contains(search) || o.Reason.Contains(search));
        }

        var totalItems = await query.CountAsync();
        var items = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        ViewBag.Search = search;
        return View(PagedResult<OvertimeRequest>.Create(items, totalItems, page, PageSize));
    }

    [HttpPost]
    [Authorize(Roles = "RH")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveByRh(int id)
    {
        var request = await context.OvertimeRequests
            .Include(o => o.Employee)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (request is null || request.Status != RequestStatus.Pending || request.ApprovedByManagerId == null)
        {
            return NotFound();
        }

        if (request.Employee is null)
        {
            return NotFound();
        }

        var earnedLeaveDays = Math.Round(request.Hours / hoursForOneLeaveDay, 2, MidpointRounding.AwayFromZero);

        request.ApprovedByRHId = GetCurrentUserId();
        request.Status = RequestStatus.Approved;
        request.Employee.LeaveBalanceDays += earnedLeaveDays;
        await context.SaveChangesAsync();

        await historyService.LogAsync(
            request.ApprovedByRHId.Value,
            GetCurrentRoleName(),
            "Approve",
            "OvertimeRequest",
            request.Id,
            $"RH approved overtime request #{request.Id} and credited {earnedLeaveDays:0.##} day(s) to employee id {request.EmployeeId}.");

        logger.LogInformation("Overtime request {RequestId} approved by RH {RhId}. Employee {EmployeeId} credited by {EarnedDays} day(s).", request.Id, request.ApprovedByRHId, request.EmployeeId, earnedLeaveDays);
        TempData["SuccessMessage"] = $"Overtime request fully approved. +{earnedLeaveDays:0.##} leave day(s) added to employee balance.";
        return RedirectToAction(nameof(RhValidation));
    }

    [HttpPost]
    [Authorize(Roles = "RH")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectByRh(int id)
    {
        var request = await context.OvertimeRequests.FirstOrDefaultAsync(o => o.Id == id);
        if (request is null || request.Status != RequestStatus.Pending)
        {
            return NotFound();
        }

        request.ApprovedByRHId = GetCurrentUserId();
        request.Status = RequestStatus.Rejected;
        await context.SaveChangesAsync();

        await historyService.LogAsync(
            request.ApprovedByRHId.Value,
            GetCurrentRoleName(),
            "Reject",
            "OvertimeRequest",
            request.Id,
            $"RH rejected overtime request #{request.Id} for employee id {request.EmployeeId}.");

        TempData["ErrorMessage"] = "Overtime request rejected by RH.";
        return RedirectToAction(nameof(RhValidation));
    }

    private int GetCurrentUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    private string GetCurrentRoleName()
    {
        return User.FindFirstValue(ClaimTypes.Role) ?? "Employee";
    }
}
