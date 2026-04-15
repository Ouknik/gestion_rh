using System.Security.Claims;
using gestion_rh.Data;
using gestion_rh.Models;
using gestion_rh.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gestion_rh.Controllers;

[Authorize(Roles = "Admin,Manager,RH")]
public class HistoriesController(ApplicationDbContext context) : Controller
{
    private const int PageSize = 12;

    public async Task<IActionResult> Index(string? search, string? roleFilter, int page = 1)
    {
        var currentUserId = GetCurrentUserId();
        var currentRole = GetCurrentRoleName();

        var query = context.ActionHistories
            .Include(h => h.Actor)
            .AsQueryable();

        if (currentRole == "Admin")
        {
            query = query.Where(h => h.RoleName == "Admin" || h.RoleName == "Manager" || h.RoleName == "RH");

            if (!string.IsNullOrWhiteSpace(roleFilter))
            {
                query = query.Where(h => h.RoleName == roleFilter);
            }
        }
        else
        {
            query = query.Where(h => h.ActorId == currentUserId && h.RoleName == currentRole);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(h => h.Description.Contains(search) || h.ActionType.Contains(search) || h.EntityType.Contains(search));
        }

        var totalItems = await query.CountAsync();
        var items = await query
            .OrderByDescending(h => h.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var vm = new HistoryIndexViewModel
        {
            Search = search,
            RoleFilter = roleFilter,
            PagedHistories = PagedResult<ActionHistory>.Create(items, totalItems, page, PageSize)
        };

        ViewBag.CurrentRole = currentRole;
        return View(vm);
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
