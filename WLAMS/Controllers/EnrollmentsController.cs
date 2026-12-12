using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WLAMS.Data;

namespace WLAMS.Controllers
{
    [Authorize(Roles = "Learner")]
    public class EnrollmentsController : Controller
    {
        private readonly Db _db;

        public EnrollmentsController(Db db)
        {
            _db = db;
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
            return View(await Helpers.GetMyCourses(_db, User.GetUserId()));
        }
    }
}
