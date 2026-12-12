using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    // FR-2.2 add lessons (text, video, document), FR-2.3 edit and delete lessons
    [Authorize(Roles = "Instructor")]
    public class LessonsController : Controller
    {
        private readonly AppDbContext _db;

        public LessonsController(AppDbContext db)
        {
            _db = db;
        }

        // Finds the module and checks that its course belongs to the logged-in instructor
        private async Task<Module> GetOwnModule(int moduleId)
        {
            int userId = User.GetUserId();
            return await _db.Modules.Include(m => m.Course)
                .FirstOrDefaultAsync(m => m.ModuleId == moduleId && m.Course.InstructorId == userId);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int moduleId)
        {
            Module module = await GetOwnModule(moduleId);
            if (module == null) return NotFound();

            int next = (await _db.Lessons.Where(l => l.ModuleId == moduleId).MaxAsync(l => (int?)l.SortOrder) ?? 0) + 1;
            ViewBag.ModuleTitle = module.Title;
            return View(new Lesson { ModuleId = moduleId, SortOrder = next });
        }

        [HttpPost]
        public async Task<IActionResult> Create([Bind("ModuleId,Title,LessonType,Content,SortOrder")] Lesson lesson)
        {
            Module module = await GetOwnModule(lesson.ModuleId);
            if (module == null) return NotFound();
            if (!ModelState.IsValid)
            {
                ViewBag.ModuleTitle = module.Title;
                return View(lesson);
            }

            lesson.Title = lesson.Title.Trim();
            _db.Lessons.Add(lesson);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Lesson added.";
            return RedirectToAction("Details", "Courses", new { id = module.CourseId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Lesson lesson = await _db.Lessons.FindAsync(id);
            if (lesson == null) return NotFound();
            Module module = await GetOwnModule(lesson.ModuleId);
            if (module == null) return NotFound();

            ViewBag.ModuleTitle = module.Title;
            return View(lesson);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("LessonId,Title,LessonType,Content,SortOrder")] Lesson model)
        {
            if (id != model.LessonId) return NotFound();
            Lesson lesson = await _db.Lessons.FindAsync(id);
            if (lesson == null) return NotFound();
            Module module = await GetOwnModule(lesson.ModuleId);
            if (module == null) return NotFound();

            if (!ModelState.IsValid)
            {
                model.ModuleId = lesson.ModuleId;
                ViewBag.ModuleTitle = module.Title;
                return View(model);
            }

            lesson.Title = model.Title.Trim();
            lesson.LessonType = model.LessonType;
            lesson.Content = model.Content;
            lesson.SortOrder = model.SortOrder;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Lesson updated.";
            return RedirectToAction("Details", "Courses", new { id = module.CourseId });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            Lesson lesson = await _db.Lessons.FindAsync(id);
            if (lesson == null) return NotFound();
            if (await GetOwnModule(lesson.ModuleId) == null) return NotFound();
            return View(lesson);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Lesson lesson = await _db.Lessons.FindAsync(id);
            if (lesson == null) return NotFound();
            Module module = await GetOwnModule(lesson.ModuleId);
            if (module == null) return NotFound();

            _db.Lessons.Remove(lesson);   // progress rows are deleted by the database (ON DELETE CASCADE)
            await _db.SaveChangesAsync();
            TempData["Success"] = "Lesson deleted.";
            return RedirectToAction("Details", "Courses", new { id = module.CourseId });
        }
    }
}
