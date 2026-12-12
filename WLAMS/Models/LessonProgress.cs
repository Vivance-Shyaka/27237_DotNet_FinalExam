using System.ComponentModel.DataAnnotations;

namespace WLAMS.Models
{
    // Table LessonProgress: one row = one lesson marked complete (FR-4.2)
    public class LessonProgress
    {
        [Key]
        public int ProgressId { get; set; }

        public int EnrollmentId { get; set; }
        public Enrollment Enrollment { get; set; }

        public int LessonId { get; set; }
        public Lesson Lesson { get; set; }

        public DateTime CompletedAt { get; set; } = DateTime.Now;
    }
}
