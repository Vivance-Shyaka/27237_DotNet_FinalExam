using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using WLAMS.Models;

namespace WLAMS.Data
{
    public static class Helpers
    {
        // Same result as SHA2('text', 256) in the SQL script
        public static string Hash(string password)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLower();
        }

        public static int GetUserId(this ClaimsPrincipal user)
        {
            return int.Parse(user.FindFirst(ClaimTypes.NameIdentifier).Value);
        }

        public static async Task<(int done, int total, int percent)> GetProgress(Db db, int enrollmentId, int courseId)
        {
            int total = await db.CountAsync(
                @"SELECT COUNT(*) FROM Lessons l JOIN Modules m ON m.ModuleId = l.ModuleId
                  WHERE m.CourseId = @courseId", ("@courseId", courseId));
            int done = await db.CountAsync(
                "SELECT COUNT(*) FROM LessonProgress WHERE EnrollmentId = @enrollmentId", ("@enrollmentId", enrollmentId));
            int percent = total == 0 ? 0 : (int)Math.Round(done * 100.0 / total);
            return (done, total, percent);
        }

        // Modules of a course, each one with its lessons, in order
        public static async Task<List<Module>> LoadModules(Db db, int courseId)
        {
            List<Module> modules = await db.ListAsync(
                "SELECT ModuleId, CourseId, Title, SortOrder FROM Modules WHERE CourseId = @courseId ORDER BY SortOrder, ModuleId",
                Mappers.Module, ("@courseId", courseId));

            List<Lesson> lessons = await db.ListAsync(
                @"SELECT l.LessonId, l.ModuleId, l.Title, l.LessonType, l.Content, l.SortOrder
                  FROM Lessons l JOIN Modules m ON m.ModuleId = l.ModuleId
                  WHERE m.CourseId = @courseId ORDER BY l.SortOrder, l.LessonId",
                Mappers.Lesson, ("@courseId", courseId));

            foreach (Module module in modules)
                module.Lessons = lessons.Where(l => l.ModuleId == module.ModuleId).ToList();
            return modules;
        }

        // Courses of a learner with the progress of each one
        public static async Task<List<CourseProgressRow>> GetMyCourses(Db db, int learnerId)
        {
            List<Enrollment> enrollments = await db.ListAsync(
                @"SELECT e.EnrollmentId, e.CourseId, e.LearnerId, e.EnrolledAt, e.LastLessonId
                  FROM Enrollments e JOIN Courses c ON c.CourseId = e.CourseId
                  WHERE e.LearnerId = @learnerId ORDER BY c.Title",
                Mappers.Enrollment, ("@learnerId", learnerId));

            var rows = new List<CourseProgressRow>();
            foreach (Enrollment e in enrollments)
            {
                Course course = await db.FirstAsync(Mappers.CourseSql + "WHERE c.CourseId = @courseId",
                    Mappers.Course, ("@courseId", e.CourseId));
                var p = await GetProgress(db, e.EnrollmentId, e.CourseId);

                int? lessonId = e.LastLessonId;
                if (lessonId == null)
                {
                    List<int> first = await db.ListAsync(
                        @"SELECT l.LessonId FROM Lessons l JOIN Modules m ON m.ModuleId = l.ModuleId
                          WHERE m.CourseId = @courseId ORDER BY m.SortOrder, l.SortOrder LIMIT 1",
                        r => r.GetInt32("LessonId"), ("@courseId", e.CourseId));
                    lessonId = first.Count > 0 ? first[0] : null;
                }

                rows.Add(new CourseProgressRow
                {
                    Enrollment = e, Course = course,
                    Done = p.done, Total = p.total, Percent = p.percent,
                    ContinueLessonId = lessonId
                });
            }
            return rows;
        }
    }
}
