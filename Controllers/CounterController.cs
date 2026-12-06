using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Caching.Memory;
using QLessProject.Models;
using QLessProject.Repositories.Interfaces;

namespace QLessProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CounterController : Controller
    {
        private readonly ICounterRepository _counterRepository;
        private readonly IDepartmentRepository _departmentRepository;
        private readonly IMemoryCache _cache;

        public CounterController(
            ICounterRepository counterRepository,
            IDepartmentRepository departmentRepository,
            IMemoryCache cache)
        {
            _counterRepository = counterRepository;
            _departmentRepository = departmentRepository;
            _cache = cache;
        }

        // Display all counters
        public async Task<IActionResult> Index()
        {
            var counters = await _counterRepository.GetAllAsync();
            return View(counters);
        }

        // Create counter form
        public async Task<IActionResult> Create()
        {
            await LoadDepartments();
            return View();
        }

        // Save new counter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Counter counter)
        {
            ModelState.Remove("Department");
            ModelState.Remove("DepartmentName");

            if (ModelState.IsValid)
            {
                await _counterRepository.AddAsync(counter);

                _cache.Remove("ActiveCounters");

                TempData["Success"] = "Counter added successfully!";
                return RedirectToAction(nameof(Index));
            }

            await LoadDepartments();
            return View(counter);
        }

        // Edit counter form
        public async Task<IActionResult> Edit(int id)
        {
            var counter = await _counterRepository.GetByIdAsync(id);

            if (counter == null)
                return NotFound();

            await LoadDepartments();
            return View(counter);
        }

        // Update counter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Counter counter)
        {
            if (id != counter.Id)
                return NotFound();

            ModelState.Remove("Department");
            ModelState.Remove("DepartmentName");

            if (ModelState.IsValid)
            {
                bool updated = await _counterRepository.UpdateAsync(counter);

                if (!updated)
                    return NotFound();

                _cache.Remove("ActiveCounters");

                TempData["Success"] = "Counter updated successfully!";
                return RedirectToAction(nameof(Index));
            }

            await LoadDepartments();
            return View(counter);
        }

        // Delete counter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            bool deleted = await _counterRepository.DeleteAsync(id);

            if (deleted)
            {
                _cache.Remove("ActiveCounters");
                TempData["Success"] = "Counter deleted successfully!";
            }
            else
            {
                TempData["Success"] = "Counter could not be deleted.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Load departments for dropdown
        private async Task LoadDepartments()
        {
            var departments = await _departmentRepository.GetAllAsync();

            ViewBag.Departments = new SelectList(
                departments,
                "Id",
                "Name"
            );
        }
    }
}