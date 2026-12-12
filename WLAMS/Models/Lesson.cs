using System.ComponentModel.DataAnnotations;

namespace WLAMS.Models
{
    // Table Lessons: text, video or document (FR-2.2)
    public class Lesson
    {
        public int LessonId { get; set; }

        public int ModuleId { get; set; }
        public Module Module { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(150)]
        public string Title { get; set; }

        [Required(ErrorMessage = "Choose a lesson type")]
        [RegularExpression("Text|Video|Document", ErrorMessage = "Type must be Text, Video or Document")]
        [Display(Name = "Type")]
        public string LessonType { get; set; } = "Text";

        [Required(ErrorMessage = "Content is required (the text, or the link of the video / document)")]
        public string Content { get; set; }

        [Range(1, 1000, ErrorMessage = "Order must be between 1 and 1000")]
        [Display(Name = "Order")]
        public int SortOrder { get; set; } = 1;
    }
}
