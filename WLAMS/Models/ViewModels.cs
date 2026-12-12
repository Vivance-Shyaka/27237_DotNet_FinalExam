using System.ComponentModel.DataAnnotations;

namespace WLAMS.Models
{
    // View models are small classes that carry data between a controller and a view.

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email address")]
        [StringLength(100)]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [StringLength(50, MinimumLength = 6, ErrorMessage = "Password must have 6 to 50 characters")]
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
        [StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; }

        public string Email { get; set; }
        public string RoleName { get; set; }

        [StringLength(50, MinimumLength = 6, ErrorMessage = "Password must have 6 to 50 characters")]
        [DataType(DataType.Password)]
        [Display(Name = "New password (leave empty to keep the old one)")]
        public string NewPassword { get; set; }

        [Compare("NewPassword", ErrorMessage = "The two passwords do not match")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm new password")]
        public string ConfirmNewPassword { get; set; }
    }

    // Used by the Administrator to add / edit a user (FR-8.1, FR-8.2)
    public class UserFormViewModel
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

        [StringLength(50, MinimumLength = 6, ErrorMessage = "Password must have 6 to 50 characters")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a role")]
        [Display(Name = "Role")]
        public int RoleId { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }

    // One course of a learner with the progress (My Courses page and dashboard)
    public class CourseProgressRow
    {
        public Enrollment Enrollment { get; set; }
        public Course Course { get; set; }
        public int Done { get; set; }
        public int Total { get; set; }
        public int Percent { get; set; }
        public int? ContinueLessonId { get; set; }
    }

    // One course of an instructor with numbers (instructor dashboard)
    public class CourseStatRow
    {
        public Course Course { get; set; }
        public int Learners { get; set; }
        public int Quizzes { get; set; }
    }

    // FR-7.4: everything the dashboard needs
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

    // Study page of a learner
    public class StudyViewModel
    {
        public Course Course { get; set; }
        public Enrollment Enrollment { get; set; }
        public HashSet<int> CompletedLessonIds { get; set; } = new();
        public int Done { get; set; }
        public int Total { get; set; }
        public int Percent { get; set; }
        public int? ContinueLessonId { get; set; }
        public List<Quiz> Quizzes { get; set; } = new();
        public Dictionary<int, int> AttemptsUsed { get; set; } = new();
    }

    // One lesson page of a learner
    public class LessonViewModel
    {
        public Lesson Lesson { get; set; }
        public Course Course { get; set; }
        public bool Completed { get; set; }
        public int? PreviousLessonId { get; set; }
        public int? NextLessonId { get; set; }
        public int Percent { get; set; }
    }

    // The quiz page while a learner is answering (FR-6.2)
    public class TakeQuizViewModel
    {
        public Attempt Attempt { get; set; }
        public Quiz Quiz { get; set; }
        public List<Question> Questions { get; set; } = new();
        public int? SecondsLeft { get; set; }      // null = no time limit
    }

    // Score, pass / fail and the review of the answers (FR-6.5, FR-6.6)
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

    // One quiz of an instructor with the number of attempts (Quiz Results page)
    public class QuizResultRow
    {
        public Quiz Quiz { get; set; }
        public int Attempts { get; set; }
        public int Pending { get; set; }
    }
}
