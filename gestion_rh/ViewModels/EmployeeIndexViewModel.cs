using gestion_rh.Models;

namespace gestion_rh.ViewModels;

public class EmployeeIndexViewModel
{
    public string? Search { get; set; }
    public int? RoleId { get; set; }
    public IReadOnlyList<Role> Roles { get; set; } = [];
    public PagedResult<Employee> PagedEmployees { get; set; } = new();
}
