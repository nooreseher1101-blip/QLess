using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLessProject.Data;
using QLessProject.ViewModels;

namespace QLessProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminQueueController : Controller
    {
        private const int PageSize = 20;

        private static readonly string[] QueueStatuses =
        {
            "Waiting",
            "Serving",
            "Completed"
        };

        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public AdminQueueController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> AllQueues(
            [FromQuery] AdminQueueFilter filter)
        {
            return View(
                "AllQueues",
                await BuildQueueListAsync());
        }

        public async Task<IActionResult> QueueHistory(
            [FromQuery] AdminQueueFilter filter)
        {
            if (!filter.CounterId.HasValue)
            {
                return RedirectToAction(nameof(AllQueues));
            }

            var selectedCounter = await _context.Counters
                .AsNoTracking()
                .Include(c => c.Department)
                .FirstOrDefaultAsync(c => c.Id == filter.CounterId.Value);

            if (selectedCounter == null)
            {
                return NotFound();
            }

            // A queue is represented by a counter in the current data model.
            // Use the counter's department as the authoritative relationship.
            filter.DepartmentId = selectedCounter.DepartmentId;

            // Completed is the only terminal status currently implemented.
            // "All" remains available when an administrator needs to inspect
            // every persisted lifecycle state on this page.
            if (string.IsNullOrWhiteSpace(filter.Status))
            {
                filter.Status = "Completed";
            }

            return View(
                "QueueHistory",
                await BuildPageAsync(
                    filter,
                    isHistory: true,
                    selectedCounter));
        }

        private async Task<AdminQueuePageViewModel> BuildPageAsync(
            AdminQueueFilter filter,
            bool isHistory,
            Models.Counter? selectedCounter = null)
        {
            filter.Page = Math.Max(filter.Page, 1);
            filter.Sort = NormalizeSort(filter.Sort);

            if (string.Equals(
                    filter.Status,
                    "All",
                    StringComparison.OrdinalIgnoreCase))
            {
                filter.Status = "All";
            }
            else if (!string.IsNullOrWhiteSpace(filter.Status))
            {
                var normalizedStatus = QueueStatuses.FirstOrDefault(
                    status => string.Equals(
                        status,
                        filter.Status,
                        StringComparison.OrdinalIgnoreCase));

                filter.Status = normalizedStatus ??
                    (isHistory ? "Completed" : null);
            }

            if (filter.FromDate.HasValue)
            {
                filter.FromDate = filter.FromDate.Value.Date;
            }

            if (filter.ToDate.HasValue)
            {
                filter.ToDate = filter.ToDate.Value.Date;
            }

            if (filter.FromDate.HasValue &&
                filter.ToDate.HasValue &&
                filter.FromDate > filter.ToDate)
            {
                (filter.FromDate, filter.ToDate) =
                    (filter.ToDate, filter.FromDate);
            }

            var departments = await _context.Departments
                .AsNoTracking()
                .OrderBy(d => d.Name)
                .ToListAsync();

            var counters = await _context.Counters
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();

            var query = _context.QueueTickets
                .AsNoTracking()
                .Include(t => t.Department)
                .Include(t => t.Counter)
                .AsQueryable();

            if (filter.DepartmentId.HasValue)
            {
                query = query.Where(t =>
                    t.DepartmentId == filter.DepartmentId.Value);
            }

            if (filter.CounterId.HasValue)
            {
                query = query.Where(t =>
                    t.CounterId == filter.CounterId.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Status) &&
                filter.Status != "All")
            {
                query = query.Where(t => t.Status == filter.Status);
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(t =>
                    t.CreatedAt >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                var exclusiveEnd = filter.ToDate.Value.AddDays(1);
                query = query.Where(t => t.CreatedAt < exclusiveEnd);
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var search = filter.Search.Trim();
                var matchingUserIds = await _userManager.Users
                    .AsNoTracking()
                    .Where(u =>
                        (u.Email != null && u.Email.Contains(search)) ||
                        (u.UserName != null && u.UserName.Contains(search)))
                    .Select(u => u.Id)
                    .ToListAsync();

                query = query.Where(t =>
                    t.TicketNumber.Contains(search) ||
                    (t.UserId != null &&
                     matchingUserIds.Contains(t.UserId)));
            }

            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(
                (double)totalRecords / PageSize);

            if (totalPages > 0)
            {
                filter.Page = Math.Min(filter.Page, totalPages);
            }

            var orderedQuery = filter.Sort switch
            {
                "oldest" => query
                    .OrderBy(t => t.CreatedAt)
                    .ThenBy(t => t.Id),
                "ticket" => query
                    .OrderBy(t => t.TicketNumber)
                    .ThenByDescending(t => t.CreatedAt),
                _ => query
                    .OrderByDescending(t => t.CreatedAt)
                    .ThenByDescending(t => t.Id)
            };

            var tickets = await orderedQuery
                .Skip((filter.Page - 1) * PageSize)
                .Take(PageSize)
                .Select(t => new
                {
                    t.Id,
                    t.TicketNumber,
                    t.UserId,
                    DepartmentName = t.Department != null
                        ? t.Department.Name
                        : "Unknown department",
                    CounterName = t.Counter != null
                        ? t.Counter.Name
                        : "Unknown counter",
                    t.CreatedAt,
                    t.Status
                })
                .ToListAsync();

            var userIds = tickets
                .Where(t => !string.IsNullOrWhiteSpace(t.UserId))
                .Select(t => t.UserId!)
                .Distinct()
                .ToList();

            var users = await _userManager.Users
                .AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .Select(u => new
                {
                    u.Id,
                    u.Email,
                    u.UserName
                })
                .ToDictionaryAsync(u => u.Id);

            var assignedStaff = "No staff assigned";

            if (isHistory && selectedCounter != null)
            {
                var assignments = await _context.StaffAssignments
                    .AsNoTracking()
                    .Where(a => a.CounterId == selectedCounter.Id)
                    .ToListAsync();

                var assignedStaffIds = assignments
                    .Select(a => a.UserId)
                    .Distinct()
                    .ToList();

                var assignedUsers = await _userManager.Users
                    .AsNoTracking()
                    .Where(u => assignedStaffIds.Contains(u.Id))
                    .Select(u => new
                    {
                        u.Email,
                        u.UserName
                    })
                    .ToListAsync();

                var staffNames = assignedUsers
                    .Select(u => u.Email ?? u.UserName)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                if (staffNames.Count > 0)
                {
                    assignedStaff = string.Join(", ", staffNames);
                }
            }

            var rows = tickets
                .Select(t =>
                {
                    users.TryGetValue(t.UserId ?? string.Empty, out var user);

                    return new AdminQueueTicketRow
                    {
                        Id = t.Id,
                        TicketNumber = t.TicketNumber,
                        CustomerInformation =
                            user?.Email ??
                            user?.UserName ??
                            "Unknown customer",
                        DepartmentName = t.DepartmentName,
                        CounterName = t.CounterName,
                        AssignedStaff = assignedStaff,
                        CreatedAt = t.CreatedAt,
                        Status = t.Status
                    };
                })
                .ToList();

            return new AdminQueuePageViewModel
            {
                Tickets = rows,
                Departments = departments,
                Counters = counters,
                Filter = filter,
                IsHistory = isHistory,
                SelectedQueueId = selectedCounter?.Id,
                SelectedQueueName = selectedCounter?.Name ??
                    (filter.CounterId.HasValue
                        ? counters.FirstOrDefault(c =>
                            c.Id == filter.CounterId.Value)?.Name
                        : null),
                SelectedQueueDepartment = selectedCounter?.Department?.Name ??
                    (filter.DepartmentId.HasValue
                        ? departments.FirstOrDefault(d =>
                            d.Id == filter.DepartmentId.Value)?.Name
                        : null),
                SelectedQueueStaff = isHistory ? assignedStaff : null,
                TotalRecords = totalRecords,
                PageSize = PageSize
            };
        }

        private async Task<AdminQueuePageViewModel> BuildQueueListAsync()
        {
            var counters = await _context.Counters
                .AsNoTracking()
                .Include(c => c.Department)
                .Where(c =>
                    c.IsActive &&
                    c.Department != null &&
                    c.Department.IsActive)
                .OrderBy(c => c.Department!.Name)
                .ThenBy(c => c.Name)
                .ToListAsync();

            var assignments = await _context.StaffAssignments
                .AsNoTracking()
                .Where(a => counters.Select(c => c.Id).Contains(a.CounterId))
                .ToListAsync();

            var userIds = assignments
                .Select(a => a.UserId)
                .Distinct()
                .ToList();

            var users = await _userManager.Users
                .AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .Select(u => new
                {
                    u.Id,
                    u.Email,
                    u.UserName
                })
                .ToDictionaryAsync(u => u.Id);

            var queues = counters
                .Select(counter =>
                {
                    var staffNames = assignments
                        .Where(a => a.CounterId == counter.Id)
                        .Select(a =>
                        {
                            users.TryGetValue(a.UserId, out var user);
                            return user?.Email ?? user?.UserName;
                        })
                        .Where(name => !string.IsNullOrWhiteSpace(name))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();

                    return new AdminQueueSummary
                    {
                        DepartmentId = counter.DepartmentId,
                        CounterId = counter.Id,
                        DepartmentName = counter.Department?.Name
                            ?? "Unknown department",
                        CounterName = counter.Name,
                        AssignedStaff = staffNames.Count == 0
                            ? "No staff assigned"
                            : string.Join(", ", staffNames)
                    };
                })
                .ToList();

            return new AdminQueuePageViewModel
            {
                AvailableQueues = queues
            };
        }

        private static string NormalizeSort(string? sort)
        {
            return sort?.ToLowerInvariant() switch
            {
                "oldest" => "oldest",
                "ticket" => "ticket",
                _ => "newest"
            };
        }
    }
}
