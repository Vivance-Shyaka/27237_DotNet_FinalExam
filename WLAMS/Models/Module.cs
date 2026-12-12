using System.ComponentModel.DataAnnotations;

namespace WLAMS.Models
{
    public class Module
    {
        public int ModuleId { get; set; }
        public int CourseId { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(150)]
        public string Title { get; set; }

        [Range(1, 1000, ErrorMessage = "Order must be between 1 and 1000")]
        [Display(Name = "Order")]
        public int SortOrder { get; set; } = 1;

        public List<Lesson> Lessons { get; set; } = new List<Lesson>();
    }
}
