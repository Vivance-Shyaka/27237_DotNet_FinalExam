namespace WLAMS.Models
{
    // Table Enrollments: a learner joined a course (FR-3.3)
    public class Enrollment
    {
        public int EnrollmentId { get; set; }

        public int CourseId { get; set; }
        public Course Course { get; set; }

        public int LearnerId { get; set; }
        public User Learner { get; set; }

        public DateTime EnrolledAt { get; set; } = DateTime.Now;

        // The last lesson the learner opened (FR-4.4)
        public int? LastLessonId { get; set; }

        public ICollection<LessonProgress> Progress { get; set; }
    }
}
