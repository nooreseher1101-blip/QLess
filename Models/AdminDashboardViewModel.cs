namespace QLessProject.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalDepartments { get; set; }

        public int TotalCounters { get; set; }

        public int TotalStaff { get; set; }

        public int ActiveQueues { get; set; }

        public List<QueueOverviewItemViewModel> QueueOverview
        { get; set; } = new();
    }

    public class QueueOverviewItemViewModel
    {
        public string DepartmentName { get; set; } = string.Empty;

        public string CounterName { get; set; } = string.Empty;

        public string AssignedStaff { get; set; } = string.Empty;

        public int WaitingCount { get; set; }

        public int ServingCount { get; set; }

        public string Status { get; set; } = string.Empty;
    }
}