using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    // FR-5.1 create quizzes, FR-5.4 time limit / passing mark / attempts, FR-5.5 publish,
    // FR-8.4 the Administrator can unpublish or remove any quiz
    [Authorize(Roles = "Instructor,Administrator")]
    public class QuizzesController : Controller
    {
        private readonly AppDbContext _db;

        public QuizzesController(AppDbContext db)
        {
            _db = db;
        }

        private async Task<bool> OwnsCourse(int courseId)
        {
            int userId = User.GetUserId();
            return await _db.Courses.AnyAsync(c => c.CourseId == courseId && c.InstructorId == userId);
        }

        // The Administrator may manage any quiz, an Instructor only the quizzes of his courses
        private async Task<bool> CanManage(Quiz quiz)
        {
            return User.IsInRole("Administrator") || await OwnsCourse(quiz.CourseId);
        }

        // Quiz page: settings + the list of questions
        public async Task<IActionResult> Details(int id)
        {
            Quiz quiz = await _db.Quizzes.Include(q => q.Course).Include(q => q.Questions)
                .FirstOrDefaultAsync(q => q.QuizId == id);
            if (quiz == null) return NotFound();
            if (!await CanManage(quiz)) return Forbid();
            return View(quiz);
        }

        [Authorize(Roles = "Instructor")]
        [HttpGet]
        public async Task<IActionResult> Create(int courseId)
        {
            if (!await OwnsCourse(courseId)) return Forbid();
            return View(new Quiz { CourseId = courseId, MaxAttempts = 1 });
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        public async Task<IActionResult> Create([Bind("CourseId,Title,TimeLimitMinutes,PassingMark,MaxAttempts")] Quiz quiz)
        {
            if (!await OwnsCourse(quiz.CourseId)) return Forbid();
            if (!ModelState.IsValid) return View(quiz);

            quiz.Title = quiz.Title.Trim();
            quiz.IsPublished = false;      // a new quiz is a draft until questions are added
            _db.Quizzes.Add(quiz);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Quiz created. Now add the questions.";
            return RedirectToAction("Details", new { id = quiz.QuizId });
        }

        [Authorize(Roles = "Instructor")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Quiz quiz = await _db.Quizzes.FindAsync(id);
            if (quiz == null) return NotFound();
            if (!await OwnsCourse(quiz.CourseId)) return Forbid();
            return View(quiz);
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("QuizId,Title,TimeLimitMinutes,PassingMark,MaxAttempts")] Quiz model)
        {
            if (id != model.QuizId) return NotFound();
            Quiz quiz = await _db.Quizzes.FindAsync(id);
            if (quiz == null) return NotFound();
            if (!await OwnsCourse(quiz.CourseId)) return Forbid();

            model.CourseId = quiz.CourseId;
            if (!ModelState.IsValid) return View(model);

            quiz.Title = model.Title.Trim();
            quiz.TimeLimitMinutes = model.TimeLimitMinutes;
            quiz.PassingMark = model.PassingMark;
            quiz.MaxAttempts = model.MaxAttempts;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Quiz updated.";
            return RedirectToAction("Details", new { id });
        }

        // FR-5.5 publish (so enrolled learners can take it) / unpublish
        [HttpPost]
        public async Task<IActionResult> TogglePublish(int id)
        {
            Quiz quiz = await _db.Quizzes.Include(q => q.Questions).FirstOrDefaultAsync(q => q.QuizId == id);
            if (quiz == null) return NotFound();
            if (!await CanManage(quiz)) return Forbid();

            // A quiz without questions cannot be published
            if (!quiz.IsPublished && !quiz.Questions.Any())
            {
                TempData["Error"] = "Add at least one question before publishing the quiz.";
                return RedirectToAction("Details", new { id });
            }

            quiz.IsPublished = !quiz.IsPublished;
            await _db.SaveChangesAsync();
            TempData["Success"] = quiz.IsPublished ? "Quiz published." : "Quiz unpublished.";
            return RedirectToAction("Details", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            Quiz quiz = await _db.Quizzes.FindAsync(id);
            if (quiz == null) return NotFound();
            if (!await CanManage(quiz)) return Forbid();
            return View(quiz);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Quiz quiz = await _db.Quizzes.FindAsync(id);
            if (quiz == null) return NotFound();
            if (!await CanManage(quiz)) return Forbid();

            int courseId = quiz.CourseId;
            _db.Quizzes.Remove(quiz);   // questions and attempts are deleted by the database (ON DELETE CASCADE)
            await _db.SaveChangesAsync();

            TempData["Success"] = "Quiz deleted.";
            return RedirectToAction("Details", "Courses", new { id = courseId });
        }
    }
}
