using System.ComponentModel.DataAnnotations;

namespace gestion_rh.Models;

public class LeaveRequest
{
    public int Id { get; set; }

    [Display(Name = "Employee")]
    public int EmployeeId { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "End Date")]
    public DateTime EndDate { get; set; }

    [Required]
    [StringLength(300)]
    public string Reason { get; set; } = string.Empty;

    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    [Display(Name = "Approved By Manager")]
    public int? ApprovedByManagerId { get; set; }

    [Display(Name = "Approved By RH")]
    public int? ApprovedByRHId { get; set; }

    [Display(Name = "Created At")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Employee? Employee { get; set; }
    public Employee? ApprovedByManager { get; set; }
    public Employee? ApprovedByRH { get; set; }
}
