using System.ComponentModel.DataAnnotations;

namespace WLAMS.Models
{
    // Table Questions: MultipleChoice, TrueFalse or ShortAnswer (FR-5.2, FR-5.3)
    public class Question
    {
        public int QuestionId { get; set; }

        public int QuizId { get; set; }
        public Quiz Quiz { get; set; }

        [Required(ErrorMessage = "Question text is required")]
        [StringLength(500)]
        [Display(Name = "Question")]
        public string QuestionText { get; set; }

        [Required]
        [RegularExpression("MultipleChoice|TrueFalse|ShortAnswer")]
        [Display(Name = "Type")]
        public string QuestionType { get; set; } = "MultipleChoice";

        [StringLength(200)]
        [Display(Name = "Option A")]
        public string OptionA { get; set; }

        [StringLength(200)]
        [Display(Name = "Option B")]
        public string OptionB { get; set; }

        [StringLength(200)]
        [Display(Name = "Option C")]
        public string OptionC { get; set; }

        [StringLength(200)]
        [Display(Name = "Option D")]
        public string OptionD { get; set; }

        // A/B/C/D for multiple choice, True/False for true-false, empty for short answer
        [StringLength(200)]
        [Display(Name = "Correct answer")]
        public string CorrectAnswer { get; set; }

        [Range(1, 100, ErrorMessage = "Marks must be between 1 and 100")]
        public int Marks { get; set; } = 1;
    }
}
