using Microsoft.AspNetCore.Mvc;
using WLAMS.Data;
using WLAMS.Models;
using WLAMS.Services;

namespace WLAMS.Controllers
{
    public class HomeController : Controller
    {
        private readonly Db _db;
        private readonly ILearningService _learning;

        public HomeController(Db db, ILearningService learning)
        {
            _db = db;
            _learning = learning;
        }

        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel();
            if (!User.Identity.IsAuthenticated) return View(model);

            int userId = User.GetUserId();

            if (User.IsInRole("Learner"))
            {
                model.MyCourses = await _learning.GetMyCoursesAsync(userId);
                model.RecentAttempts = await _db.ListAsync(
                    Mappers.AttemptSql + "WHERE a.LearnerId = @userId AND a.SubmittedAt IS NOT NULL ORDER BY a.SubmittedAt DESC LIMIT 5",
                    Mappers.Attempt, ("@userId", userId));
            }
            else if (User.IsInRole("Instructor"))
            {
                var courses = await _db.ListAsync(Mappers.CourseSql + "WHERE c.InstructorId = @userId ORDER BY c.Title",
                    Mappers.Course, ("@userId", userId));
                foreach (Course c in courses)
                {
                    model.InstructorCourses.Add(new CourseStatRow
                    {
                        Course = c,
                        Learners = await _db.CountAsync("SELECT COUNT(*) FROM Enrollments WHERE CourseId = @id", ("@id", c.CourseId)),
                        Quizzes = await _db.CountAsync("SELECT COUNT(*) FROM Quizzes WHERE CourseId = @id", ("@id", c.CourseId))
                    });
                }
                model.PendingGrading = await _db.CountAsync(
                    @"SELECT COUNT(*) FROM Attempts a
                      JOIN Quizzes q ON q.QuizId = a.QuizId JOIN Courses c ON c.CourseId = q.CourseId
                      WHERE c.InstructorId = @userId AND a.SubmittedAt IS NOT NULL AND a.IsFullyGraded = 0", ("@userId", userId));
                model.RecentAttempts = await _db.ListAsync(
                    Mappers.AttemptSql + "WHERE c.InstructorId = @userId AND a.SubmittedAt IS NOT NULL ORDER BY a.SubmittedAt DESC LIMIT 5",
                    Mappers.Attempt, ("@userId", userId));
            }
            else if (User.IsInRole("Administrator"))
            {
                model.UsersCount = await _db.CountAsync("SELECT COUNT(*) FROM Users");
                model.CoursesCount = await _db.CountAsync("SELECT COUNT(*) FROM Courses");
                model.QuizzesCount = await _db.CountAsync("SELECT COUNT(*) FROM Quizzes");
                model.CategoriesCount = await _db.CountAsync("SELECT COUNT(*) FROM Categories");
            }
            return View(model);
        }

        public IActionResult Error()
        {
            return View();
        }
    }
}
