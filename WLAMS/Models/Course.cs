using System.ComponentModel.DataAnnotations;

namespace WLAMS.Models
{
    // Table Courses (FR-2.1, FR-2.4)
    public class Course
    {
        public int CourseId { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(150)]
        public string Title { get; set; }

        [Required(ErrorMessage = "Description is required")]
        [StringLength(1000)]
        public string Description { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a category")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }
        public Category Category { get; set; }

        public int InstructorId { get; set; }
        public User Instructor { get; set; }

        [Display(Name = "Published")]
        public bool IsPublished { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ICollection<Module> Modules { get; set; }
        public ICollection<Enrollment> Enrollments { get; set; }
        public ICollection<Quiz> Quizzes { get; set; }
    }
}
