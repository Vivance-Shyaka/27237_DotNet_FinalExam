namespace WLAMS.Models
{
    // Table Attempts: one time a learner takes a quiz (FR-6.x)
    public class Attempt
    {
        public int AttemptId { get; set; }

        public int QuizId { get; set; }
        public Quiz Quiz { get; set; }

        public int LearnerId { get; set; }
        public User Learner { get; set; }

        public DateTime StartedAt { get; set; } = DateTime.Now;
        public DateTime? SubmittedAt { get; set; }   // null = not submitted yet

        public int? Score { get; set; }
        public bool? Passed { get; set; }
        public bool IsFullyGraded { get; set; }      // false while short answers wait for the instructor

        public ICollection<Answer> Answers { get; set; }
    }
}
