namespace gestion_rh.ViewModels;

public class DashboardViewModel
{
    public int TotalRequests { get; set; }
    public int PendingRequests { get; set; }
    public int ApprovedRequests { get; set; }
    public int RejectedRequests { get; set; }

    public int TotalLeaveRequests { get; set; }
    public int TotalOvertimeRequests { get; set; }
}
