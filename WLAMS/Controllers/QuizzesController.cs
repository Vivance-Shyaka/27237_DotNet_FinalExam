using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    [Authorize(Roles = "Instructor,Administrator")]
    public class QuizzesController : Controller
    {
        private readonly Db _db;

        public QuizzesController(Db db)
        {
            _db = db;
        }

        private async Task<bool> OwnsCourse(int courseId)
        {
            int count = await _db.CountAsync("SELECT COUNT(*) FROM Courses WHERE CourseId = @courseId AND InstructorId = @userId",
                ("@courseId", courseId), ("@userId", User.GetUserId()));
            return count > 0;
        }

        private async Task<bool> CanManage(Quiz quiz)
        {
            return User.IsInRole("Administrator") || await OwnsCourse(quiz.CourseId);
        }

        private Task<Quiz> Find(int id)
        {
            return _db.FirstAsync(Mappers.QuizSql + "WHERE q.QuizId = @id", Mappers.Quiz, ("@id", id));
        }

        public async Task<IActionResult> Details(int id)
        {
            Quiz quiz = await Find(id);
            if (quiz == null) return NotFound();
            if (!await CanManage(quiz)) return Forbid();

            quiz.Questions = await _db.ListAsync(Mappers.QuestionSql + "WHERE QuizId = @id ORDER BY QuestionId",
                Mappers.Question, ("@id", id));
            return View(quiz);
        }

        [Authorize(Roles = "Instructor")]
        [HttpGet]
        public async Task<IActionResult> Create(int courseId)
        {
            if (!await OwnsCourse(courseId)) return Forbid();
            return View(new Quiz { CourseId = courseId });
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        public async Task<IActionResult> Create([Bind("CourseId,Title,TimeLimitMinutes,PassingMark,MaxAttempts")] Quiz quiz)
        {
            if (!await OwnsCourse(quiz.CourseId)) return Forbid();
            if (!ModelState.IsValid) return View(quiz);

            int id = await _db.InsertAsync(
                @"INSERT INTO Quizzes (CourseId, Title, TimeLimitMinutes, PassingMark, MaxAttempts, IsPublished)
                  VALUES (@courseId, @title, @time, @passing, @attempts, 0)",
                ("@courseId", quiz.CourseId), ("@title", quiz.Title.Trim()), ("@time", quiz.TimeLimitMinutes),
                ("@passing", quiz.PassingMark), ("@attempts", quiz.MaxAttempts));

            TempData["Success"] = "Quiz created. Now add the questions.";
            return RedirectToAction("Details", new { id });
        }

        [Authorize(Roles = "Instructor")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Quiz quiz = await Find(id);
            if (quiz == null) return NotFound();
            if (!await OwnsCourse(quiz.CourseId)) return Forbid();
            return View(quiz);
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("QuizId,Title,TimeLimitMinutes,PassingMark,MaxAttempts")] Quiz model)
        {
            if (id != model.QuizId) return NotFound();
            Quiz quiz = await Find(id);
            if (quiz == null) return NotFound();
            if (!await OwnsCourse(quiz.CourseId)) return Forbid();

            model.CourseId = quiz.CourseId;
            if (!ModelState.IsValid) return View(model);

            await _db.ExecuteAsync(
                @"UPDATE Quizzes SET Title = @title, TimeLimitMinutes = @time, PassingMark = @passing, MaxAttempts = @attempts
                  WHERE QuizId = @id",
                ("@title", model.Title.Trim()), ("@time", model.TimeLimitMinutes),
                ("@passing", model.PassingMark), ("@attempts", model.MaxAttempts), ("@id", id));

            TempData["Success"] = "Quiz updated.";
            return RedirectToAction("Details", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> TogglePublish(int id)
        {
            Quiz quiz = await Find(id);
            if (quiz == null) return NotFound();
            if (!await CanManage(quiz)) return Forbid();

            int questions = await _db.CountAsync("SELECT COUNT(*) FROM Questions WHERE QuizId = @id", ("@id", id));
            if (!quiz.IsPublished && questions == 0)
            {
                TempData["Error"] = "Add at least one question before publishing the quiz.";
                return RedirectToAction("Details", new { id });
            }

            await _db.ExecuteAsync("UPDATE Quizzes SET IsPublished = 1 - IsPublished WHERE QuizId = @id", ("@id", id));
            TempData["Success"] = quiz.IsPublished ? "Quiz unpublished." : "Quiz published.";
            return RedirectToAction("Details", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            Quiz quiz = await Find(id);
            if (quiz == null) return NotFound();
            if (!await CanManage(quiz)) return Forbid();
            return View(quiz);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Quiz quiz = await Find(id);
            if (quiz == null) return NotFound();
            if (!await CanManage(quiz)) return Forbid();

            await _db.ExecuteAsync("DELETE FROM Quizzes WHERE QuizId = @id", ("@id", id));
            TempData["Success"] = "Quiz deleted.";
            return RedirectToAction("Details", "Courses", new { id = quiz.CourseId });
        }
    }
}
