using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    // FR-4.x self-paced learning: study lessons any time, mark them complete,
    // see the progress in %, continue from the last lesson opened
    [Authorize(Roles = "Learner")]
    public class StudyController : Controller
    {
        private readonly AppDbContext _db;

        public StudyController(AppDbContext db)
        {
            _db = db;
        }

        // Finds the enrolment of the logged-in learner in a course (null = not enrolled)
        private async Task<Enrollment> GetEnrollment(int courseId)
        {
            int userId = User.GetUserId();
            return await _db.Enrollments.FirstOrDefaultAsync(e => e.CourseId == courseId && e.LearnerId == userId);
        }

        // The course page of the learner: modules, lessons (done or not), progress and quizzes
        public async Task<IActionResult> Index(int courseId)
        {
            Enrollment enrollment = await GetEnrollment(courseId);
            if (enrollment == null)
            {
                TempData["Error"] = "You must enrol in the course first.";
                return RedirectToAction("Details", "Courses", new { id = courseId });
            }

            Course course = await _db.Courses
                .Include(c => c.Modules).ThenInclude(m => m.Lessons)
                .FirstOrDefaultAsync(c => c.CourseId == courseId);
            if (course == null) return NotFound();

            var progress = await Helpers.GetProgress(_db, enrollment.EnrollmentId, courseId);
            List<int> doneIds = await _db.LessonProgress.Where(p => p.EnrollmentId == enrollment.EnrollmentId)
                                         .Select(p => p.LessonId).ToListAsync();

            // First lesson of the course (used when the learner has not opened any lesson yet)
            int? continueId = enrollment.LastLessonId;
            if (continueId == null)
            {
                continueId = course.Modules.OrderBy(m => m.SortOrder)
                    .SelectMany(m => m.Lessons.OrderBy(l => l.SortOrder))
                    .Select(l => (int?)l.LessonId).FirstOrDefault();
            }

            List<Quiz> quizzes = await _db.Quizzes
                .Where(q => q.CourseId == courseId && q.IsPublished).OrderBy(q => q.Title).ToListAsync();

            int userId = User.GetUserId();
            Dictionary<int, int> used = new Dictionary<int, int>();
            foreach (Quiz q in quizzes)
                used[q.QuizId] = await _db.Attempts.CountAsync(a => a.QuizId == q.QuizId && a.LearnerId == userId);

            StudyViewModel model = new StudyViewModel
            {
                Course = course,
                Enrollment = enrollment,
                CompletedLessonIds = doneIds.ToHashSet(),
                Done = progress.done,
                Total = progress.total,
                Percent = progress.percent,
                ContinueLessonId = continueId,
                Quizzes = quizzes,
                AttemptsUsed = used
            };
            return View(model);
        }

        // Open one lesson (FR-4.1). The lesson is remembered as the last opened one (FR-4.4).
        public async Task<IActionResult> Lesson(int id)
        {
            Lesson lesson = await _db.Lessons.Include(l => l.Module).ThenInclude(m => m.Course)
                .FirstOrDefaultAsync(l => l.LessonId == id);
            if (lesson == null) return NotFound();

            int courseId = lesson.Module.CourseId;
            Enrollment enrollment = await GetEnrollment(courseId);
            if (enrollment == null)
            {
                TempData["Error"] = "You must enrol in the course first.";
                return RedirectToAction("Details", "Courses", new { id = courseId });
            }

            enrollment.LastLessonId = id;
            await _db.SaveChangesAsync();

            // All lessons of the course in the right order, to find the previous and the next one
            List<int> orderedIds = await _db.Lessons.Where(l => l.Module.CourseId == courseId)
                .OrderBy(l => l.Module.SortOrder).ThenBy(l => l.SortOrder)
                .Select(l => l.LessonId).ToListAsync();
            int index = orderedIds.IndexOf(id);

            var progress = await Helpers.GetProgress(_db, enrollment.EnrollmentId, courseId);

            LessonViewModel model = new LessonViewModel
            {
                Lesson = lesson,
                Course = lesson.Module.Course,
                Completed = await _db.LessonProgress.AnyAsync(p => p.EnrollmentId == enrollment.EnrollmentId && p.LessonId == id),
                PreviousLessonId = index > 0 ? orderedIds[index - 1] : null,
                NextLessonId = index < orderedIds.Count - 1 ? orderedIds[index + 1] : null,
                Percent = progress.percent
            };
            return View(model);
        }

        // FR-4.2 mark a lesson as complete
        [HttpPost]
        public async Task<IActionResult> Complete(int id)
        {
            Lesson lesson = await _db.Lessons.Include(l => l.Module).FirstOrDefaultAsync(l => l.LessonId == id);
            if (lesson == null) return NotFound();

            int courseId = lesson.Module.CourseId;
            Enrollment enrollment = await GetEnrollment(courseId);
            if (enrollment == null) return Forbid();

            // Duplicate check: a lesson can only be completed once
            bool already = await _db.LessonProgress.AnyAsync(p => p.EnrollmentId == enrollment.EnrollmentId && p.LessonId == id);
            if (!already)
            {
                _db.LessonProgress.Add(new LessonProgress { EnrollmentId = enrollment.EnrollmentId, LessonId = id, CompletedAt = DateTime.Now });
                await _db.SaveChangesAsync();
            }

            TempData["Success"] = "Lesson marked as complete.";

            // Go to the next lesson, or back to the course page after the last lesson
            List<int> orderedIds = await _db.Lessons.Where(l => l.Module.CourseId == courseId)
                .OrderBy(l => l.Module.SortOrder).ThenBy(l => l.SortOrder)
                .Select(l => l.LessonId).ToListAsync();
            int index = orderedIds.IndexOf(id);
            if (index < orderedIds.Count - 1)
                return RedirectToAction("Lesson", new { id = orderedIds[index + 1] });
            return RedirectToAction("Index", new { courseId });
        }
    }
}
