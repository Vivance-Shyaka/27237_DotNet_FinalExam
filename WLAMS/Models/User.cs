using System.ComponentModel.DataAnnotations;

namespace WLAMS.Models
{
    // Table Users: everybody who can log in
    public class User
    {
        public int UserId { get; set; }

        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email address")]
        [StringLength(100)]
        public string Email { get; set; }

        public string PasswordHash { get; set; }

        [Display(Name = "Role")]
        public int RoleId { get; set; }
        public Role Role { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
