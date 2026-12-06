using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using QLessProject.Data;
using QLessProject.Hubs;
using QLessProject.ViewModels;

namespace QLessProject.Controllers
{
    [Authorize(Roles = "Staff")]
    public class StaffController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<QueueHub> _hubContext;

        public StaffController(
            ApplicationDbContext context,
            IHubContext<QueueHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Forbid();

            var assignment = await _context.StaffAssignments
                .FirstOrDefaultAsync(a => a.UserId == userId);

            if (assignment == null)
                return View("NotAssigned");

            var department = await _context.Departments
                .FirstOrDefaultAsync(d =>
                    d.Id == assignment.DepartmentId);

            var counter = await _context.Counters
                .FirstOrDefaultAsync(c =>
                    c.Id == assignment.CounterId);

            var waitingTickets = await _context.QueueTickets
                .Include(t => t.Department)
                .Include(t => t.Counter)
                .Where(t =>
                    t.CounterId == assignment.CounterId &&
                    t.Status == "Waiting")
                .OrderBy(t => t.CreatedAt)
                .ToListAsync();

            var servingTicket = await _context.QueueTickets
                .Include(t => t.Department)
                .Include(t => t.Counter)
                .Where(t =>
                    t.CounterId == assignment.CounterId &&
                    t.Status == "Serving")
                .OrderBy(t => t.CreatedAt)
                .FirstOrDefaultAsync();

            var completedCount = await _context.QueueTickets
                .CountAsync(t =>
                    t.CounterId == assignment.CounterId &&
                    t.Status == "Completed");

            var viewModel = new StaffDashboardViewModel
            {
                FullName = User.FindFirst("FullName")?.Value
                           ?? User.Identity?.Name
                           ?? "Staff",

                Department = department,
                Counter = counter,
                WaitingTickets = waitingTickets,
                ServingTicket = servingTicket,
                WaitingCount = waitingTickets.Count,
                CompletedCount = completedCount
            };

            return View(viewModel);
        }

        public async Task<IActionResult> QueueManagement()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Forbid();

            var assignment = await _context.StaffAssignments
                .FirstOrDefaultAsync(a => a.UserId == userId);

            if (assignment == null)
                return View("NotAssigned");

            var department = await _context.Departments
                .FirstOrDefaultAsync(d =>
                    d.Id == assignment.DepartmentId);

            var counter = await _context.Counters
                .FirstOrDefaultAsync(c =>
                    c.Id == assignment.CounterId);

            var waitingTickets = await _context.QueueTickets
                .Include(t => t.Department)
                .Include(t => t.Counter)
                .Where(t =>
                    t.CounterId == assignment.CounterId &&
                    t.Status == "Waiting")
                .OrderBy(t => t.CreatedAt)
                .ToListAsync();

            var servingTicket = await _context.QueueTickets
                .Include(t => t.Department)
                .Include(t => t.Counter)
                .FirstOrDefaultAsync(t =>
                    t.CounterId == assignment.CounterId &&
                    t.Status == "Serving");

            var completedCount = await _context.QueueTickets
                .CountAsync(t =>
                    t.CounterId == assignment.CounterId &&
                    t.Status == "Completed");

            var viewModel = new StaffDashboardViewModel
            {
                FullName = User.FindFirst("FullName")?.Value
                           ?? User.Identity?.Name
                           ?? "Staff",

                Department = department,
                Counter = counter,
                WaitingTickets = waitingTickets,
                ServingTicket = servingTicket,
                WaitingCount = waitingTickets.Count,
                CompletedCount = completedCount
            };

            return View(viewModel);
        }
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> CallNext()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Forbid();

            var assignment = await _context.StaffAssignments
                .FirstOrDefaultAsync(a => a.UserId == userId);

            if (assignment == null)
            {
                return Json(new
                {
                    success = false,
                    message = "You are not assigned to any counter."
                });
            }

            var currentlyServing = await _context.QueueTickets
                .AnyAsync(t =>
                    t.CounterId == assignment.CounterId &&
                    t.Status == "Serving");

            if (currentlyServing)
            {
                return Json(new
                {
                    success = false,
                    message = "Complete the current ticket before calling the next customer."
                });
            }

            var nextTicket = await _context.QueueTickets
                .Where(t =>
                    t.CounterId == assignment.CounterId &&
                    t.Status == "Waiting")
                .OrderBy(t => t.CreatedAt)
                .FirstOrDefaultAsync();

            if (nextTicket == null)
            {
                return Json(new
                {
                    success = false,
                    message = "There are no customers waiting."
                });
            }

            nextTicket.Status = "Serving";

            await _context.SaveChangesAsync();

            await _hubContext.Clients
                .Group($"Counter_{assignment.CounterId}")
                .SendAsync("QueueUpdated", new
                {
                    CounterId = assignment.CounterId,
                    TicketNumber = nextTicket.TicketNumber,
                    Status = "Serving",
                    Message = "A ticket has been called."
                });

            return Json(new
            {
                success = true,
                message = $"Ticket {nextTicket.TicketNumber} is now being served.",
                ticketNumber = nextTicket.TicketNumber
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteTicket(int id)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Forbid();

            var assignment = await _context.StaffAssignments
                .FirstOrDefaultAsync(a => a.UserId == userId);

            if (assignment == null)
            {
                TempData["Error"] =
                    "You are not assigned to any counter.";

                return RedirectToAction("QueueManagement");
            }

            var ticket = await _context.QueueTickets
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.CounterId == assignment.CounterId &&
                    t.Status == "Serving");

            if (ticket == null)
            {
                TempData["Error"] =
                    "The ticket could not be found or is no longer being served.";

                return RedirectToAction("QueueManagement");
            }

            ticket.Status = "Completed";

            await _context.SaveChangesAsync();

            // Notify connected clients of this counter
            await _hubContext.Clients
                .Group($"Counter_{assignment.CounterId}")
                .SendAsync("QueueUpdated", new
                {
                    CounterId = assignment.CounterId,
                    TicketNumber = ticket.TicketNumber,
                    Status = "Completed",
                    Message = "A ticket has been completed."
                });

            TempData["Success"] =
                $"Ticket {ticket.TicketNumber} has been completed successfully.";

            return RedirectToAction("QueueManagement");
        }

        public async Task<IActionResult> ServiceHistory()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Forbid();

            var assignment = await _context.StaffAssignments
                .FirstOrDefaultAsync(a => a.UserId == userId);

            if (assignment == null)
                return View("NotAssigned");

            var department = await _context.Departments
                .FirstOrDefaultAsync(d =>
                    d.Id == assignment.DepartmentId);

            var counter = await _context.Counters
                .FirstOrDefaultAsync(c =>
                    c.Id == assignment.CounterId);

            var completedTickets = await _context.QueueTickets
                .Include(t => t.Department)
                .Include(t => t.Counter)
                .Where(t =>
                    t.CounterId == assignment.CounterId &&
                    t.Status == "Completed")
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            var viewModel = new StaffServiceHistoryViewModel
            {
                FullName = User.FindFirst("FullName")?.Value
                           ?? User.Identity?.Name
                           ?? "Staff",

                Department = department,
                Counter = counter,
                CompletedTickets = completedTickets,
                TotalCompleted = completedTickets.Count
            };

            return View(viewModel);
        }
    }
}