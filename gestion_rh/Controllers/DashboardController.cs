using gestion_rh.Data;
using gestion_rh.Models;
using gestion_rh.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gestion_rh.Controllers;

[Authorize]
public class DashboardController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

        var leaveQuery = context.LeaveRequests.AsQueryable();
        var overtimeQuery = context.OvertimeRequests.AsQueryable();

        if (role == "Employee")
        {
            leaveQuery = leaveQuery.Where(l => l.EmployeeId == userId);
            overtimeQuery = overtimeQuery.Where(o => o.EmployeeId == userId);
        }
        else if (role == "Manager")
        {
            var department = User.FindFirst("Department")?.Value;
            leaveQuery = leaveQuery.Where(l => l.Employee!.Department == department);
            overtimeQuery = overtimeQuery.Where(o => o.Employee!.Department == department);
        }

        var leaveRequests = await leaveQuery.ToListAsync();
        var overtimeRequests = await overtimeQuery.ToListAsync();

        var pendingCount = leaveRequests.Count(l => l.Status == RequestStatus.Pending) +
                           overtimeRequests.Count(o => o.Status == RequestStatus.Pending);

        var approvedCount = leaveRequests.Count(l => l.Status == RequestStatus.Approved) +
                            overtimeRequests.Count(o => o.Status == RequestStatus.Approved);

        var rejectedCount = leaveRequests.Count(l => l.Status == RequestStatus.Rejected) +
                            overtimeRequests.Count(o => o.Status == RequestStatus.Rejected);

        var vm = new DashboardViewModel
        {
            TotalLeaveRequests = leaveRequests.Count,
            TotalOvertimeRequests = overtimeRequests.Count,
            TotalRequests = leaveRequests.Count + overtimeRequests.Count,
            PendingRequests = pendingCount,
            ApprovedRequests = approvedCount,
            RejectedRequests = rejectedCount
        };

        return View(vm);
    }
}
