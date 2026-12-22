using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLessProject.Data;
using QLessProject.Models;
using QLessProject.ViewModels;

namespace QLessProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public AdminController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            // Dashboard statistics
            var totalDepartments = await _context.Departments
                .CountAsync();

            var totalCounters = await _context.Counters
                .CountAsync();

            var staffUsers = await _userManager
                .GetUsersInRoleAsync("Staff");

            var totalStaff = staffUsers.Count;

            // Active departments and counters
            var counters = await _context.Counters
                .Include(c => c.Department)
                .Where(c => c.IsActive &&
                            c.Department != null &&
                            c.Department.IsActive)
                .OrderBy(c => c.Department!.Name)
                .ThenBy(c => c.Name)
                .ToListAsync();

            var assignments = await _context.StaffAssignments
                .ToListAsync();

            var queueOverview = new List<QueueOverviewItemViewModel>();

            foreach (var counter in counters)
            {
                var tickets = await _context.QueueTickets
                    .Where(t => t.CounterId == counter.Id)
                    .ToListAsync();

                var waitingCount = tickets.Count(t =>
                    t.Status == "Waiting");

                var servingCount = tickets.Count(t =>
                    t.Status == "Serving");

                var assignment = assignments.FirstOrDefault(a =>
                    a.CounterId == counter.Id);

                string assignedStaff = "Not Assigned";

                if (assignment != null)
                {
                    var staffUser = await _userManager
                        .FindByIdAsync(assignment.UserId);

                    if (staffUser != null)
                    {
                        assignedStaff =
                            staffUser.UserName ?? "Not Assigned";
                    }
                }

                string status = servingCount > 0
                    ? "Serving"
                    : waitingCount > 0
                        ? "Waiting"
                        : "Idle";

                queueOverview.Add(new QueueOverviewItemViewModel
                {
                    DepartmentName = counter.Department!.Name,
                    CounterName = counter.Name,
                    AssignedStaff = assignedStaff,
                    WaitingCount = waitingCount,
                    ServingCount = servingCount,
                    Status = status
                });
            }

            var activeQueues = queueOverview.Count(q =>
                q.WaitingCount > 0 || q.ServingCount > 0);

            var viewModel = new AdminDashboardViewModel
            {
                TotalDepartments = totalDepartments,
                TotalCounters = totalCounters,
                TotalStaff = totalStaff,
                ActiveQueues = activeQueues,
                QueueOverview = queueOverview
            };

            return View(viewModel);
        }
    }
}