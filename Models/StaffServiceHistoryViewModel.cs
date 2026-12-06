
using QLessProject.Models;

namespace QLessProject.ViewModels
{
    public class StaffServiceHistoryViewModel
    {
        public string FullName { get; set; } = "Staff";

        public Department? Department { get; set; }

        public Counter? Counter { get; set; }

        public List<QueueTicket> CompletedTickets { get; set; } = new();

        public int TotalCompleted { get; set; }
    }
}
