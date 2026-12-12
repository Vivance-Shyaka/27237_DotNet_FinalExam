using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;

        public HomeController(AppDbContext db)
        {
            _db = db;
        }

        // Not logged in: project name and introduction.
        // Logged in: the dashboard with the main information of the user's role (FR-7.4).
        public async Task<IActionResult> Index()
        {
            DashboardViewModel model = new DashboardViewModel();

            if (User.Identity.IsAuthenticated)
            {
                int userId = User.GetUserId();

                if (User.IsInRole("Learner"))
                {
                    // courses and progress
                    model.MyCourses = await EnrollmentsController.BuildRows(_db, userId);
                    model.RecentAttempts = await _db.Attempts.Include(a => a.Quiz)
                        .Where(a => a.LearnerId == userId && a.SubmittedAt != null)
                        .OrderByDescending(a => a.SubmittedAt).Take(5).ToListAsync();
                }
                else if (User.IsInRole("Instructor"))
                {
                    // learners and results
                    List<Course> courses = await _db.Courses.Where(c => c.InstructorId == userId).OrderBy(c => c.Title).ToListAsync();
                    foreach (Course c in courses)
                    {
                        model.InstructorCourses.Add(new CourseStatRow
                        {
                            Course = c,
                            Learners = await _db.Enrollments.CountAsync(e => e.CourseId == c.CourseId),
                            Quizzes = await _db.Quizzes.CountAsync(q => q.CourseId == c.CourseId)
                        });
                    }
                    model.PendingGrading = await _db.Attempts.CountAsync(a => a.Quiz.Course.InstructorId == userId
                                                                             && a.SubmittedAt != null && !a.IsFullyGraded);
                    model.RecentAttempts = await _db.Attempts.Include(a => a.Quiz).Include(a => a.Learner)
                        .Where(a => a.Quiz.Course.InstructorId == userId && a.SubmittedAt != null)
                        .OrderByDescending(a => a.SubmittedAt).Take(5).ToListAsync();
                }
                else if (User.IsInRole("Administrator"))
                {
                    model.UsersCount = await _db.Users.CountAsync();
                    model.CoursesCount = await _db.Courses.CountAsync();
                    model.QuizzesCount = await _db.Quizzes.CountAsync();
                    model.CategoriesCount = await _db.Categories.CountAsync();
                }
            }
            return View(model);
        }

        public IActionResult Error()
        {
            return View();
        }
    }
}
