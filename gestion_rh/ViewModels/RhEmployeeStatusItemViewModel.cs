using gestion_rh.Models;

namespace gestion_rh.ViewModels;

public class RhEmployeeStatusItemViewModel
{
    public int EmployeeId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public decimal LeaveBalanceDays { get; set; }

    public int LeavePending { get; set; }
    public int LeaveApproved { get; set; }
    public int LeaveRejected { get; set; }

    public int OvertimePending { get; set; }
    public int OvertimeApproved { get; set; }
    public int OvertimeRejected { get; set; }

    public int TotalPending => LeavePending + OvertimePending;
    public int TotalApproved => LeaveApproved + OvertimeApproved;
    public int TotalRejected => LeaveRejected + OvertimeRejected;
}
