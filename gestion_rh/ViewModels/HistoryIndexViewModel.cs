using gestion_rh.Models;

namespace gestion_rh.ViewModels;

public class HistoryIndexViewModel
{
    public string? Search { get; set; }
    public string? RoleFilter { get; set; }
    public PagedResult<ActionHistory> PagedHistories { get; set; } = new();
}
