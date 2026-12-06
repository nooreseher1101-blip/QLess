using QLessProject.Models;

namespace QLessProject.ViewModels
{
    public class UserDashboardViewModel
    {
        public string FullName { get; set; } = "User";

        public List<Department> Departments { get; set; } = new();

        public QueueTicket? ActiveTicket { get; set; }

        public List<QueueTicket> RecentTickets { get; set; } = new();

        public int QueuePosition { get; set; }

        public int WaitingCount { get; set; }
    }
}