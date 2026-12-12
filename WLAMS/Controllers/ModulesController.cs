using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    [Authorize(Roles = "Instructor")]
    public class ModulesController : Controller
    {
        private readonly Db _db;

        public ModulesController(Db db)
        {
            _db = db;
        }

        private async Task<bool> OwnsCourse(int courseId)
        {
            int count = await _db.CountAsync("SELECT COUNT(*) FROM Courses WHERE CourseId = @courseId AND InstructorId = @userId",
                ("@courseId", courseId), ("@userId", User.GetUserId()));
            return count > 0;
        }

        private Task<Module> Find(int id)
        {
            return _db.FirstAsync("SELECT ModuleId, CourseId, Title, SortOrder FROM Modules WHERE ModuleId = @id",
                Mappers.Module, ("@id", id));
        }

        [HttpGet]
        public async Task<IActionResult> Create(int courseId)
        {
            if (!await OwnsCourse(courseId)) return Forbid();
            int last = await _db.CountAsync("SELECT COALESCE(MAX(SortOrder), 0) FROM Modules WHERE CourseId = @courseId", ("@courseId", courseId));
            return View(new Module { CourseId = courseId, SortOrder = last + 1 });
        }

        [HttpPost]
        public async Task<IActionResult> Create([Bind("CourseId,Title,SortOrder")] Module module)
        {
            if (!await OwnsCourse(module.CourseId)) return Forbid();
            if (!ModelState.IsValid) return View(module);

            await _db.ExecuteAsync("INSERT INTO Modules (CourseId, Title, SortOrder) VALUES (@courseId, @title, @order)",
                ("@courseId", module.CourseId), ("@title", module.Title.Trim()), ("@order", module.SortOrder));
            TempData["Success"] = "Module added.";
            return RedirectToAction("Details", "Courses", new { id = module.CourseId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Module module = await Find(id);
            if (module == null) return NotFound();
            if (!await OwnsCourse(module.CourseId)) return Forbid();
            return View(module);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("ModuleId,Title,SortOrder")] Module model)
        {
            if (id != model.ModuleId) return NotFound();
            Module module = await Find(id);
            if (module == null) return NotFound();
            if (!await OwnsCourse(module.CourseId)) return Forbid();

            model.CourseId = module.CourseId;
            if (!ModelState.IsValid) return View(model);

            await _db.ExecuteAsync("UPDATE Modules SET Title = @title, SortOrder = @order WHERE ModuleId = @id",
                ("@title", model.Title.Trim()), ("@order", model.SortOrder), ("@id", id));
            TempData["Success"] = "Module updated.";
            return RedirectToAction("Details", "Courses", new { id = module.CourseId });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            Module module = await Find(id);
            if (module == null) return NotFound();
            if (!await OwnsCourse(module.CourseId)) return Forbid();
            return View(module);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Module module = await Find(id);
            if (module == null) return NotFound();
            if (!await OwnsCourse(module.CourseId)) return Forbid();

            await _db.ExecuteAsync("DELETE FROM Modules WHERE ModuleId = @id", ("@id", id));
            TempData["Success"] = "Module deleted.";
            return RedirectToAction("Details", "Courses", new { id = module.CourseId });
        }
    }
}
