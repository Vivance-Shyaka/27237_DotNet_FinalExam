namespace WLAMS.Models
{
    // Table Answers: the learner's answer to one question
    public class Answer
    {
        public int AnswerId { get; set; }

        public int AttemptId { get; set; }
        public Attempt Attempt { get; set; }

        public int QuestionId { get; set; }
        public Question Question { get; set; }

        public string AnswerText { get; set; }

        public int? MarksAwarded { get; set; }       // null = short answer not graded yet
    }
}
