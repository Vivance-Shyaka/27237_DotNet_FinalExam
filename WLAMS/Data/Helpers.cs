using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace WLAMS.Data
{
    // Small helper methods used by several controllers
    public static class Helpers
    {
        // NFR-2: passwords are stored as a SHA-256 hash (64 hex letters), never as plain text.
        // The SQL file used SHA2('Pass@123',256), which gives exactly the same text.
        public static string Hash(string password)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLower();
        }

        // Reads the id of the logged-in user from the login cookie
        public static int GetUserId(this ClaimsPrincipal user)
        {
            return int.Parse(user.FindFirst(ClaimTypes.NameIdentifier).Value);
        }

        // FR-4.3: progress = completed lessons / all lessons of the course x 100
        public static async Task<(int done, int total, int percent)> GetProgress(AppDbContext db, int enrollmentId, int courseId)
        {
            int total = await db.Lessons.CountAsync(l => l.Module.CourseId == courseId);
            int done = await db.LessonProgress.CountAsync(p => p.EnrollmentId == enrollmentId);
            int percent = total == 0 ? 0 : (int)Math.Round(done * 100.0 / total);
            return (done, total, percent);
        }
    }
}
