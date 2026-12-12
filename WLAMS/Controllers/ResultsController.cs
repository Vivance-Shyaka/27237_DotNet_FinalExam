using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    [Authorize]
    public class ResultsController : Controller
    {
        private readonly Db _db;

        public ResultsController(Db db)
        {
            _db = db;
        }

        [Authorize(Roles = "Learner")]
        public async Task<IActionResult> Mine()
        {
            var attempts = await _db.ListAsync(
                Mappers.AttemptSql + "WHERE a.LearnerId = @userId AND a.SubmittedAt IS NOT NULL ORDER BY a.SubmittedAt DESC",
                Mappers.Attempt, ("@userId", User.GetUserId()));

            var totals = await _db.ListAsync("SELECT QuizId, SUM(Marks) AS Total FROM Questions GROUP BY QuizId",
                r => (QuizId: r.GetInt32("QuizId"), Total: Convert.ToInt32(r.GetValue(r.GetOrdinal("Total")))));
            ViewBag.Totals = totals.ToDictionary(t => t.QuizId, t => t.Total);

            return View(attempts);
        }

        [Authorize(Roles = "Instructor")]
        public async Task<IActionResult> Index()
        {
            var quizzes = await _db.ListAsync(Mappers.QuizSql + "WHERE c.InstructorId = @userId ORDER BY c.Title, q.Title",
                Mappers.Quiz, ("@userId", User.GetUserId()));

            var rows = new List<QuizResultRow>();
            foreach (Quiz q in quizzes)
            {
                rows.Add(new QuizResultRow
                {
                    Quiz = q,
                    Attempts = await _db.CountAsync(
                        "SELECT COUNT(*) FROM Attempts WHERE QuizId = @id AND SubmittedAt IS NOT NULL", ("@id", q.QuizId)),
                    Pending = await _db.CountAsync(
                        "SELECT COUNT(*) FROM Attempts WHERE QuizId = @id AND SubmittedAt IS NOT NULL AND IsFullyGraded = 0", ("@id", q.QuizId))
                });
            }
            return View(rows);
        }

        [Authorize(Roles = "Instructor")]
        public async Task<IActionResult> Quiz(int quizId)
        {
            Quiz quiz = await _db.FirstAsync(Mappers.QuizSql + "WHERE q.QuizId = @quizId AND c.InstructorId = @userId",
                Mappers.Quiz, ("@quizId", quizId), ("@userId", User.GetUserId()));
            if (quiz == null) return NotFound();

            var attempts = await _db.ListAsync(
                Mappers.AttemptSql + "WHERE a.QuizId = @quizId AND a.SubmittedAt IS NOT NULL ORDER BY u.FullName, a.SubmittedAt",
                Mappers.Attempt, ("@quizId", quizId));

            ViewBag.Quiz = quiz;
            ViewBag.TotalMarks = await _db.CountAsync("SELECT COALESCE(SUM(Marks), 0) FROM Questions WHERE QuizId = @quizId", ("@quizId", quizId));
            return View(attempts);
        }

        [Authorize(Roles = "Instructor")]
        [HttpGet]
        public async Task<IActionResult> Grade(int attemptId)
        {
            QuizResultViewModel model = await BuildModel(attemptId);
            if (model == null) return NotFound();
            return View(model);
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        public async Task<IActionResult> Grade(int attemptId, IFormCollection form)
        {
            QuizResultViewModel model = await BuildModel(attemptId);
            if (model == null) return NotFound();

            bool valid = true;
            foreach (Question q in model.Questions.Where(q => q.QuestionType == "ShortAnswer"))
            {
                if (!model.Answers.TryGetValue(q.QuestionId, out Answer answer)) continue;

                string text = form["marks_" + answer.AnswerId].ToString().Trim();
                if (!int.TryParse(text, out int marks) || marks < 0 || marks > q.Marks)
                {
                    ModelState.AddModelError("", "Marks for \"" + q.QuestionText + "\" must be a number between 0 and " + q.Marks + ".");
                    valid = false;
                    continue;
                }
                answer.MarksAwarded = marks;
            }
            if (!valid) return View(model);

            int score = model.Answers.Values.Sum(a => a.MarksAwarded ?? 0);
            bool fullyGraded = model.Answers.Values.All(a => a.MarksAwarded != null);

            var commands = new List<(string sql, (string, object)[] args)>();
            foreach (Question q in model.Questions.Where(q => q.QuestionType == "ShortAnswer"))
            {
                if (!model.Answers.TryGetValue(q.QuestionId, out Answer answer)) continue;
                commands.Add(("UPDATE Answers SET MarksAwarded = @marks WHERE AnswerId = @id",
                    new (string, object)[] { ("@marks", answer.MarksAwarded), ("@id", answer.AnswerId) }));
            }
            commands.Add((
                "UPDATE Attempts SET Score = @score, Passed = @passed, IsFullyGraded = @graded WHERE AttemptId = @id",
                new (string, object)[]
                {
                    ("@score", score), ("@passed", score >= model.Quiz.PassingMark ? 1 : 0),
                    ("@graded", fullyGraded ? 1 : 0), ("@id", attemptId)
                }));
            await _db.RunTransactionAsync(commands);

            TempData["Success"] = "Grades saved. New score: " + score + " / " + model.TotalMarks + ".";
            return RedirectToAction("Quiz", new { quizId = model.Attempt.QuizId });
        }

        // The attempt, only if its quiz belongs to a course of the logged-in instructor
        private async Task<QuizResultViewModel> BuildModel(int attemptId)
        {
            Attempt attempt = await _db.FirstAsync(
                Mappers.AttemptSql + "WHERE a.AttemptId = @id AND c.InstructorId = @userId AND a.SubmittedAt IS NOT NULL",
                Mappers.Attempt, ("@id", attemptId), ("@userId", User.GetUserId()));
            if (attempt == null) return null;

            Quiz quiz = await _db.FirstAsync(Mappers.QuizSql + "WHERE q.QuizId = @id", Mappers.Quiz, ("@id", attempt.QuizId));
            var questions = await _db.ListAsync(Mappers.QuestionSql + "WHERE QuizId = @id ORDER BY QuestionId",
                Mappers.Question, ("@id", attempt.QuizId));
            var answers = await _db.ListAsync(
                "SELECT AnswerId, AttemptId, QuestionId, AnswerText, MarksAwarded FROM Answers WHERE AttemptId = @id",
                Mappers.Answer, ("@id", attemptId));

            return new QuizResultViewModel
            {
                Attempt = attempt, Quiz = quiz, Questions = questions,
                Answers = answers.ToDictionary(a => a.QuestionId),
                TotalMarks = questions.Sum(q => q.Marks)
            };
        }
    }
}
