using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WLAMS.Data;
using WLAMS.Models;
using WLAMS.Services;

namespace WLAMS.Controllers
{
    [Authorize(Roles = "Learner")]
    public class StudyController : Controller
    {
        private readonly Db _db;
        private readonly ILearningService _learning;

        public StudyController(Db db, ILearningService learning)
        {
            _db = db;
            _learning = learning;
        }

        private Task<Enrollment> GetEnrollment(int courseId)
        {
            return _db.FirstAsync(
                @"SELECT EnrollmentId, CourseId, LearnerId, EnrolledAt, LastLessonId
                  FROM Enrollments WHERE CourseId = @courseId AND LearnerId = @userId",
                Mappers.Enrollment, ("@courseId", courseId), ("@userId", User.GetUserId()));
        }

        private Task<List<int>> LessonIdsInOrder(int courseId)
        {
            return _db.ListAsync(
                @"SELECT l.LessonId FROM Lessons l JOIN Modules m ON m.ModuleId = l.ModuleId
                  WHERE m.CourseId = @courseId ORDER BY m.SortOrder, l.SortOrder, l.LessonId",
                r => r.GetInt32("LessonId"), ("@courseId", courseId));
        }

        public async Task<IActionResult> Index(int courseId)
        {
            Enrollment enrollment = await GetEnrollment(courseId);
            if (enrollment == null)
            {
                TempData["Error"] = "You must enrol in the course first.";
                return RedirectToAction("Details", "Courses", new { id = courseId });
            }

            Course course = await _db.FirstAsync(Mappers.CourseSql + "WHERE c.CourseId = @id", Mappers.Course, ("@id", courseId));
            if (course == null) return NotFound();

            var progress = await _learning.GetProgressAsync(enrollment.EnrollmentId, courseId);
            var doneIds = await _db.ListAsync("SELECT LessonId FROM LessonProgress WHERE EnrollmentId = @id",
                r => r.GetInt32("LessonId"), ("@id", enrollment.EnrollmentId));

            int? continueId = enrollment.LastLessonId;
            if (continueId == null)
            {
                var ids = await LessonIdsInOrder(courseId);
                if (ids.Count > 0) continueId = ids[0];
            }

            var quizzes = await _db.ListAsync(Mappers.QuizSql + "WHERE q.CourseId = @id AND q.IsPublished = 1 ORDER BY q.Title",
                Mappers.Quiz, ("@id", courseId));
            var used = new Dictionary<int, int>();
            foreach (Quiz q in quizzes)
            {
                used[q.QuizId] = await _db.CountAsync("SELECT COUNT(*) FROM Attempts WHERE QuizId = @quizId AND LearnerId = @userId",
                    ("@quizId", q.QuizId), ("@userId", User.GetUserId()));
            }

            return View(new StudyViewModel
            {
                Course = course,
                Enrollment = enrollment,
                Modules = await _learning.LoadModulesAsync(courseId),
                CompletedLessonIds = doneIds.ToHashSet(),
                Done = progress.done, Total = progress.total, Percent = progress.percent,
                ContinueLessonId = continueId,
                Quizzes = quizzes,
                AttemptsUsed = used
            });
        }

        public async Task<IActionResult> Lesson(int id)
        {
            LessonViewModel model = await _db.FirstAsync(
                @"SELECT l.LessonId, l.ModuleId, l.Title, l.LessonType, l.Content, l.SortOrder,
                         m.Title AS ModuleTitle, m.CourseId, c.Title AS CourseTitle
                  FROM Lessons l
                  JOIN Modules m ON m.ModuleId = l.ModuleId
                  JOIN Courses c ON c.CourseId = m.CourseId
                  WHERE l.LessonId = @id",
                r => new LessonViewModel
                {
                    Lesson = Mappers.Lesson(r),
                    ModuleTitle = r.GetString("ModuleTitle"),
                    CourseId = r.GetInt32("CourseId"),
                    CourseTitle = r.GetString("CourseTitle")
                }, ("@id", id));
            if (model == null) return NotFound();

            Enrollment enrollment = await GetEnrollment(model.CourseId);
            if (enrollment == null)
            {
                TempData["Error"] = "You must enrol in the course first.";
                return RedirectToAction("Details", "Courses", new { id = model.CourseId });
            }

            await _db.ExecuteAsync("UPDATE Enrollments SET LastLessonId = @lessonId WHERE EnrollmentId = @id",
                ("@lessonId", id), ("@id", enrollment.EnrollmentId));

            var ids = await LessonIdsInOrder(model.CourseId);
            int index = ids.IndexOf(id);
            model.PreviousLessonId = index > 0 ? ids[index - 1] : null;
            model.NextLessonId = index < ids.Count - 1 ? ids[index + 1] : null;
            model.Completed = await _db.CountAsync(
                "SELECT COUNT(*) FROM LessonProgress WHERE EnrollmentId = @enrollmentId AND LessonId = @lessonId",
                ("@enrollmentId", enrollment.EnrollmentId), ("@lessonId", id)) > 0;
            model.Percent = (await _learning.GetProgressAsync(enrollment.EnrollmentId, model.CourseId)).percent;

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Complete(int id)
        {
            var courseIds = await _db.ListAsync("SELECT CourseId FROM Modules m JOIN Lessons l ON l.ModuleId = m.ModuleId WHERE l.LessonId = @id",
                r => r.GetInt32("CourseId"), ("@id", id));
            if (courseIds.Count == 0) return NotFound();
            int courseId = courseIds[0];

            Enrollment enrollment = await GetEnrollment(courseId);
            if (enrollment == null) return Forbid();

            int already = await _db.CountAsync(
                "SELECT COUNT(*) FROM LessonProgress WHERE EnrollmentId = @enrollmentId AND LessonId = @lessonId",
                ("@enrollmentId", enrollment.EnrollmentId), ("@lessonId", id));
            if (already == 0)
            {
                await _db.ExecuteAsync("INSERT INTO LessonProgress (EnrollmentId, LessonId) VALUES (@enrollmentId, @lessonId)",
                    ("@enrollmentId", enrollment.EnrollmentId), ("@lessonId", id));
            }

            TempData["Success"] = "Lesson marked as complete.";

            var ids = await LessonIdsInOrder(courseId);
            int index = ids.IndexOf(id);
            if (index < ids.Count - 1)
                return RedirectToAction("Lesson", new { id = ids[index + 1] });
            return RedirectToAction("Index", new { courseId });
        }
    }
}
