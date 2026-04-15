using System.Security.Claims;
using gestion_rh.Data;
using gestion_rh.Models;
using gestion_rh.Services;
using gestion_rh.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gestion_rh.Controllers;

[Authorize]
public class LeaveRequestsController(
    ApplicationDbContext context,
    ILogger<LeaveRequestsController> logger,
    IHistoryService historyService) : Controller
{
    private const int PageSize = 10;

    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> MyRequests(string? status, int page = 1)
    {
        var userId = GetCurrentUserId();
        var currentEmployee = await context.Employees
            .AsNoTracking()
            .FirstAsync(e => e.Id == userId);

        var query = context.LeaveRequests
            .Include(l => l.Employee)
            .Include(l => l.ApprovedByManager)
            .ThenInclude(m => m!.Role)
            .Include(l => l.ApprovedByRH)
            .ThenInclude(r => r!.Role)
            .Where(l => l.EmployeeId == userId)
            .AsQueryable();

        if (Enum.TryParse<RequestStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(l => l.Status == parsedStatus);
        }

        var totalItems = await query.CountAsync();
        var items = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        ViewBag.Status = status;
        ViewBag.LeaveBalance = currentEmployee.LeaveBalanceDays;
        return View(PagedResult<LeaveRequest>.Create(items, totalItems, page, PageSize));
    }

    [Authorize(Roles = "Employee")]
    public IActionResult Create()
    {
        var userId = GetCurrentUserId();
        var leaveBalance = context.Employees
            .AsNoTracking()
            .Where(e => e.Id == userId)
            .Select(e => e.LeaveBalanceDays)
            .FirstOrDefault();

        ViewBag.LeaveBalance = leaveBalance;
        return View(new LeaveRequest
        {
            StartDate = DateTime.Today,
            EndDate = DateTime.Today
        });
    }

    [HttpPost]
    [Authorize(Roles = "Employee")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LeaveRequest model)
    {
        var userId = GetCurrentUserId();
        var employee = await context.Employees.FirstOrDefaultAsync(e => e.Id == userId);
        if (employee is null)
        {
            return Unauthorized();
        }

        var requestedDays = CalculateLeaveDays(model.StartDate, model.EndDate);

        if (requestedDays <= 0)
        {
            ModelState.AddModelError(nameof(model.EndDate), "Leave duration is not valid.");
        }

        if (model.EndDate < model.StartDate)
        {
            ModelState.AddModelError(nameof(model.EndDate), "End date must be greater than or equal to start date.");
        }

        if (employee.LeaveBalanceDays < requestedDays)
        {
            ModelState.AddModelError(string.Empty, $"Insufficient leave balance. Requested {requestedDays:0.##} day(s), available {employee.LeaveBalanceDays:0.##} day(s).");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.LeaveBalance = employee.LeaveBalanceDays;
            return View(model);
        }

        model.EmployeeId = userId;
        model.CreatedAt = DateTime.UtcNow;
        model.Status = RequestStatus.Pending;

        context.LeaveRequests.Add(model);
        await context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Leave request submitted successfully.";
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

        var query = context.LeaveRequests
            .Include(l => l.Employee)
            .Where(l => l.Employee!.Department == manager.Department &&
                        l.EmployeeId != managerId &&
                        l.Status == RequestStatus.Pending &&
                        l.ApprovedByManagerId == null)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(l => l.Employee!.FullName.Contains(search) || l.Reason.Contains(search));
        }

        var totalItems = await query.CountAsync();
        var items = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        ViewBag.Search = search;
        return View(PagedResult<LeaveRequest>.Create(items, totalItems, page, PageSize));
    }

    [HttpPost]
    [Authorize(Roles = "Manager")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveByManager(int id)
    {
        var request = await context.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id);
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
            "LeaveRequest",
            request.Id,
            $"Manager approved leave request #{request.Id} for employee id {request.EmployeeId}.");

        TempData["SuccessMessage"] = "Leave request approved at manager level.";
        return RedirectToAction(nameof(TeamRequests));
    }

    [HttpPost]
    [Authorize(Roles = "Manager")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectByManager(int id)
    {
        var request = await context.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id);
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
            "LeaveRequest",
            request.Id,
            $"Manager rejected leave request #{request.Id} for employee id {request.EmployeeId}.");

        TempData["ErrorMessage"] = "Leave request rejected by manager.";
        return RedirectToAction(nameof(TeamRequests));
    }

    [Authorize(Roles = "RH")]
    public async Task<IActionResult> RhValidation(string? search, int page = 1)
    {
        var query = context.LeaveRequests
            .Include(l => l.Employee)
            .Include(l => l.ApprovedByManager)
            .ThenInclude(m => m!.Role)
            .Where(l => l.Status == RequestStatus.Pending && l.ApprovedByManagerId != null)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(l => l.Employee!.FullName.Contains(search) || l.Reason.Contains(search));
        }

        var totalItems = await query.CountAsync();
        var items = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        ViewBag.Search = search;
        return View(PagedResult<LeaveRequest>.Create(items, totalItems, page, PageSize));
    }

    [HttpPost]
    [Authorize(Roles = "RH")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveByRh(int id)
    {
        var request = await context.LeaveRequests
            .Include(l => l.Employee)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (request is null || request.Status != RequestStatus.Pending || request.ApprovedByManagerId == null)
        {
            return NotFound();
        }

        var requestedDays = CalculateLeaveDays(request.StartDate, request.EndDate);
        if (request.Employee is null || request.Employee.LeaveBalanceDays < requestedDays)
        {
            TempData["ErrorMessage"] = "Employee leave balance is not enough to finalize this request.";
            return RedirectToAction(nameof(RhValidation));
        }

        request.ApprovedByRHId = GetCurrentUserId();
        request.Status = RequestStatus.Approved;
        request.Employee.LeaveBalanceDays -= requestedDays;
        await context.SaveChangesAsync();

        await historyService.LogAsync(
            request.ApprovedByRHId.Value,
            GetCurrentRoleName(),
            "Approve",
            "LeaveRequest",
            request.Id,
            $"RH approved leave request #{request.Id} and deducted {requestedDays:0.##} day(s) from employee id {request.EmployeeId}.");

        logger.LogInformation("Leave request {RequestId} approved by RH {RhId}. Employee {EmployeeId} debited by {RequestedDays} day(s).", request.Id, request.ApprovedByRHId, request.EmployeeId, requestedDays);
        TempData["SuccessMessage"] = $"Leave request fully approved. {requestedDays:0.##} day(s) deducted from employee balance.";
        return RedirectToAction(nameof(RhValidation));
    }

    [HttpPost]
    [Authorize(Roles = "RH")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectByRh(int id)
    {
        var request = await context.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id);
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
            "LeaveRequest",
            request.Id,
            $"RH rejected leave request #{request.Id} for employee id {request.EmployeeId}.");

        TempData["ErrorMessage"] = "Leave request rejected by RH.";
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

    private static decimal CalculateLeaveDays(DateTime startDate, DateTime endDate)
    {
        return (decimal)(endDate.Date - startDate.Date).TotalDays + 1;
    }
}
