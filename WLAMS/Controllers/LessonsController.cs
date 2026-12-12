using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    [Authorize(Roles = "Instructor")]
    public class LessonsController : Controller
    {
        private readonly Db _db;

        public LessonsController(Db db)
        {
            _db = db;
        }

        // The module, only if its course belongs to the logged-in instructor
        private Task<Module> GetOwnModule(int moduleId)
        {
            return _db.FirstAsync(
                @"SELECT m.ModuleId, m.CourseId, m.Title, m.SortOrder
                  FROM Modules m JOIN Courses c ON c.CourseId = m.CourseId
                  WHERE m.ModuleId = @moduleId AND c.InstructorId = @userId",
                Mappers.Module, ("@moduleId", moduleId), ("@userId", User.GetUserId()));
        }

        private Task<Lesson> Find(int id)
        {
            return _db.FirstAsync("SELECT LessonId, ModuleId, Title, LessonType, Content, SortOrder FROM Lessons WHERE LessonId = @id",
                Mappers.Lesson, ("@id", id));
        }

        [HttpGet]
        public async Task<IActionResult> Create(int moduleId)
        {
            Module module = await GetOwnModule(moduleId);
            if (module == null) return NotFound();

            int last = await _db.CountAsync("SELECT COALESCE(MAX(SortOrder), 0) FROM Lessons WHERE ModuleId = @moduleId", ("@moduleId", moduleId));
            ViewBag.ModuleTitle = module.Title;
            return View(new Lesson { ModuleId = moduleId, SortOrder = last + 1 });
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

            await _db.ExecuteAsync(
                @"INSERT INTO Lessons (ModuleId, Title, LessonType, Content, SortOrder)
                  VALUES (@moduleId, @title, @type, @content, @order)",
                ("@moduleId", lesson.ModuleId), ("@title", lesson.Title.Trim()), ("@type", lesson.LessonType),
                ("@content", lesson.Content), ("@order", lesson.SortOrder));
            TempData["Success"] = "Lesson added.";
            return RedirectToAction("Details", "Courses", new { id = module.CourseId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Lesson lesson = await Find(id);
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
            Lesson lesson = await Find(id);
            if (lesson == null) return NotFound();
            Module module = await GetOwnModule(lesson.ModuleId);
            if (module == null) return NotFound();

            if (!ModelState.IsValid)
            {
                model.ModuleId = lesson.ModuleId;
                ViewBag.ModuleTitle = module.Title;
                return View(model);
            }

            await _db.ExecuteAsync(
                "UPDATE Lessons SET Title = @title, LessonType = @type, Content = @content, SortOrder = @order WHERE LessonId = @id",
                ("@title", model.Title.Trim()), ("@type", model.LessonType), ("@content", model.Content),
                ("@order", model.SortOrder), ("@id", id));
            TempData["Success"] = "Lesson updated.";
            return RedirectToAction("Details", "Courses", new { id = module.CourseId });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            Lesson lesson = await Find(id);
            if (lesson == null) return NotFound();
            if (await GetOwnModule(lesson.ModuleId) == null) return NotFound();
            return View(lesson);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Lesson lesson = await Find(id);
            if (lesson == null) return NotFound();
            Module module = await GetOwnModule(lesson.ModuleId);
            if (module == null) return NotFound();

            await _db.ExecuteAsync("DELETE FROM Lessons WHERE LessonId = @id", ("@id", id));
            TempData["Success"] = "Lesson deleted.";
            return RedirectToAction("Details", "Courses", new { id = module.CourseId });
        }
    }
}
