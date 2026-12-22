using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using QLessProject.Data;
using QLessProject.Hubs;
using QLessProject.Models;
using QLessProject.Repositories.Interfaces;
using QLessProject.ViewModels;

namespace QLessProject.Controllers
{
    [Authorize(Roles = "User")]
    public class UserController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IRepository<QueueTicket> _ticketRepository;
        private readonly IMemoryCache _cache;
        private readonly IHubContext<QueueHub> _hubContext;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public UserController(
            ApplicationDbContext context,
            IRepository<QueueTicket> ticketRepository,
            IMemoryCache cache,
            IHubContext<QueueHub> hubContext,
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager)
        {
            _context = context;
            _ticketRepository = ticketRepository;
            _cache = cache;
            _hubContext = hubContext;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // Get cached active departments
        private async Task<List<Department>> GetActiveDepartmentsAsync()
        {
            return await _cache.GetOrCreateAsync(
                "ActiveDepartments",
                async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow =
                        TimeSpan.FromMinutes(5);

                    return await _context.Departments
                        .AsNoTracking()
                        .Where(d => d.IsActive)
                        .ToListAsync();
                }) ?? new List<Department>();
        }

        // Get cached active counters
        private async Task<List<Counter>> GetActiveCountersAsync()
        {
            return await _cache.GetOrCreateAsync(
                "ActiveCounters",
                async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow =
                        TimeSpan.FromMinutes(5);

                    return await _context.Counters
                        .AsNoTracking()
                        .Where(c => c.IsActive)
                        .ToListAsync();
                }) ?? new List<Counter>();
        }

        // User Dashboard
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Forbid();

            var departments = await GetActiveDepartmentsAsync();

            var activeTicket = await _context.QueueTickets
                .Include(t => t.Department)
                .Include(t => t.Counter)
                .Where(t =>
                    t.UserId == userId &&
                    (t.Status == "Waiting" || t.Status == "Serving"))
                .OrderByDescending(t => t.CreatedAt)
                .FirstOrDefaultAsync();

            var recentTickets = await _context.QueueTickets
                .Include(t => t.Department)
                .Include(t => t.Counter)
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .Take(5)
                .ToListAsync();

            int queuePosition = 0;
            int waitingCount = 0;

            if (activeTicket != null &&
                activeTicket.Status == "Waiting")
            {
                waitingCount = await _context.QueueTickets
                    .CountAsync(t =>
                        t.CounterId == activeTicket.CounterId &&
                        t.Status == "Waiting" &&
                        (t.CreatedAt < activeTicket.CreatedAt ||
                         (t.CreatedAt == activeTicket.CreatedAt &&
                          t.Id < activeTicket.Id)));

                queuePosition = waitingCount + 1;
            }

            var model = new UserDashboardViewModel
            {
                FullName = User.FindFirst("FullName")?.Value
                           ?? User.Identity?.Name
                           ?? "User",

                Departments = departments,
                ActiveTicket = activeTicket,
                RecentTickets = recentTickets,
                QueuePosition = queuePosition,
                WaitingCount = waitingCount
            };

            return View(model);
        }

        // Available Departments
        public async Task<IActionResult> Departments()
        {
            var departments = await GetActiveDepartmentsAsync();

            var counters = await GetActiveCountersAsync();

            ViewBag.Counters = counters;

            ViewBag.SelectedDepartmentId =
                HttpContext.Session.GetInt32(
                    "SelectedDepartmentId");

            return View(departments);
        }

        // Join Queue
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> JoinQueue(
            int departmentId,
            int counterId)
        {
            var department = await _context.Departments
                .FirstOrDefaultAsync(d =>
                    d.Id == departmentId && d.IsActive);

            if (department == null)
            {
                TempData["Error"] =
                    "Selected department is unavailable.";

                return RedirectToAction("Departments");
            }

            var counter = await _context.Counters
                .FirstOrDefaultAsync(c =>
                    c.Id == counterId &&
                    c.DepartmentId == departmentId &&
                    c.IsActive);

            if (counter == null)
            {
                TempData["Error"] =
                    "Please select a valid counter.";

                return RedirectToAction("Departments");
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Forbid();

            // Check existing active ticket
            var existingTicket = await _context.QueueTickets
                .AnyAsync(t =>
                    t.UserId == userId &&
                    (t.Status == "Waiting" ||
                     t.Status == "Serving"));

            if (existingTicket)
            {
                TempData["Error"] =
                    "You already have an active queue ticket. Complete your current queue before joining another.";

                return RedirectToAction("ActiveToken");
            }

            // Remember selected department in Session
            HttpContext.Session.SetInt32(
                "SelectedDepartmentId",
                departmentId);

            // Create new ticket
            var ticket = new QueueTicket
            {
                TicketNumber = "PENDING",
                UserId = userId,
                DepartmentId = departmentId,
                CounterId = counterId,
                CreatedAt = DateTime.Now,
                Status = "Waiting"
            };

            await _ticketRepository.AddAsync(ticket);
            await _ticketRepository.SaveAsync();

            ticket.TicketNumber =
                "Q-" + ticket.Id.ToString("D5");

            _ticketRepository.Update(ticket);
            await _ticketRepository.SaveAsync();

            // Send SignalR notification
            await _hubContext.Clients
                .Group($"Counter_{counterId}")
                .SendAsync("QueueUpdated", new
                {
                    CounterId = counterId,
                    TicketNumber = ticket.TicketNumber,
                    Status = "Waiting",
                    Message = "A new customer has joined the queue."
                });

            TempData["Success"] =
                $"Your queue ticket {ticket.TicketNumber} has been generated successfully.";

            return RedirectToAction("Departments");
        }

        // My Active Token
        public async Task<IActionResult> ActiveToken()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Forbid();

            var activeTicket = await _context.QueueTickets
                .Include(t => t.Department)
                .Include(t => t.Counter)
                .Where(t =>
                    t.UserId == userId &&
                    (t.Status == "Waiting" ||
                     t.Status == "Serving"))
                .OrderByDescending(t => t.CreatedAt)
                .FirstOrDefaultAsync();

            int queuePosition = 0;
            int waitingCount = 0;

            if (activeTicket != null &&
                activeTicket.Status == "Waiting")
            {
                waitingCount = await _context.QueueTickets
                    .CountAsync(t =>
                        t.CounterId == activeTicket.CounterId &&
                        t.Status == "Waiting" &&
                        (t.CreatedAt < activeTicket.CreatedAt ||
                         (t.CreatedAt == activeTicket.CreatedAt &&
                          t.Id < activeTicket.Id)));

                queuePosition = waitingCount + 1;
            }

            var model = new UserDashboardViewModel
            {
                FullName = User.FindFirst("FullName")?.Value
                           ?? User.Identity?.Name
                           ?? "User",

                ActiveTicket = activeTicket,
                QueuePosition = queuePosition,
                WaitingCount = waitingCount
            };

            return View(model);
        }

        // Queue History
        public async Task<IActionResult> QueueHistory()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Forbid();

            var tickets = await _context.QueueTickets
                .Include(t => t.Department)
                .Include(t => t.Counter)
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return View(tickets);
        }

        // My Profile - Display Information
        [HttpGet]
        public async Task<IActionResult> MyProfile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var claims = await _userManager.GetClaimsAsync(user);

            var fullName = claims
                .FirstOrDefault(c => c.Type == "FullName")?.Value ?? "";

            var model = new UserProfileViewModel
            {
                FullName = fullName,
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber ?? "",
                Role = "User"
            };

            return View(model);
        }

        // Edit Profile - Save Changes
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(
            UserProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            // Email and Role cannot be changed here
            model.Email = user.Email ?? "";
            model.Role = "User";

            if (!ModelState.IsValid)
                return View("MyProfile", model);

            // Update Full Name Claim
            var claims = await _userManager.GetClaimsAsync(user);

            var existingClaim = claims
                .FirstOrDefault(c => c.Type == "FullName");

            IdentityResult claimResult;

            if (existingClaim != null)
            {
                claimResult = await _userManager.ReplaceClaimAsync(
                    user,
                    existingClaim,
                    new Claim("FullName", model.FullName.Trim()));
            }
            else
            {
                claimResult = await _userManager.AddClaimAsync(
                    user,
                    new Claim("FullName", model.FullName.Trim()));
            }

            if (!claimResult.Succeeded)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Unable to update Full Name.");

                return View("MyProfile", model);
            }

            // Update Phone Number
            var phoneResult = await _userManager.SetPhoneNumberAsync(
                user,
                model.PhoneNumber.Trim());

            if (!phoneResult.Succeeded)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Unable to update Phone Number.");

                return View("MyProfile", model);
            }

            // Refresh current login claims
            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] =
                "Profile updated successfully.";

            return RedirectToAction(nameof(MyProfile));
        }
    }
}
