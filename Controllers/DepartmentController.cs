using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using QLessProject.Models;
using QLessProject.Repositories.Interfaces;

namespace QLessProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DepartmentController : Controller
    {
        private readonly IRepository<Department> _departmentRepository;
        private readonly IMemoryCache _cache;

        public DepartmentController(
            IRepository<Department> departmentRepository,
            IMemoryCache cache)
        {
            _departmentRepository = departmentRepository;
            _cache = cache;
        }

        // Display all departments
        public async Task<IActionResult> Index()
        {
            var departments = await _departmentRepository.GetAllAsync();
            return View(departments);
        }

        // Display create form
        public IActionResult Create()
        {
            return View();
        }

        // Save new department
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Department department)
        {
            if (ModelState.IsValid)
            {
                await _departmentRepository.AddAsync(department);
                await _departmentRepository.SaveAsync();

                _cache.Remove("ActiveDepartments");

                TempData["Success"] = "Department added successfully!";
                return RedirectToAction(nameof(Index));
            }

            return View(department);
        }

        // Display edit form
        public async Task<IActionResult> Edit(int id)
        {
            var department = await _departmentRepository.GetByIdAsync(id);

            if (department == null)
                return NotFound();

            return View(department);
        }

        // Update department
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Department department)
        {
            if (id != department.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                var existingDepartment =
                    await _departmentRepository.GetByIdAsync(id);

                if (existingDepartment == null)
                    return NotFound();

                _departmentRepository.Update(department);
                await _departmentRepository.SaveAsync();

                _cache.Remove("ActiveDepartments");

                TempData["Success"] = "Department updated successfully!";
                return RedirectToAction(nameof(Index));
            }

            return View(department);
        }

        // Delete department
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var department = await _departmentRepository.GetByIdAsync(id);

            if (department == null)
                return NotFound();

            _departmentRepository.Delete(department);
            await _departmentRepository.SaveAsync();

            _cache.Remove("ActiveDepartments");

            TempData["Success"] = "Department deleted successfully!";

            return RedirectToAction(nameof(Index));
        }
    }
}
