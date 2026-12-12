using System.ComponentModel.DataAnnotations;

namespace WLAMS.Models
{
    // Table Categories: managed by the Administrator (FR-8.3)
    public class Category
    {
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Category name is required")]
        [StringLength(80)]
        [Display(Name = "Category name")]
        public string CategoryName { get; set; }

        [StringLength(300)]
        public string Description { get; set; }
    }
}
