namespace gestion_rh.ViewModels;

public class RhEmployeesIndexViewModel
{
    public string? Search { get; set; }
    public PagedResult<RhEmployeeStatusItemViewModel> PagedEmployees { get; set; } = new();
}
