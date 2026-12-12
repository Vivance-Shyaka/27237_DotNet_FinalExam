using System.ComponentModel.DataAnnotations;

namespace WLAMS.Models
{
    public class Quiz
    {
        public int QuizId { get; set; }
        public int CourseId { get; set; }
        public string CourseTitle { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(150)]
        public string Title { get; set; }

        [Range(1, 300, ErrorMessage = "Time limit must be between 1 and 300 minutes")]
        [Display(Name = "Time limit (minutes, empty = no limit)")]
        public int? TimeLimitMinutes { get; set; }

        [Range(0, 1000, ErrorMessage = "Passing mark must be 0 or more")]
        [Display(Name = "Passing mark")]
        public int PassingMark { get; set; }

        [Range(1, 20, ErrorMessage = "Attempts must be between 1 and 20")]
        [Display(Name = "Number of attempts")]
        public int MaxAttempts { get; set; } = 1;

        public bool IsPublished { get; set; }

        public List<Question> Questions { get; set; } = new List<Question>();
    }
}
