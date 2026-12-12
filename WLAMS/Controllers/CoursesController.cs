using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    // FR-2.x course management (Instructor), FR-3.1 / FR-3.2 browse + details (Learner),
    // FR-8.4 the Administrator can unpublish or remove any course
    [Authorize]
    public class CoursesController : Controller
    {
        private readonly AppDbContext _db;

        public CoursesController(AppDbContext db)
        {
            _db = db;
        }

        private async Task LoadCategories(int? selected = null)
        {
            List<Category> list = await _db.Categories.OrderBy(c => c.CategoryName).ToListAsync();
            ViewBag.Categories = new SelectList(list, "CategoryId", "CategoryName", selected);
        }

        // The Administrator may manage any course, an Instructor only his own courses
        private bool CanManage(Course course)
        {
            return User.IsInRole("Administrator") || course.InstructorId == User.GetUserId();
        }

        // LIST. Learner: published courses (with search). Instructor: own courses. Administrator: all courses.
        public async Task<IActionResult> Index(string search, int? categoryId)
        {
            IQueryable<Course> query = _db.Courses.Include(c => c.Category).Include(c => c.Instructor);

            if (User.IsInRole("Instructor"))
                query = query.Where(c => c.InstructorId == User.GetUserId());
            else if (User.IsInRole("Learner"))
                query = query.Where(c => c.IsPublished);

            // FR-3.1 search by title or description, and filter by category
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(c => c.Title.Contains(search) || c.Description.Contains(search));
            if (categoryId.HasValue && categoryId.Value > 0)
                query = query.Where(c => c.CategoryId == categoryId.Value);

            await LoadCategories(categoryId);
            ViewBag.Search = search;

            // Courses the learner is already enrolled in (to show "Enrolled" instead of "Enrol")
            if (User.IsInRole("Learner"))
            {
                int userId = User.GetUserId();
                ViewBag.EnrolledIds = await _db.Enrollments.Where(e => e.LearnerId == userId)
                                               .Select(e => e.CourseId).ToListAsync();
            }

            List<Course> courses = await query.OrderBy(c => c.Title).ToListAsync();
            return View(courses);
        }

        // DETAILS: course with its modules and lessons (FR-3.2)
        public async Task<IActionResult> Details(int id)
        {
            Course course = await _db.Courses
                .Include(c => c.Category)
                .Include(c => c.Instructor)
                .Include(c => c.Modules).ThenInclude(m => m.Lessons)
                .FirstOrDefaultAsync(c => c.CourseId == id);
            if (course == null) return NotFound();

            int userId = User.GetUserId();

            // Each role may only see what it is allowed to see (NFR-3)
            if (User.IsInRole("Learner") && !course.IsPublished) return NotFound();
            if (User.IsInRole("Instructor") && course.InstructorId != userId) return Forbid();

            if (User.IsInRole("Learner"))
                ViewBag.IsEnrolled = await _db.Enrollments.AnyAsync(e => e.CourseId == id && e.LearnerId == userId);

            IQueryable<Quiz> quizzes = _db.Quizzes.Where(q => q.CourseId == id);
            if (User.IsInRole("Learner")) quizzes = quizzes.Where(q => q.IsPublished);
            ViewBag.Quizzes = await quizzes.OrderBy(q => q.Title).ToListAsync();
            ViewBag.EnrolledCount = await _db.Enrollments.CountAsync(e => e.CourseId == id);

            return View(course);
        }

        // CREATE (Instructor only) FR-2.1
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
            if (!ModelState.IsValid)
            {
                await LoadCategories(course.CategoryId);
                return View(course);
            }

            course.Title = course.Title.Trim();
            course.InstructorId = User.GetUserId();
            course.IsPublished = false;          // a new course starts as a draft
            course.CreatedAt = DateTime.Now;
            _db.Courses.Add(course);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Course created. Add modules and lessons, then publish it.";
            return RedirectToAction("Details", new { id = course.CourseId });
        }

        // UPDATE (Instructor, own course)
        [Authorize(Roles = "Instructor")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Course course = await _db.Courses.FindAsync(id);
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
            Course course = await _db.Courses.FindAsync(id);
            if (course == null) return NotFound();
            if (course.InstructorId != User.GetUserId()) return Forbid();

            if (!ModelState.IsValid)
            {
                await LoadCategories(model.CategoryId);
                return View(model);
            }

            course.Title = model.Title.Trim();
            course.Description = model.Description;
            course.CategoryId = model.CategoryId;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Course updated.";
            return RedirectToAction("Details", new { id });
        }

        // PUBLISH / UNPUBLISH: Instructor (own course) FR-2.4, Administrator (any course) FR-8.4
        [Authorize(Roles = "Instructor,Administrator")]
        [HttpPost]
        public async Task<IActionResult> TogglePublish(int id)
        {
            Course course = await _db.Courses.FindAsync(id);
            if (course == null) return NotFound();
            if (!CanManage(course)) return Forbid();

            course.IsPublished = !course.IsPublished;
            await _db.SaveChangesAsync();

            TempData["Success"] = course.IsPublished ? "Course published." : "Course unpublished.";
            return RedirectToAction("Details", new { id });
        }

        // DELETE (Instructor own course, or Administrator any course)
        [Authorize(Roles = "Instructor,Administrator")]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            Course course = await _db.Courses.Include(c => c.Category).FirstOrDefaultAsync(c => c.CourseId == id);
            if (course == null) return NotFound();
            if (!CanManage(course)) return Forbid();
            return View(course);
        }

        [Authorize(Roles = "Instructor,Administrator")]
        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Course course = await _db.Courses.FindAsync(id);
            if (course == null) return NotFound();
            if (!CanManage(course)) return Forbid();

            // The database deletes the modules, lessons, quizzes and enrolments of the course too (ON DELETE CASCADE)
            _db.Courses.Remove(course);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Course deleted.";
            return RedirectToAction("Index");
        }

        // FR-2.5: learners enrolled in the course
        [Authorize(Roles = "Instructor,Administrator")]
        public async Task<IActionResult> Learners(int id)
        {
            Course course = await _db.Courses.FindAsync(id);
            if (course == null) return NotFound();
            if (!CanManage(course)) return Forbid();

            List<Enrollment> enrollments = await _db.Enrollments.Include(e => e.Learner)
                .Where(e => e.CourseId == id).OrderBy(e => e.Learner.FullName).ToListAsync();

            List<CourseProgressRow> rows = new List<CourseProgressRow>();
            foreach (Enrollment e in enrollments)
            {
                var p = await Helpers.GetProgress(_db, e.EnrollmentId, id);
                rows.Add(new CourseProgressRow { Enrollment = e, Course = course, Done = p.done, Total = p.total, Percent = p.percent });
            }

            ViewBag.Course = course;
            return View(rows);
        }
    }
}
