using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WLAMS.Data;
using WLAMS.Models;
using WLAMS.Services;

namespace WLAMS.Controllers
{
    [Authorize]
    public class CoursesController : Controller
    {
        private readonly Db _db;
        private readonly ILearningService _learning;

        public CoursesController(Db db, ILearningService learning)
        {
            _db = db;
            _learning = learning;
        }

        private async Task LoadCategories(int? selected = null)
        {
            var categories = await _db.ListAsync(
                "SELECT CategoryId, CategoryName, Description FROM Categories ORDER BY CategoryName", Mappers.Category);
            ViewBag.Categories = new SelectList(categories, "CategoryId", "CategoryName", selected);
        }

        private Task<Course> Find(int id)
        {
            return _db.FirstAsync(Mappers.CourseSql + "WHERE c.CourseId = @id", Mappers.Course, ("@id", id));
        }

        private bool CanManage(Course course)
        {
            return User.IsInRole("Administrator") || course.InstructorId == User.GetUserId();
        }

        public async Task<IActionResult> Index(string search, int? categoryId)
        {
            var conditions = new List<string>();
            var args = new List<(string, object)>();

            if (User.IsInRole("Instructor"))
            {
                conditions.Add("c.InstructorId = @userId");
                args.Add(("@userId", User.GetUserId()));
            }
            else if (User.IsInRole("Learner"))
            {
                conditions.Add("c.IsPublished = 1");
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                conditions.Add("(c.Title LIKE @search OR c.Description LIKE @search)");
                args.Add(("@search", "%" + search.Trim() + "%"));
            }
            if (categoryId.HasValue && categoryId.Value > 0)
            {
                conditions.Add("c.CategoryId = @categoryId");
                args.Add(("@categoryId", categoryId.Value));
            }

            string sql = Mappers.CourseSql;
            if (conditions.Count > 0) sql += "WHERE " + string.Join(" AND ", conditions) + " ";
            sql += "ORDER BY c.Title";

            if (User.IsInRole("Learner"))
            {
                ViewBag.EnrolledIds = await _db.ListAsync("SELECT CourseId FROM Enrollments WHERE LearnerId = @userId",
                    r => r.GetInt32("CourseId"), ("@userId", User.GetUserId()));
            }

            await LoadCategories(categoryId);
            ViewBag.Search = search;
            return View(await _db.ListAsync(sql, Mappers.Course, args.ToArray()));
        }

        public async Task<IActionResult> Details(int id)
        {
            Course course = await Find(id);
            if (course == null) return NotFound();

            int userId = User.GetUserId();
            if (User.IsInRole("Learner") && !course.IsPublished) return NotFound();
            if (User.IsInRole("Instructor") && course.InstructorId != userId) return Forbid();

            string quizSql = Mappers.QuizSql + "WHERE q.CourseId = @id ";
            if (User.IsInRole("Learner")) quizSql += "AND q.IsPublished = 1 ";
            quizSql += "ORDER BY q.Title";

            var model = new CourseDetailsViewModel
            {
                Course = course,
                Modules = await _learning.LoadModulesAsync(id),
                Quizzes = await _db.ListAsync(quizSql, Mappers.Quiz, ("@id", id)),
                EnrolledCount = await _db.CountAsync("SELECT COUNT(*) FROM Enrollments WHERE CourseId = @id", ("@id", id))
            };

            if (User.IsInRole("Learner"))
            {
                model.IsEnrolled = await _db.CountAsync(
                    "SELECT COUNT(*) FROM Enrollments WHERE CourseId = @id AND LearnerId = @userId",
                    ("@id", id), ("@userId", userId)) > 0;
            }
            return View(model);
        }

        [Authorize(Roles = "Instructor")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategories();
            return View(new Course());
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        public async Task<IActionResult> Create([Bind("Title,Description,CategoryId")] Course course)
        {
            await CheckCategory(course);
            if (!ModelState.IsValid)
            {
                await LoadCategories(course.CategoryId);
                return View(course);
            }

            int id = await _db.InsertAsync(
                @"INSERT INTO Courses (Title, Description, CategoryId, InstructorId, IsPublished)
                  VALUES (@title, @description, @categoryId, @instructorId, 0)",
                ("@title", course.Title.Trim()), ("@description", course.Description),
                ("@categoryId", course.CategoryId), ("@instructorId", User.GetUserId()));

            TempData["Success"] = "Course created. Add modules and lessons, then publish it.";
            return RedirectToAction("Details", new { id });
        }

        private async Task CheckCategory(Course course)
        {
            int found = await _db.CountAsync("SELECT COUNT(*) FROM Categories WHERE CategoryId = @id", ("@id", course.CategoryId));
            if (found == 0) ModelState.AddModelError("CategoryId", "Please select a valid category");
        }

        [Authorize(Roles = "Instructor")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Course course = await Find(id);
            if (course == null) return NotFound();
            if (course.InstructorId != User.GetUserId()) return Forbid();

            await LoadCategories(course.CategoryId);
            return View(course);
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("CourseId,Title,Description,CategoryId")] Course model)
        {
            if (id != model.CourseId) return NotFound();
            Course course = await Find(id);
            if (course == null) return NotFound();
            if (course.InstructorId != User.GetUserId()) return Forbid();

            await CheckCategory(model);
            if (!ModelState.IsValid)
            {
                await LoadCategories(model.CategoryId);
                return View(model);
            }

            await _db.ExecuteAsync(
                "UPDATE Courses SET Title = @title, Description = @description, CategoryId = @categoryId WHERE CourseId = @id",
                ("@title", model.Title.Trim()), ("@description", model.Description),
                ("@categoryId", model.CategoryId), ("@id", id));

            TempData["Success"] = "Course updated.";
            return RedirectToAction("Details", new { id });
        }

        [Authorize(Roles = "Instructor,Administrator")]
        [HttpPost]
        public async Task<IActionResult> TogglePublish(int id)
        {
            Course course = await Find(id);
            if (course == null) return NotFound();
            if (!CanManage(course)) return Forbid();

            await _db.ExecuteAsync("UPDATE Courses SET IsPublished = 1 - IsPublished WHERE CourseId = @id", ("@id", id));
            TempData["Success"] = course.IsPublished ? "Course unpublished." : "Course published.";
            return RedirectToAction("Details", new { id });
        }

        [Authorize(Roles = "Instructor,Administrator")]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            Course course = await Find(id);
            if (course == null) return NotFound();
            if (!CanManage(course)) return Forbid();
            return View(course);
        }

        [Authorize(Roles = "Instructor,Administrator")]
        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Course course = await Find(id);
            if (course == null) return NotFound();
            if (!CanManage(course)) return Forbid();

            // Modules, lessons, quizzes and enrolments are removed by ON DELETE CASCADE
            await _db.ExecuteAsync("DELETE FROM Courses WHERE CourseId = @id", ("@id", id));
            TempData["Success"] = "Course deleted.";
            return RedirectToAction("Index");
        }

        [Authorize(Roles = "Instructor,Administrator")]
        public async Task<IActionResult> Learners(int id)
        {
            Course course = await Find(id);
            if (course == null) return NotFound();
            if (!CanManage(course)) return Forbid();

            var rows = await _db.ListAsync(
                @"SELECT e.EnrollmentId, u.FullName, u.Email, e.EnrolledAt
                  FROM Enrollments e JOIN Users u ON u.UserId = e.LearnerId
                  WHERE e.CourseId = @id ORDER BY u.FullName",
                r => new LearnerProgressRow
                {
                    EnrollmentId = r.GetInt32("EnrollmentId"),
                    LearnerName = r.GetString("FullName"),
                    LearnerEmail = r.GetString("Email"),
                    EnrolledAt = r.GetDateTime("EnrolledAt")
                }, ("@id", id));

            foreach (var row in rows)
            {
                var p = await _learning.GetProgressAsync(row.EnrollmentId, id);
                row.Done = p.done;
                row.Total = p.total;
                row.Percent = p.percent;
            }

            ViewBag.Course = course;
            return View(rows);
        }
    }
}
