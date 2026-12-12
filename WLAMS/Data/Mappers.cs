using MySql.Data.MySqlClient;
using WLAMS.Models;

namespace WLAMS.Data
{
    // Each Mapper turns one row of a SELECT into one object.
    // The matching ...Sql text must select the columns the mapper reads.
    public static class Mappers
    {
        private static int? IntOrNull(MySqlDataReader r, string column)
        {
            int i = r.GetOrdinal(column);
            return r.IsDBNull(i) ? null : Convert.ToInt32(r.GetValue(i));
        }

        private static bool Flag(MySqlDataReader r, string column)
        {
            return Convert.ToInt32(r.GetValue(r.GetOrdinal(column))) != 0;
        }

        private static bool? FlagOrNull(MySqlDataReader r, string column)
        {
            int i = r.GetOrdinal(column);
            return r.IsDBNull(i) ? null : Convert.ToInt32(r.GetValue(i)) != 0;
        }

        private static string TextOrNull(MySqlDataReader r, string column)
        {
            int i = r.GetOrdinal(column);
            return r.IsDBNull(i) ? null : r.GetString(i);
        }

        private static DateTime? DateOrNull(MySqlDataReader r, string column)
        {
            int i = r.GetOrdinal(column);
            return r.IsDBNull(i) ? null : r.GetDateTime(i);
        }

        public const string UserSql = @"SELECT u.UserId, u.FullName, u.Email, u.PasswordHash, u.RoleId, r.RoleName, u.IsActive, u.CreatedAt
            FROM Users u JOIN Roles r ON r.RoleId = u.RoleId ";

        public static User User(MySqlDataReader r) => new User
        {
            UserId = r.GetInt32("UserId"),
            FullName = r.GetString("FullName"),
            Email = r.GetString("Email"),
            PasswordHash = r.GetString("PasswordHash"),
            RoleId = r.GetInt32("RoleId"),
            RoleName = r.GetString("RoleName"),
            IsActive = Flag(r, "IsActive"),
            CreatedAt = r.GetDateTime("CreatedAt")
        };

        public static Role Role(MySqlDataReader r) => new Role
        {
            RoleId = r.GetInt32("RoleId"),
            RoleName = r.GetString("RoleName")
        };

        public static Category Category(MySqlDataReader r) => new Category
        {
            CategoryId = r.GetInt32("CategoryId"),
            CategoryName = r.GetString("CategoryName"),
            Description = TextOrNull(r, "Description")
        };

        public const string CourseSql = @"SELECT c.CourseId, c.Title, c.Description, c.CategoryId, cat.CategoryName,
            c.InstructorId, u.FullName AS InstructorName, c.IsPublished, c.CreatedAt
            FROM Courses c
            JOIN Categories cat ON cat.CategoryId = c.CategoryId
            JOIN Users u ON u.UserId = c.InstructorId ";

        public static Course Course(MySqlDataReader r) => new Course
        {
            CourseId = r.GetInt32("CourseId"),
            Title = r.GetString("Title"),
            Description = r.GetString("Description"),
            CategoryId = r.GetInt32("CategoryId"),
            CategoryName = r.GetString("CategoryName"),
            InstructorId = r.GetInt32("InstructorId"),
            InstructorName = r.GetString("InstructorName"),
            IsPublished = Flag(r, "IsPublished"),
            CreatedAt = r.GetDateTime("CreatedAt")
        };

        public static Module Module(MySqlDataReader r) => new Module
        {
            ModuleId = r.GetInt32("ModuleId"),
            CourseId = r.GetInt32("CourseId"),
            Title = r.GetString("Title"),
            SortOrder = r.GetInt32("SortOrder")
        };

        public static Lesson Lesson(MySqlDataReader r) => new Lesson
        {
            LessonId = r.GetInt32("LessonId"),
            ModuleId = r.GetInt32("ModuleId"),
            Title = r.GetString("Title"),
            LessonType = r.GetString("LessonType"),
            Content = r.GetString("Content"),
            SortOrder = r.GetInt32("SortOrder")
        };

        public static Enrollment Enrollment(MySqlDataReader r) => new Enrollment
        {
            EnrollmentId = r.GetInt32("EnrollmentId"),
            CourseId = r.GetInt32("CourseId"),
            LearnerId = r.GetInt32("LearnerId"),
            EnrolledAt = r.GetDateTime("EnrolledAt"),
            LastLessonId = IntOrNull(r, "LastLessonId")
        };

        public const string QuizSql = @"SELECT q.QuizId, q.CourseId, c.Title AS CourseTitle, q.Title, q.TimeLimitMinutes,
            q.PassingMark, q.MaxAttempts, q.IsPublished
            FROM Quizzes q JOIN Courses c ON c.CourseId = q.CourseId ";

        public static Quiz Quiz(MySqlDataReader r) => new Quiz
        {
            QuizId = r.GetInt32("QuizId"),
            CourseId = r.GetInt32("CourseId"),
            CourseTitle = r.GetString("CourseTitle"),
            Title = r.GetString("Title"),
            TimeLimitMinutes = IntOrNull(r, "TimeLimitMinutes"),
            PassingMark = r.GetInt32("PassingMark"),
            MaxAttempts = r.GetInt32("MaxAttempts"),
            IsPublished = Flag(r, "IsPublished")
        };

        public const string QuestionSql = @"SELECT QuestionId, QuizId, QuestionText, QuestionType,
            OptionA, OptionB, OptionC, OptionD, CorrectAnswer, Marks FROM Questions ";

        public static Question Question(MySqlDataReader r) => new Question
        {
            QuestionId = r.GetInt32("QuestionId"),
            QuizId = r.GetInt32("QuizId"),
            QuestionText = r.GetString("QuestionText"),
            QuestionType = r.GetString("QuestionType"),
            OptionA = TextOrNull(r, "OptionA"),
            OptionB = TextOrNull(r, "OptionB"),
            OptionC = TextOrNull(r, "OptionC"),
            OptionD = TextOrNull(r, "OptionD"),
            CorrectAnswer = TextOrNull(r, "CorrectAnswer"),
            Marks = r.GetInt32("Marks")
        };

        public const string AttemptSql = @"SELECT a.AttemptId, a.QuizId, qz.Title AS QuizTitle, qz.CourseId, c.Title AS CourseTitle,
            a.LearnerId, u.FullName AS LearnerName, u.Email AS LearnerEmail,
            a.StartedAt, a.SubmittedAt, a.Score, a.Passed, a.IsFullyGraded
            FROM Attempts a
            JOIN Quizzes qz ON qz.QuizId = a.QuizId
            JOIN Courses c ON c.CourseId = qz.CourseId
            JOIN Users u ON u.UserId = a.LearnerId ";

        public static Attempt Attempt(MySqlDataReader r) => new Attempt
        {
            AttemptId = r.GetInt32("AttemptId"),
            QuizId = r.GetInt32("QuizId"),
            QuizTitle = r.GetString("QuizTitle"),
            CourseId = r.GetInt32("CourseId"),
            CourseTitle = r.GetString("CourseTitle"),
            LearnerId = r.GetInt32("LearnerId"),
            LearnerName = r.GetString("LearnerName"),
            LearnerEmail = r.GetString("LearnerEmail"),
            StartedAt = r.GetDateTime("StartedAt"),
            SubmittedAt = DateOrNull(r, "SubmittedAt"),
            Score = IntOrNull(r, "Score"),
            Passed = FlagOrNull(r, "Passed"),
            IsFullyGraded = Flag(r, "IsFullyGraded")
        };

        public static Answer Answer(MySqlDataReader r) => new Answer
        {
            AnswerId = r.GetInt32("AnswerId"),
            AttemptId = r.GetInt32("AttemptId"),
            QuestionId = r.GetInt32("QuestionId"),
            AnswerText = TextOrNull(r, "AnswerText"),
            MarksAwarded = IntOrNull(r, "MarksAwarded")
        };
    }
}
