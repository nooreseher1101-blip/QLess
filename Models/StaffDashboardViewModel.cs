using QLessProject.Models;

namespace QLessProject.ViewModels
{
    public class StaffDashboardViewModel
    {
        public string FullName { get; set; } = "Staff";

        public Department? Department { get; set; }

        public Counter? Counter { get; set; }

        public List<QueueTicket> WaitingTickets { get; set; } = new();

        public QueueTicket? ServingTicket { get; set; }

        public int WaitingCount { get; set; }

        public int CompletedCount { get; set; }
    }
}