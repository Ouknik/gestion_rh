using gestion_rh.Data;
using gestion_rh.Models;
using gestion_rh.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gestion_rh.Controllers;

[Authorize(Roles = "RH")]
public class RhEmployeesController(ApplicationDbContext context) : Controller
{
    private const int PageSize = 10;

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var query = context.Employees
            .Include(e => e.Role)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(e =>
                e.FullName.Contains(search) ||
                e.Email.Contains(search) ||
                e.Department.Contains(search));
        }

        var totalItems = await query.CountAsync();
        var pageEmployees = await query
            .OrderBy(e => e.FullName)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(e => new RhEmployeeStatusItemViewModel
            {
                EmployeeId = e.Id,
                FullName = e.FullName,
                Email = e.Email,
                Department = e.Department,
                Position = e.Position,
                RoleName = e.Role != null ? e.Role.Name : string.Empty,
                LeaveBalanceDays = e.LeaveBalanceDays
            })
            .ToListAsync();

        var employeeIds = pageEmployees.Select(e => e.EmployeeId).ToList();

        var leaveStats = await context.LeaveRequests
            .Where(r => employeeIds.Contains(r.EmployeeId))
            .GroupBy(r => r.EmployeeId)
            .Select(g => new
            {
                EmployeeId = g.Key,
                Pending = g.Count(x => x.Status == RequestStatus.Pending),
                Approved = g.Count(x => x.Status == RequestStatus.Approved),
                Rejected = g.Count(x => x.Status == RequestStatus.Rejected)
            })
            .ToDictionaryAsync(x => x.EmployeeId);

        var overtimeStats = await context.OvertimeRequests
            .Where(r => employeeIds.Contains(r.EmployeeId))
            .GroupBy(r => r.EmployeeId)
            .Select(g => new
            {
                EmployeeId = g.Key,
                Pending = g.Count(x => x.Status == RequestStatus.Pending),
                Approved = g.Count(x => x.Status == RequestStatus.Approved),
                Rejected = g.Count(x => x.Status == RequestStatus.Rejected)
            })
            .ToDictionaryAsync(x => x.EmployeeId);

        foreach (var employee in pageEmployees)
        {
            if (leaveStats.TryGetValue(employee.EmployeeId, out var leave))
            {
                employee.LeavePending = leave.Pending;
                employee.LeaveApproved = leave.Approved;
                employee.LeaveRejected = leave.Rejected;
            }

            if (overtimeStats.TryGetValue(employee.EmployeeId, out var overtime))
            {
                employee.OvertimePending = overtime.Pending;
                employee.OvertimeApproved = overtime.Approved;
                employee.OvertimeRejected = overtime.Rejected;
            }
        }

        var vm = new RhEmployeesIndexViewModel
        {
            Search = search,
            PagedEmployees = PagedResult<RhEmployeeStatusItemViewModel>.Create(pageEmployees, totalItems, page, PageSize)
        };

        return View(vm);
    }
}
