using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    // FR-3.3 enrol in a course, FR-3.4 "My Courses" page with progress
    [Authorize(Roles = "Learner")]
    public class EnrollmentsController : Controller
    {
        private readonly AppDbContext _db;

        public EnrollmentsController(AppDbContext db)
        {
            _db = db;
        }

        [HttpPost]
        public async Task<IActionResult> Enroll(int courseId)
        {
            int userId = User.GetUserId();

            // Only published courses can be joined
            Course course = await _db.Courses.FirstOrDefaultAsync(c => c.CourseId == courseId && c.IsPublished);
            if (course == null) return NotFound();

            // Duplicate check: a learner cannot enrol twice in the same course
            if (await _db.Enrollments.AnyAsync(e => e.CourseId == courseId && e.LearnerId == userId))
            {
                TempData["Error"] = "You are already enrolled in this course.";
                return RedirectToAction("MyCourses");
            }

            Enrollment enrollment = new Enrollment { CourseId = courseId, LearnerId = userId, EnrolledAt = DateTime.Now };
            _db.Enrollments.Add(enrollment);
            await _db.SaveChangesAsync();

            TempData["Success"] = "You are now enrolled in \"" + course.Title + "\".";
            return RedirectToAction("MyCourses");
        }

        // The learner's courses with the progress in %
        public async Task<IActionResult> MyCourses()
        {
            List<CourseProgressRow> rows = await BuildRows(User.GetUserId());
            return View(rows);
        }

        // Also used by the dashboard
        public static async Task<List<CourseProgressRow>> BuildRows(AppDbContext db, int learnerId)
        {
            List<Enrollment> enrollments = await db.Enrollments
                .Include(e => e.Course).ThenInclude(c => c.Category)
                .Where(e => e.LearnerId == learnerId)
                .OrderBy(e => e.Course.Title).ToListAsync();

            List<CourseProgressRow> rows = new List<CourseProgressRow>();
            foreach (Enrollment e in enrollments)
            {
                var p = await Helpers.GetProgress(db, e.EnrollmentId, e.CourseId);

                // FR-4.4 continue from the last lesson opened, otherwise from the first lesson
                int? lessonId = e.LastLessonId;
                if (lessonId == null)
                {
                    lessonId = await db.Lessons.Where(l => l.Module.CourseId == e.CourseId)
                        .OrderBy(l => l.Module.SortOrder).ThenBy(l => l.SortOrder)
                        .Select(l => (int?)l.LessonId).FirstOrDefaultAsync();
                }

                rows.Add(new CourseProgressRow
                {
                    Enrollment = e, Course = e.Course,
                    Done = p.done, Total = p.total, Percent = p.percent,
                    ContinueLessonId = lessonId
                });
            }
            return rows;
        }

        private Task<List<CourseProgressRow>> BuildRows(int learnerId)
        {
            return BuildRows(_db, learnerId);
        }
    }
}
