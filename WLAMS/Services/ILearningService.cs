using WLAMS.Models;

namespace WLAMS.Services
{
    public interface ILearningService
    {
        Task<(int done, int total, int percent)> GetProgressAsync(int enrollmentId, int courseId);
        Task<List<Module>> LoadModulesAsync(int courseId);
        Task<List<CourseProgressRow>> GetMyCoursesAsync(int learnerId);
    }
}
