using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    // FR-8.3: the Administrator manages course categories (full CRUD)
    [Authorize(Roles = "Administrator")]
    public class CategoriesController : Controller
    {
        private readonly AppDbContext _db;

        public CategoriesController(AppDbContext db)
        {
            _db = db;
        }

        // READ: list
        public async Task<IActionResult> Index()
        {
            List<Category> categories = await _db.Categories.OrderBy(c => c.CategoryName).ToListAsync();
            return View(categories);
        }

        // CREATE
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Category());
        }

        [HttpPost]
        public async Task<IActionResult> Create([Bind("CategoryName,Description")] Category category)
        {
            if (!ModelState.IsValid) return View(category);

            if (await _db.Categories.AnyAsync(c => c.CategoryName == category.CategoryName.Trim()))
            {
                ModelState.AddModelError("CategoryName", "A category with this name already exists.");
                return View(category);
            }

            category.CategoryName = category.CategoryName.Trim();
            _db.Categories.Add(category);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Category created.";
            return RedirectToAction("Index");
        }

        // UPDATE
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Category category = await _db.Categories.FindAsync(id);
            if (category == null) return NotFound();
            return View(category);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("CategoryId,CategoryName,Description")] Category category)
        {
            if (id != category.CategoryId) return NotFound();
            if (!ModelState.IsValid) return View(category);

            // Duplicate check (ignore the category being edited)
            if (await _db.Categories.AnyAsync(c => c.CategoryName == category.CategoryName.Trim() && c.CategoryId != id))
            {
                ModelState.AddModelError("CategoryName", "A category with this name already exists.");
                return View(category);
            }

            Category existing = await _db.Categories.FindAsync(id);
            if (existing == null) return NotFound();

            existing.CategoryName = category.CategoryName.Trim();
            existing.Description = category.Description;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Category updated.";
            return RedirectToAction("Index");
        }

        // DELETE: first a confirmation page, then the real delete
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            Category category = await _db.Categories.FindAsync(id);
            if (category == null) return NotFound();
            return View(category);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Category category = await _db.Categories.FindAsync(id);
            if (category == null) return NotFound();

            // A category used by courses cannot be deleted (it would break the courses)
            if (await _db.Courses.AnyAsync(c => c.CategoryId == id))
            {
                TempData["Error"] = "This category is used by one or more courses, so it cannot be deleted.";
                return RedirectToAction("Index");
            }

            _db.Categories.Remove(category);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Category deleted.";
            return RedirectToAction("Index");
        }
    }
}
