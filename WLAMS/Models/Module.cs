using System.ComponentModel.DataAnnotations;

namespace WLAMS.Models
{
    // Table Modules: a course is split into modules (FR-2.2)
    public class Module
    {
        public int ModuleId { get; set; }

        public int CourseId { get; set; }
        public Course Course { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(150)]
        public string Title { get; set; }

        [Range(1, 1000, ErrorMessage = "Order must be between 1 and 1000")]
        [Display(Name = "Order")]
        public int SortOrder { get; set; } = 1;

        public ICollection<Lesson> Lessons { get; set; }
    }
}
