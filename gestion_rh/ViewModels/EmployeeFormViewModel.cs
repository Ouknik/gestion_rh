using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace gestion_rh.ViewModels;

public class EmployeeFormViewModel
{
    public int? Id { get; set; }

    [Required]
    [StringLength(120)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string? Password { get; set; }

    [Required]
    [Display(Name = "Role")]
    public int RoleId { get; set; }

    [Required]
    [StringLength(60)]
    public string Department { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string Position { get; set; } = string.Empty;

    [Range(0, 365)]
    [Display(Name = "Leave Balance (Days)")]
    public decimal LeaveBalanceDays { get; set; } = 30;

    public IEnumerable<SelectListItem> Roles { get; set; } = Enumerable.Empty<SelectListItem>();
}
