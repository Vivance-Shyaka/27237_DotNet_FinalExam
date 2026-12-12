namespace WLAMS.Models
{
    public class Attempt
    {
        public int AttemptId { get; set; }
        public int QuizId { get; set; }
        public string QuizTitle { get; set; }
        public int CourseId { get; set; }
        public string CourseTitle { get; set; }
        public int LearnerId { get; set; }
        public string LearnerName { get; set; }
        public string LearnerEmail { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public int? Score { get; set; }
        public bool? Passed { get; set; }
        public bool IsFullyGraded { get; set; }
    }
}
