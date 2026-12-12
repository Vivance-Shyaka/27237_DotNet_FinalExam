namespace WLAMS.Models
{
    public class Answer
    {
        public int AnswerId { get; set; }
        public int AttemptId { get; set; }
        public int QuestionId { get; set; }
        public string AnswerText { get; set; }
        public int? MarksAwarded { get; set; }
    }
}
