using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    // FR-7.1 result history of a learner, FR-7.2 manual grading of short answers,
    // FR-7.3 the instructor sees the results of the learners in his courses
    [Authorize]
    public class ResultsController : Controller
    {
        private readonly AppDbContext _db;

        public ResultsController(AppDbContext db)
        {
            _db = db;
        }

        // FR-7.1: a learner sees only his own results (NFR-3)
        [Authorize(Roles = "Learner")]
        public async Task<IActionResult> Mine()
        {
            int userId = User.GetUserId();
            List<Attempt> attempts = await _db.Attempts
                .Include(a => a.Quiz).ThenInclude(q => q.Course)
                .Where(a => a.LearnerId == userId && a.SubmittedAt != null)
                .OrderByDescending(a => a.SubmittedAt).ToListAsync();

            // Total marks of each quiz, to show "score / total"
            List<int> quizIds = attempts.Select(a => a.QuizId).Distinct().ToList();
            var totals = await _db.Questions.Where(q => quizIds.Contains(q.QuizId))
                .GroupBy(q => q.QuizId).Select(g => new { QuizId = g.Key, Total = g.Sum(q => q.Marks) })
                .ToDictionaryAsync(x => x.QuizId, x => x.Total);
            ViewBag.Totals = totals;

            return View(attempts);
        }

        // FR-7.3: the quizzes of the instructor's courses with the number of attempts
        [Authorize(Roles = "Instructor")]
        public async Task<IActionResult> Index()
        {
            int userId = User.GetUserId();
            List<Quiz> quizzes = await _db.Quizzes.Include(q => q.Course)
                .Where(q => q.Course.InstructorId == userId).OrderBy(q => q.Course.Title).ThenBy(q => q.Title).ToListAsync();

            List<QuizResultRow> rows = new List<QuizResultRow>();
            foreach (Quiz q in quizzes)
            {
                rows.Add(new QuizResultRow
                {
                    Quiz = q,
                    Attempts = await _db.Attempts.CountAsync(a => a.QuizId == q.QuizId && a.SubmittedAt != null),
                    Pending = await _db.Attempts.CountAsync(a => a.QuizId == q.QuizId && a.SubmittedAt != null && !a.IsFullyGraded)
                });
            }
            return View(rows);
        }

        // All attempts of one quiz
        [Authorize(Roles = "Instructor")]
        public async Task<IActionResult> Quiz(int quizId)
        {
            int userId = User.GetUserId();
            Quiz quiz = await _db.Quizzes.Include(q => q.Course)
                .FirstOrDefaultAsync(q => q.QuizId == quizId && q.Course.InstructorId == userId);
            if (quiz == null) return NotFound();

            List<Attempt> attempts = await _db.Attempts.Include(a => a.Learner)
                .Where(a => a.QuizId == quizId && a.SubmittedAt != null)
                .OrderBy(a => a.Learner.FullName).ThenBy(a => a.SubmittedAt).ToListAsync();

            ViewBag.Quiz = quiz;
            ViewBag.TotalMarks = await _db.Questions.Where(q => q.QuizId == quizId).SumAsync(q => (int?)q.Marks) ?? 0;
            return View(attempts);
        }

        // FR-7.2: grade the short answers of one attempt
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

            // Recalculate the score, the graded flag and pass / fail
            Attempt attempt = model.Attempt;
            attempt.Score = model.Answers.Values.Sum(a => a.MarksAwarded ?? 0);
            attempt.IsFullyGraded = model.Answers.Values.All(a => a.MarksAwarded != null);
            attempt.Passed = attempt.Score >= model.Quiz.PassingMark;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Grades saved. New score: " + attempt.Score + " / " + model.TotalMarks + ".";
            return RedirectToAction("Quiz", new { quizId = attempt.QuizId });
        }

        // Loads an attempt only if its quiz belongs to a course of the logged-in instructor
        private async Task<QuizResultViewModel> BuildModel(int attemptId)
        {
            int userId = User.GetUserId();
            Attempt attempt = await _db.Attempts.Include(a => a.Learner).Include(a => a.Quiz).ThenInclude(q => q.Course)
                .FirstOrDefaultAsync(a => a.AttemptId == attemptId && a.Quiz.Course.InstructorId == userId && a.SubmittedAt != null);
            if (attempt == null) return null;

            List<Question> questions = await _db.Questions.Where(q => q.QuizId == attempt.QuizId).OrderBy(q => q.QuestionId).ToListAsync();
            List<Answer> answers = await _db.Answers.Where(a => a.AttemptId == attemptId).ToListAsync();

            return new QuizResultViewModel
            {
                Attempt = attempt,
                Quiz = attempt.Quiz,
                Questions = questions,
                Answers = answers.ToDictionary(a => a.QuestionId),
                TotalMarks = questions.Sum(q => q.Marks)
            };
        }
    }
}
