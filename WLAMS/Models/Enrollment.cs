namespace WLAMS.Models
{
    public class Enrollment
    {
        public int EnrollmentId { get; set; }
        public int CourseId { get; set; }
        public int LearnerId { get; set; }
        public DateTime EnrolledAt { get; set; }
        public int? LastLessonId { get; set; }
    }
}
