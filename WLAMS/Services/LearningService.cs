using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Services
{
    public class LearningService : ILearningService
    {
        private readonly Db _db;

        public LearningService(Db db)
        {
            _db = db;
        }

        public async Task<(int done, int total, int percent)> GetProgressAsync(int enrollmentId, int courseId)
        {
            int total = await _db.CountAsync(
                @"SELECT COUNT(*) FROM Lessons l JOIN Modules m ON m.ModuleId = l.ModuleId
                  WHERE m.CourseId = @courseId", ("@courseId", courseId));
            int done = await _db.CountAsync(
                "SELECT COUNT(*) FROM LessonProgress WHERE EnrollmentId = @enrollmentId", ("@enrollmentId", enrollmentId));
            int percent = total == 0 ? 0 : (int)Math.Round(done * 100.0 / total);
            return (done, total, percent);
        }

        public async Task<List<Module>> LoadModulesAsync(int courseId)
        {
            List<Module> modules = await _db.ListAsync(
                "SELECT ModuleId, CourseId, Title, SortOrder FROM Modules WHERE CourseId = @courseId ORDER BY SortOrder, ModuleId",
                Mappers.Module, ("@courseId", courseId));
            List<Lesson> lessons = await _db.ListAsync(
                @"SELECT l.LessonId, l.ModuleId, l.Title, l.LessonType, l.Content, l.SortOrder
                  FROM Lessons l JOIN Modules m ON m.ModuleId = l.ModuleId
                  WHERE m.CourseId = @courseId ORDER BY l.SortOrder, l.LessonId",
                Mappers.Lesson, ("@courseId", courseId));

            foreach (Module module in modules)
                module.Lessons = lessons.Where(l => l.ModuleId == module.ModuleId).ToList();
            return modules;
        }

        public async Task<List<CourseProgressRow>> GetMyCoursesAsync(int learnerId)
        {
            List<Enrollment> enrollments = await _db.ListAsync(
                @"SELECT e.EnrollmentId, e.CourseId, e.LearnerId, e.EnrolledAt, e.LastLessonId
                  FROM Enrollments e JOIN Courses c ON c.CourseId = e.CourseId
                  WHERE e.LearnerId = @learnerId ORDER BY c.Title",
                Mappers.Enrollment, ("@learnerId", learnerId));
            var rows = new List<CourseProgressRow>();
            foreach (Enrollment enrollment in enrollments)
            {
                Course course = await _db.FirstAsync(Mappers.CourseSql + "WHERE c.CourseId = @courseId",
                    Mappers.Course, ("@courseId", enrollment.CourseId));
                var progress = await GetProgressAsync(enrollment.EnrollmentId, enrollment.CourseId);
                int? lessonId = enrollment.LastLessonId;
                if (lessonId == null)
                {
                    List<int> first = await _db.ListAsync(
                        @"SELECT l.LessonId FROM Lessons l JOIN Modules m ON m.ModuleId = l.ModuleId
                          WHERE m.CourseId = @courseId ORDER BY m.SortOrder, l.SortOrder LIMIT 1",
                        r => r.GetInt32("LessonId"), ("@courseId", enrollment.CourseId));
                    lessonId = first.Count > 0 ? first[0] : null;
                }
                rows.Add(new CourseProgressRow
                {
                    Enrollment = enrollment, Course = course, Done = progress.done,
                    Total = progress.total, Percent = progress.percent, ContinueLessonId = lessonId
                });
            }
            return rows;
        }
    }
}
