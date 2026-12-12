using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    // FR-2.2 add modules, FR-2.3 edit and delete modules (Instructor, own courses only)
    [Authorize(Roles = "Instructor")]
    public class ModulesController : Controller
    {
        private readonly AppDbContext _db;

        public ModulesController(AppDbContext db)
        {
            _db = db;
        }

        // true when the course belongs to the logged-in instructor
        private async Task<bool> OwnsCourse(int courseId)
        {
            int userId = User.GetUserId();
            return await _db.Courses.AnyAsync(c => c.CourseId == courseId && c.InstructorId == userId);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int courseId)
        {
            if (!await OwnsCourse(courseId)) return Forbid();
            int next = (await _db.Modules.Where(m => m.CourseId == courseId).MaxAsync(m => (int?)m.SortOrder) ?? 0) + 1;
            return View(new Module { CourseId = courseId, SortOrder = next });
        }

        [HttpPost]
        public async Task<IActionResult> Create([Bind("CourseId,Title,SortOrder")] Module module)
        {
            if (!await OwnsCourse(module.CourseId)) return Forbid();
            if (!ModelState.IsValid) return View(module);

            module.Title = module.Title.Trim();
            _db.Modules.Add(module);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Module added.";
            return RedirectToAction("Details", "Courses", new { id = module.CourseId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Module module = await _db.Modules.FindAsync(id);
            if (module == null) return NotFound();
            if (!await OwnsCourse(module.CourseId)) return Forbid();
            return View(module);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("ModuleId,CourseId,Title,SortOrder")] Module model)
        {
            if (id != model.ModuleId) return NotFound();
            Module module = await _db.Modules.FindAsync(id);
            if (module == null) return NotFound();
            if (!await OwnsCourse(module.CourseId)) return Forbid();

            model.CourseId = module.CourseId;
            if (!ModelState.IsValid) return View(model);

            module.Title = model.Title.Trim();
            module.SortOrder = model.SortOrder;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Module updated.";
            return RedirectToAction("Details", "Courses", new { id = module.CourseId });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            Module module = await _db.Modules.FindAsync(id);
            if (module == null) return NotFound();
            if (!await OwnsCourse(module.CourseId)) return Forbid();
            return View(module);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Module module = await _db.Modules.FindAsync(id);
            if (module == null) return NotFound();
            if (!await OwnsCourse(module.CourseId)) return Forbid();

            int courseId = module.CourseId;
            _db.Modules.Remove(module);   // its lessons are deleted by the database (ON DELETE CASCADE)
            await _db.SaveChangesAsync();
            TempData["Success"] = "Module deleted.";
            return RedirectToAction("Details", "Courses", new { id = courseId });
        }
    }
}
