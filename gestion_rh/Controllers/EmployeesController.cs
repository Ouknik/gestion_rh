using gestion_rh.Data;
using gestion_rh.Models;
using gestion_rh.Services;
using gestion_rh.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace gestion_rh.Controllers;

[Authorize(Roles = "Admin")]
public class EmployeesController(
    ApplicationDbContext context,
    IHistoryService historyService) : Controller
{
    private const int PageSize = 10;

    public async Task<IActionResult> Index(string? search, int? roleId, int page = 1)
    {
        var query = context.Employees
            .Include(e => e.Role)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(e => e.FullName.Contains(search) || e.Email.Contains(search));
        }

        if (roleId.HasValue)
        {
            query = query.Where(e => e.RoleId == roleId.Value);
        }

        var totalItems = await query.CountAsync();
        var items = await query
            .OrderBy(e => e.FullName)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var vm = new EmployeeIndexViewModel
        {
            Search = search,
            RoleId = roleId,
            Roles = await context.Roles.OrderBy(r => r.Name).ToListAsync(),
            PagedEmployees = PagedResult<Employee>.Create(items, totalItems, page, PageSize)
        };

        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var employee = await context.Employees.Include(e => e.Role).FirstOrDefaultAsync(e => e.Id == id);
        if (employee is null)
        {
            return NotFound();
        }

        return View(employee);
    }

    public async Task<IActionResult> Create()
    {
        return View(await BuildFormViewModelAsync(new EmployeeFormViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmployeeFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Password is required.");
        }

        if (await context.Employees.AnyAsync(e => e.Email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "Email already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildFormViewModelAsync(model));
        }

        var employee = new Employee
        {
            FullName = model.FullName,
            Email = model.Email,
            Department = model.Department,
            Position = model.Position,
            RoleId = model.RoleId,
            LeaveBalanceDays = model.LeaveBalanceDays
        };

        var hasher = new PasswordHasher<Employee>();
        employee.PasswordHash = hasher.HashPassword(employee, model.Password!);

        context.Employees.Add(employee);
        await context.SaveChangesAsync();

        await historyService.LogAsync(
            GetCurrentUserId(),
            GetCurrentRoleName(),
            "Create",
            "Employee",
            employee.Id,
            $"Created employee {employee.FullName} ({employee.Email}) with role id {employee.RoleId}.");

        TempData["SuccessMessage"] = "Employee created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var employee = await context.Employees.FindAsync(id);
        if (employee is null)
        {
            return NotFound();
        }

        var vm = new EmployeeFormViewModel
        {
            Id = employee.Id,
            FullName = employee.FullName,
            Email = employee.Email,
            Department = employee.Department,
            Position = employee.Position,
            RoleId = employee.RoleId,
            LeaveBalanceDays = employee.LeaveBalanceDays
        };

        return View(await BuildFormViewModelAsync(vm));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EmployeeFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var employee = await context.Employees.FindAsync(id);
        if (employee is null)
        {
            return NotFound();
        }

        if (await context.Employees.AnyAsync(e => e.Email == model.Email && e.Id != id))
        {
            ModelState.AddModelError(nameof(model.Email), "Email already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildFormViewModelAsync(model));
        }

        employee.FullName = model.FullName;
        employee.Email = model.Email;
        employee.Department = model.Department;
        employee.Position = model.Position;
        employee.RoleId = model.RoleId;
        employee.LeaveBalanceDays = model.LeaveBalanceDays;

        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            var hasher = new PasswordHasher<Employee>();
            employee.PasswordHash = hasher.HashPassword(employee, model.Password);
        }

        await context.SaveChangesAsync();

        await historyService.LogAsync(
            GetCurrentUserId(),
            GetCurrentRoleName(),
            "Update",
            "Employee",
            employee.Id,
            $"Updated employee {employee.FullName} ({employee.Email}), role id {employee.RoleId}.");

        TempData["SuccessMessage"] = "Employee updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var employee = await context.Employees.Include(e => e.Role).FirstOrDefaultAsync(e => e.Id == id);
        if (employee is null)
        {
            return NotFound();
        }

        return View(employee);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var employee = await context.Employees.FindAsync(id);
        if (employee is null)
        {
            return NotFound();
        }

        var deletedEmployeeInfo = $"{employee.FullName} ({employee.Email})";
        context.Employees.Remove(employee);
        await context.SaveChangesAsync();

        await historyService.LogAsync(
            GetCurrentUserId(),
            GetCurrentRoleName(),
            "Delete",
            "Employee",
            id,
            $"Deleted employee {deletedEmployeeInfo}.");

        TempData["SuccessMessage"] = "Employee deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<EmployeeFormViewModel> BuildFormViewModelAsync(EmployeeFormViewModel model)
    {
        model.Roles = await context.Roles
            .OrderBy(r => r.Name)
            .Select(r => new SelectListItem(r.Name, r.Id.ToString()))
            .ToListAsync();

        return model;
    }

    private int GetCurrentUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    private string GetCurrentRoleName()
    {
        return User.FindFirstValue(ClaimTypes.Role) ?? "Admin";
    }
}
