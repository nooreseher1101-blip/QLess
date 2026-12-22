using QLessProject.Models;

namespace QLessProject.ViewModels
{
    public class AdminQueueSummary
    {
        public int DepartmentId { get; set; }
        public int CounterId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public string CounterName { get; set; } = string.Empty;
        public string AssignedStaff { get; set; } = "No staff assigned";
    }

    public class AdminQueueFilter
    {
        public string? Search { get; set; }
        public int? DepartmentId { get; set; }
        public int? CounterId { get; set; }
        public string? Status { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string Sort { get; set; } = "newest";
        public int Page { get; set; } = 1;
    }

    public class AdminQueueTicketRow
    {
        public int Id { get; set; }
        public string TicketNumber { get; set; } = string.Empty;
        public string CustomerInformation { get; set; } = "Unknown customer";
        public string DepartmentName { get; set; } = "Unknown department";
        public string CounterName { get; set; } = "Unknown counter";
        public string AssignedStaff { get; set; } = "No staff assigned";
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class AdminQueuePageViewModel
    {
        public IReadOnlyList<AdminQueueSummary> AvailableQueues { get; set; } =
            Array.Empty<AdminQueueSummary>();

        public IReadOnlyList<AdminQueueTicketRow> Tickets { get; set; } =
            Array.Empty<AdminQueueTicketRow>();

        public IReadOnlyList<Department> Departments { get; set; } =
            Array.Empty<Department>();

        public IReadOnlyList<Counter> Counters { get; set; } =
            Array.Empty<Counter>();

        public AdminQueueFilter Filter { get; set; } = new();
        public bool IsHistory { get; set; }
        public int? SelectedQueueId { get; set; }
        public string? SelectedQueueName { get; set; }
        public string? SelectedQueueDepartment { get; set; }
        public string? SelectedQueueStaff { get; set; }
        public int TotalRecords { get; set; }
        public int PageSize { get; set; }

        public int TotalPages =>
            PageSize == 0
                ? 0
                : (int)Math.Ceiling((double)TotalRecords / PageSize);

        public bool HasPreviousPage => Filter.Page > 1;
        public bool HasNextPage => Filter.Page < TotalPages;
    }
}
