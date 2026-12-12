using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    [Authorize(Roles = "Learner")]
    public class TakeQuizController : Controller
    {
        private readonly Db _db;

        public TakeQuizController(Db db)
        {
            _db = db;
        }

        private Task<Attempt> GetOwnAttempt(int attemptId)
        {
            return _db.FirstAsync(Mappers.AttemptSql + "WHERE a.AttemptId = @id AND a.LearnerId = @userId",
                Mappers.Attempt, ("@id", attemptId), ("@userId", User.GetUserId()));
        }

        private Task<Quiz> GetQuiz(int quizId)
        {
            return _db.FirstAsync(Mappers.QuizSql + "WHERE q.QuizId = @id", Mappers.Quiz, ("@id", quizId));
        }

        private Task<List<Question>> GetQuestions(int quizId)
        {
            return _db.ListAsync(Mappers.QuestionSql + "WHERE QuizId = @id ORDER BY QuestionId", Mappers.Question, ("@id", quizId));
        }

        [HttpPost]
        public async Task<IActionResult> Start(int quizId)
        {
            int userId = User.GetUserId();

            Quiz quiz = await GetQuiz(quizId);
            if (quiz == null || !quiz.IsPublished) return NotFound();

            int enrolled = await _db.CountAsync("SELECT COUNT(*) FROM Enrollments WHERE CourseId = @courseId AND LearnerId = @userId",
                ("@courseId", quiz.CourseId), ("@userId", userId));
            if (enrolled == 0)
            {
                TempData["Error"] = "You must be enrolled in the course to take this quiz.";
                return RedirectToAction("Details", "Courses", new { id = quiz.CourseId });
            }

            // A quiz that was started but not submitted is resumed; the timer keeps running
            var open = await _db.ListAsync(
                "SELECT AttemptId FROM Attempts WHERE QuizId = @quizId AND LearnerId = @userId AND SubmittedAt IS NULL",
                r => r.GetInt32("AttemptId"), ("@quizId", quizId), ("@userId", userId));
            if (open.Count > 0) return RedirectToAction("Take", new { attemptId = open[0] });

            int used = await _db.CountAsync("SELECT COUNT(*) FROM Attempts WHERE QuizId = @quizId AND LearnerId = @userId",
                ("@quizId", quizId), ("@userId", userId));
            if (used >= quiz.MaxAttempts)
            {
                TempData["Error"] = "You have no attempts left for this quiz.";
                return RedirectToAction("Index", "Study", new { courseId = quiz.CourseId });
            }

            int questions = await _db.CountAsync("SELECT COUNT(*) FROM Questions WHERE QuizId = @quizId", ("@quizId", quizId));
            if (questions == 0)
            {
                TempData["Error"] = "This quiz has no questions yet.";
                return RedirectToAction("Index", "Study", new { courseId = quiz.CourseId });
            }

            int attemptId = await _db.InsertAsync(
                "INSERT INTO Attempts (QuizId, LearnerId, StartedAt) VALUES (@quizId, @userId, @started)",
                ("@quizId", quizId), ("@userId", userId), ("@started", DateTime.Now));
            return RedirectToAction("Take", new { attemptId });
        }

        public async Task<IActionResult> Take(int attemptId)
        {
            Attempt attempt = await GetOwnAttempt(attemptId);
            if (attempt == null) return NotFound();
            if (attempt.SubmittedAt != null) return RedirectToAction("Result", new { attemptId });

            Quiz quiz = await GetQuiz(attempt.QuizId);

            int? secondsLeft = null;
            if (quiz.TimeLimitMinutes != null)
            {
                double elapsed = (DateTime.Now - attempt.StartedAt).TotalSeconds;
                secondsLeft = Math.Max(0, (int)(quiz.TimeLimitMinutes.Value * 60 - elapsed));
            }

            return View(new TakeQuizViewModel
            {
                Attempt = attempt, Quiz = quiz,
                Questions = await GetQuestions(quiz.QuizId),
                SecondsLeft = secondsLeft
            });
        }

        [HttpPost]
        public async Task<IActionResult> Submit(int attemptId)
        {
            Attempt attempt = await GetOwnAttempt(attemptId);
            if (attempt == null) return NotFound();
            if (attempt.SubmittedAt != null) return RedirectToAction("Result", new { attemptId });

            Quiz quiz = await GetQuiz(attempt.QuizId);
            List<Question> questions = await GetQuestions(quiz.QuizId);

            // Answers that arrive more than one minute after the time limit are not accepted
            bool tooLate = quiz.TimeLimitMinutes != null &&
                           (DateTime.Now - attempt.StartedAt).TotalSeconds > quiz.TimeLimitMinutes.Value * 60 + 60;

            var commands = new List<(string sql, (string, object)[] args)>();
            int score = 0;
            bool fullyGraded = true;

            foreach (Question q in questions)
            {
                string given = tooLate ? "" : Request.Form["answer_" + q.QuestionId].ToString().Trim();
                int? marks;

                if (q.QuestionType == "ShortAnswer")
                {
                    // Short answers wait for the instructor; an empty one gets 0
                    marks = given == "" ? 0 : null;
                    if (marks == null) fullyGraded = false;
                }
                else
                {
                    bool correct = string.Equals(given, q.CorrectAnswer, StringComparison.OrdinalIgnoreCase);
                    marks = correct ? q.Marks : 0;
                }

                score += marks ?? 0;
                commands.Add((
                    "INSERT INTO Answers (AttemptId, QuestionId, AnswerText, MarksAwarded) VALUES (@attemptId, @questionId, @text, @marks)",
                    new (string, object)[] { ("@attemptId", attemptId), ("@questionId", q.QuestionId), ("@text", given), ("@marks", marks) }));
            }

            commands.Add((
                @"UPDATE Attempts SET SubmittedAt = @submitted, Score = @score, Passed = @passed, IsFullyGraded = @graded
                  WHERE AttemptId = @attemptId",
                new (string, object)[]
                {
                    ("@submitted", DateTime.Now), ("@score", score), ("@passed", score >= quiz.PassingMark ? 1 : 0),
                    ("@graded", fullyGraded ? 1 : 0), ("@attemptId", attemptId)
                }));

            await _db.RunTransactionAsync(commands);

            if (tooLate) TempData["Error"] = "The time was over, so your answers were not accepted.";
            return RedirectToAction("Result", new { attemptId });
        }

        public async Task<IActionResult> Result(int attemptId)
        {
            Attempt attempt = await GetOwnAttempt(attemptId);
            if (attempt == null) return NotFound();
            if (attempt.SubmittedAt == null) return RedirectToAction("Take", new { attemptId });

            Quiz quiz = await GetQuiz(attempt.QuizId);
            List<Question> questions = await GetQuestions(quiz.QuizId);
            var answers = await _db.ListAsync(
                "SELECT AnswerId, AttemptId, QuestionId, AnswerText, MarksAwarded FROM Answers WHERE AttemptId = @id",
                Mappers.Answer, ("@id", attemptId));
            int used = await _db.CountAsync("SELECT COUNT(*) FROM Attempts WHERE QuizId = @quizId AND LearnerId = @userId",
                ("@quizId", quiz.QuizId), ("@userId", attempt.LearnerId));

            return View(new QuizResultViewModel
            {
                Attempt = attempt, Quiz = quiz, Questions = questions,
                Answers = answers.ToDictionary(a => a.QuestionId),
                TotalMarks = questions.Sum(q => q.Marks),
                AttemptsUsed = used,
                CanRetake = quiz.IsPublished && used < quiz.MaxAttempts
            });
        }
    }
}
