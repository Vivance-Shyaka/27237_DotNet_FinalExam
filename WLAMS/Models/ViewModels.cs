using System.ComponentModel.DataAnnotations;

namespace WLAMS.Models
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters")]
        [RegularExpression(@"^[\p{L}][\p{L}\s.'-]*$", ErrorMessage = "Full name can contain letters, spaces, apostrophes, periods, and hyphens only")]
        [Display(Name = "Full name")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email address")]
        [StringLength(100)]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [StringLength(50, MinimumLength = 6, ErrorMessage = "Password must have 6 to 50 characters")]
        [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Password must contain at least one letter and one number")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Required(ErrorMessage = "Please confirm the password")]
        [Compare("Password", ErrorMessage = "The two passwords do not match")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; }
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email address")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        public string Password { get; set; }
    }

    public class ProfileViewModel
    {
        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters")]
        [RegularExpression(@"^[\p{L}][\p{L}\s.'-]*$", ErrorMessage = "Full name can contain letters, spaces, apostrophes, periods, and hyphens only")]
        [Display(Name = "Full name")]
        public string FullName { get; set; }

        public string Email { get; set; }
        public string RoleName { get; set; }

        [StringLength(50, MinimumLength = 6, ErrorMessage = "Password must have 6 to 50 characters")]
        [RegularExpression(@"^$|^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Password must contain at least one letter and one number")]
        [DataType(DataType.Password)]
        [Display(Name = "New password (leave empty to keep the current one)")]
        public string NewPassword { get; set; }

        [Compare("NewPassword", ErrorMessage = "The two passwords do not match")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm new password")]
        public string ConfirmNewPassword { get; set; }
    }

    public class UserFormViewModel
    {
        public int UserId { get; set; }

        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters")]
        [RegularExpression(@"^[\p{L}][\p{L}\s.'-]*$", ErrorMessage = "Full name can contain letters, spaces, apostrophes, periods, and hyphens only")]
        [Display(Name = "Full name")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email address")]
        [StringLength(100)]
        public string Email { get; set; }

        [StringLength(50, MinimumLength = 6, ErrorMessage = "Password must have 6 to 50 characters")]
        [RegularExpression(@"^$|^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Password must contain at least one letter and one number")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid role")]
        [Display(Name = "Role")]
        public int RoleId { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }

    public class CourseProgressRow
    {
        public Enrollment Enrollment { get; set; }
        public Course Course { get; set; }
        public int Done { get; set; }
        public int Total { get; set; }
        public int Percent { get; set; }
        public int? ContinueLessonId { get; set; }
    }

    public class LearnerProgressRow
    {
        public int EnrollmentId { get; set; }
        public string LearnerName { get; set; }
        public string LearnerEmail { get; set; }
        public DateTime EnrolledAt { get; set; }
        public int Done { get; set; }
        public int Total { get; set; }
        public int Percent { get; set; }
    }

    public class CourseStatRow
    {
        public Course Course { get; set; }
        public int Learners { get; set; }
        public int Quizzes { get; set; }
    }

    public class DashboardViewModel
    {
        public List<CourseProgressRow> MyCourses { get; set; } = new();
        public List<Attempt> RecentAttempts { get; set; } = new();
        public List<CourseStatRow> InstructorCourses { get; set; } = new();
        public int PendingGrading { get; set; }
        public int UsersCount { get; set; }
        public int CoursesCount { get; set; }
        public int QuizzesCount { get; set; }
        public int CategoriesCount { get; set; }
    }

    public class CourseDetailsViewModel
    {
        public Course Course { get; set; }
        public List<Module> Modules { get; set; } = new();
        public List<Quiz> Quizzes { get; set; } = new();
        public int EnrolledCount { get; set; }
        public bool IsEnrolled { get; set; }
    }

    public class StudyViewModel
    {
        public Course Course { get; set; }
        public Enrollment Enrollment { get; set; }
        public List<Module> Modules { get; set; } = new();
        public HashSet<int> CompletedLessonIds { get; set; } = new();
        public int Done { get; set; }
        public int Total { get; set; }
        public int Percent { get; set; }
        public int? ContinueLessonId { get; set; }
        public List<Quiz> Quizzes { get; set; } = new();
        public Dictionary<int, int> AttemptsUsed { get; set; } = new();
    }

    public class LessonViewModel
    {
        public Lesson Lesson { get; set; }
        public string ModuleTitle { get; set; }
        public int CourseId { get; set; }
        public string CourseTitle { get; set; }
        public bool Completed { get; set; }
        public int? PreviousLessonId { get; set; }
        public int? NextLessonId { get; set; }
        public int Percent { get; set; }
    }

    public class TakeQuizViewModel
    {
        public Attempt Attempt { get; set; }
        public Quiz Quiz { get; set; }
        public List<Question> Questions { get; set; } = new();
        public int? SecondsLeft { get; set; }
    }

    public class QuizResultViewModel
    {
        public Attempt Attempt { get; set; }
        public Quiz Quiz { get; set; }
        public List<Question> Questions { get; set; } = new();
        public Dictionary<int, Answer> Answers { get; set; } = new();
        public int TotalMarks { get; set; }
        public int AttemptsUsed { get; set; }
        public bool CanRetake { get; set; }
    }

    public class QuizResultRow
    {
        public Quiz Quiz { get; set; }
        public int Attempts { get; set; }
        public int Pending { get; set; }
    }
}
