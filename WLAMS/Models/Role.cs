using System.ComponentModel.DataAnnotations;

namespace WLAMS.Models
{
    // Table Roles: Learner, Instructor, Administrator
    public class Role
    {
        public int RoleId { get; set; }

        [Required, StringLength(30)]
        public string RoleName { get; set; }

        public ICollection<User> Users { get; set; }
    }
}
