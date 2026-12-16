using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WLAMS.Data;
using WLAMS.Services;

namespace WLAMS.Controllers
{
    [Authorize(Roles = "Learner")]
    public class EnrollmentsController : Controller
    {
        private readonly Db _db;
        private readonly ILearningService _learning;

        public EnrollmentsController(Db db, ILearningService learning)
        {
            _db = db;
            _learning = learning;
        }

        [HttpPost]
        public async Task<IActionResult> Enroll(int courseId)
        {
            int userId = User.GetUserId();

            var titles = await _db.ListAsync("SELECT Title FROM Courses WHERE CourseId = @courseId AND IsPublished = 1",
                r => r.GetString("Title"), ("@courseId", courseId));
            if (titles.Count == 0) return NotFound();

            int already = await _db.CountAsync("SELECT COUNT(*) FROM Enrollments WHERE CourseId = @courseId AND LearnerId = @userId",
                ("@courseId", courseId), ("@userId", userId));
            if (already > 0)
            {
                TempData["Error"] = "You are already enrolled in this course.";
                return RedirectToAction("MyCourses");
            }

            await _db.ExecuteAsync("INSERT INTO Enrollments (CourseId, LearnerId) VALUES (@courseId, @userId)",
                ("@courseId", courseId), ("@userId", userId));
            TempData["Success"] = "You are now enrolled in " + titles[0] + ".";
            return RedirectToAction("MyCourses");
        }

        public async Task<IActionResult> MyCourses()
        {
            return View(await _learning.GetMyCoursesAsync(User.GetUserId()));
        }
    }
}
