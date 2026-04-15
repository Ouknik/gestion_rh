namespace gestion_rh.Configuration;

public class WorkflowOptions
{
    public const string SectionName = "Workflow";
    public decimal OvertimeHoursPerLeaveDay { get; set; } = 8m;
}
