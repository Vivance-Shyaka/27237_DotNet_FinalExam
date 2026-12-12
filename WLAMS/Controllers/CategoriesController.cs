using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class CategoriesController : Controller
    {
        private readonly Db _db;

        public CategoriesController(Db db)
        {
            _db = db;
        }

        private Task<Category> Find(int id)
        {
            return _db.FirstAsync("SELECT CategoryId, CategoryName, Description FROM Categories WHERE CategoryId = @id",
                Mappers.Category, ("@id", id));
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _db.ListAsync(
                "SELECT CategoryId, CategoryName, Description FROM Categories ORDER BY CategoryName", Mappers.Category);
            return View(categories);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Category());
        }

        [HttpPost]
        public async Task<IActionResult> Create([Bind("CategoryName,Description")] Category category)
        {
            if (!ModelState.IsValid) return View(category);

            string name = category.CategoryName.Trim();
            int existing = await _db.CountAsync("SELECT COUNT(*) FROM Categories WHERE CategoryName = @name", ("@name", name));
            if (existing > 0)
            {
                ModelState.AddModelError("CategoryName", "A category with this name already exists.");
                return View(category);
            }

            await _db.ExecuteAsync("INSERT INTO Categories (CategoryName, Description) VALUES (@name, @description)",
                ("@name", name), ("@description", category.Description));
            TempData["Success"] = "Category created.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Category category = await Find(id);
            if (category == null) return NotFound();
            return View(category);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("CategoryId,CategoryName,Description")] Category category)
        {
            if (id != category.CategoryId) return NotFound();
            if (!ModelState.IsValid) return View(category);

            string name = category.CategoryName.Trim();
            int existing = await _db.CountAsync(
                "SELECT COUNT(*) FROM Categories WHERE CategoryName = @name AND CategoryId <> @id", ("@name", name), ("@id", id));
            if (existing > 0)
            {
                ModelState.AddModelError("CategoryName", "A category with this name already exists.");
                return View(category);
            }

            await _db.ExecuteAsync("UPDATE Categories SET CategoryName = @name, Description = @description WHERE CategoryId = @id",
                ("@name", name), ("@description", category.Description), ("@id", id));
            TempData["Success"] = "Category updated.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            Category category = await Find(id);
            if (category == null) return NotFound();
            return View(category);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            int used = await _db.CountAsync("SELECT COUNT(*) FROM Courses WHERE CategoryId = @id", ("@id", id));
            if (used > 0)
            {
                TempData["Error"] = "This category is used by one or more courses, so it cannot be deleted.";
                return RedirectToAction("Index");
            }

            await _db.ExecuteAsync("DELETE FROM Categories WHERE CategoryId = @id", ("@id", id));
            TempData["Success"] = "Category deleted.";
            return RedirectToAction("Index");
        }
    }
}
