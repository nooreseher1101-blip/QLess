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
    public class AdminStaffController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ApplicationDbContext _context;

        public AdminStaffController(
            UserManager<IdentityUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        // Display users, departments, counters and assignments
        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users.ToListAsync();

            var departments = await _context.Departments.ToListAsync();

            var counters = await _context.Counters.ToListAsync();

            var assignments = await _context.StaffAssignments
                .ToListAsync();

            var userRoles = new Dictionary<string, IList<string>>();

            foreach (var user in users)
            {
                userRoles[user.Id] =
                    await _userManager.GetRolesAsync(user);
            }

            var viewModel = new StaffManagementViewModel
            {
                Users = users,
                Departments = departments,
                Counters = counters,

                Assignments = assignments
                    .GroupBy(a => a.UserId)
                    .ToDictionary(g => g.Key, g => g.First()),

                UserRoles = userRoles
            };

            return View(viewModel);
        }

        // AJAX GET: Load counters according to department
        [HttpGet]
        public async Task<IActionResult> GetCountersByDepartment(
            int departmentId)
        {
            var counters = await _context.Counters
                .Where(c =>
                    c.DepartmentId == departmentId &&
                    c.IsActive)
                .Select(c => new
                {
                    id = c.Id,
                    name = c.Name
                })
                .ToListAsync();

            return Json(counters);
        }

        // AJAX POST: Assign or update staff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignStaff(
            string id,
            int departmentId,
            int counterId)
        {
            // Find user
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "User not found."
                });
            }

            // Validate department
            var department = await _context.Departments
                .FirstOrDefaultAsync(d =>
                    d.Id == departmentId &&
                    d.IsActive);

            // Validate counter
            var counter = await _context.Counters
                .FirstOrDefaultAsync(c =>
                    c.Id == counterId &&
                    c.DepartmentId == departmentId &&
                    c.IsActive);

            if (department == null || counter == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Please select a valid active department and counter."
                });
            }

            // Assign Staff role if not already assigned
            if (!await _userManager.IsInRoleAsync(user, "Staff"))
            {
                var roleResult = await _userManager.AddToRoleAsync(
                    user, "Staff");

                if (!roleResult.Succeeded)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Could not assign Staff role."
                    });
                }
            }

            // Find existing staff assignment
            var assignment = await _context.StaffAssignments
                .FirstOrDefaultAsync(a => a.UserId == id);

            if (assignment == null)
            {
                // Create new assignment
                assignment = new StaffAssignment
                {
                    UserId = id,
                    DepartmentId = departmentId,
                    CounterId = counterId,
                    AssignedAt = DateTime.Now
                };

                _context.StaffAssignments.Add(assignment);
            }
            else
            {
                // Update existing assignment
                assignment.DepartmentId = departmentId;
                assignment.CounterId = counterId;
            }

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "Staff role and counter assignment saved successfully!"
            });
        }

        // AJAX: Remove staff role and assignment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveStaff(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "User not found."
                });
            }

            // Remove Staff role
            if (await _userManager.IsInRoleAsync(user, "Staff"))
            {
                var result = await _userManager.RemoveFromRoleAsync(user, "Staff");

                if (!result.Succeeded)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Could not remove Staff role."
                    });
                }
            }

            // Remove department/counter assignment
            var assignment = await _context.StaffAssignments
                .FirstOrDefaultAsync(a => a.UserId == id);

            if (assignment != null)
            {
                _context.StaffAssignments.Remove(assignment);
                await _context.SaveChangesAsync();
            }

            return Json(new
            {
                success = true,
                message = "Staff role and assignment removed successfully!"
            });
        }

    }
}