using System.ComponentModel.DataAnnotations;

namespace gestion_rh.Models;

public class Employee
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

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

    public Role? Role { get; set; }

    public ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
    public ICollection<OvertimeRequest> OvertimeRequests { get; set; } = new List<OvertimeRequest>();
}
