using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    // FR-6.x: a learner starts a quiz, answers it with a countdown timer, submits it,
    // gets an automatic grade, reviews the answers and may retake the quiz
    [Authorize(Roles = "Learner")]
    public class TakeQuizController : Controller
    {
        private readonly AppDbContext _db;

        public TakeQuizController(AppDbContext db)
        {
            _db = db;
        }

        // FR-6.1: start a quiz only if the learner is enrolled and attempts remain
        [HttpPost]
        public async Task<IActionResult> Start(int quizId)
        {
            int userId = User.GetUserId();

            Quiz quiz = await _db.Quizzes.FirstOrDefaultAsync(q => q.QuizId == quizId && q.IsPublished);
            if (quiz == null) return NotFound();

            bool enrolled = await _db.Enrollments.AnyAsync(e => e.CourseId == quiz.CourseId && e.LearnerId == userId);
            if (!enrolled)
            {
                TempData["Error"] = "You must be enrolled in the course to take this quiz.";
                return RedirectToAction("Details", "Courses", new { id = quiz.CourseId });
            }

            // A quiz that was started but not submitted is continued (the timer keeps running)
            Attempt open = await _db.Attempts.FirstOrDefaultAsync(a => a.QuizId == quizId && a.LearnerId == userId && a.SubmittedAt == null);
            if (open != null) return RedirectToAction("Take", new { attemptId = open.AttemptId });

            int used = await _db.Attempts.CountAsync(a => a.QuizId == quizId && a.LearnerId == userId);
            if (used >= quiz.MaxAttempts)
            {
                TempData["Error"] = "You have no attempts left for this quiz.";
                return RedirectToAction("Index", "Study", new { courseId = quiz.CourseId });
            }

            if (!await _db.Questions.AnyAsync(q => q.QuizId == quizId))
            {
                TempData["Error"] = "This quiz has no questions yet.";
                return RedirectToAction("Index", "Study", new { courseId = quiz.CourseId });
            }

            Attempt attempt = new Attempt { QuizId = quizId, LearnerId = userId, StartedAt = DateTime.Now, IsFullyGraded = false };
            _db.Attempts.Add(attempt);
            await _db.SaveChangesAsync();
            return RedirectToAction("Take", new { attemptId = attempt.AttemptId });
        }

        // The quiz page with the countdown timer (FR-6.2)
        public async Task<IActionResult> Take(int attemptId)
        {
            Attempt attempt = await GetOwnAttempt(attemptId);
            if (attempt == null) return NotFound();
            if (attempt.SubmittedAt != null) return RedirectToAction("Result", new { attemptId });

            Quiz quiz = await _db.Quizzes.FindAsync(attempt.QuizId);
            List<Question> questions = await _db.Questions.Where(q => q.QuizId == quiz.QuizId).OrderBy(q => q.QuestionId).ToListAsync();

            int? secondsLeft = null;
            if (quiz.TimeLimitMinutes != null)
            {
                double elapsed = (DateTime.Now - attempt.StartedAt).TotalSeconds;
                secondsLeft = Math.Max(0, (int)(quiz.TimeLimitMinutes.Value * 60 - elapsed));
            }

            return View(new TakeQuizViewModel { Attempt = attempt, Quiz = quiz, Questions = questions, SecondsLeft = secondsLeft });
        }

        // FR-6.3 submit (the confirmation is asked in the browser), FR-6.4 automatic grading
        [HttpPost]
        public async Task<IActionResult> Submit(int attemptId)
        {
            Attempt attempt = await GetOwnAttempt(attemptId);
            if (attempt == null) return NotFound();
            if (attempt.SubmittedAt != null) return RedirectToAction("Result", new { attemptId });

            Quiz quiz = await _db.Quizzes.FindAsync(attempt.QuizId);
            List<Question> questions = await _db.Questions.Where(q => q.QuizId == quiz.QuizId).ToListAsync();

            // If the learner sends the answers long after the time ended, the answers are not accepted
            bool tooLate = quiz.TimeLimitMinutes != null &&
                           (DateTime.Now - attempt.StartedAt).TotalSeconds > quiz.TimeLimitMinutes.Value * 60 + 60;

            int score = 0;
            bool fullyGraded = true;

            foreach (Question q in questions)
            {
                string given = tooLate ? "" : Request.Form["answer_" + q.QuestionId].ToString().Trim();

                Answer answer = new Answer { AttemptId = attemptId, QuestionId = q.QuestionId, AnswerText = given };

                if (q.QuestionType == "ShortAnswer")
                {
                    // Short answers are graded by the instructor later (FR-7.2). An empty answer gets 0.
                    if (given == "") answer.MarksAwarded = 0;
                    else { answer.MarksAwarded = null; fullyGraded = false; }
                }
                else
                {
                    // Multiple choice and true / false are graded automatically
                    bool correct = string.Equals(given, q.CorrectAnswer, StringComparison.OrdinalIgnoreCase);
                    answer.MarksAwarded = correct ? q.Marks : 0;
                }

                score += answer.MarksAwarded ?? 0;
                _db.Answers.Add(answer);
            }

            attempt.SubmittedAt = DateTime.Now;
            attempt.Score = score;
            attempt.IsFullyGraded = fullyGraded;
            attempt.Passed = score >= quiz.PassingMark;
            await _db.SaveChangesAsync();   // the answers and the result are saved together (NFR-5)

            if (tooLate) TempData["Error"] = "The time was over, so your answers were not accepted.";
            return RedirectToAction("Result", new { attemptId });
        }

        // FR-6.5 score and pass / fail, FR-6.6 review of the answers
        public async Task<IActionResult> Result(int attemptId)
        {
            Attempt attempt = await GetOwnAttempt(attemptId);
            if (attempt == null) return NotFound();
            if (attempt.SubmittedAt == null) return RedirectToAction("Take", new { attemptId });

            Quiz quiz = await _db.Quizzes.FindAsync(attempt.QuizId);
            List<Question> questions = await _db.Questions.Where(q => q.QuizId == quiz.QuizId).OrderBy(q => q.QuestionId).ToListAsync();
            List<Answer> answers = await _db.Answers.Where(a => a.AttemptId == attemptId).ToListAsync();

            int used = await _db.Attempts.CountAsync(a => a.QuizId == quiz.QuizId && a.LearnerId == attempt.LearnerId);

            QuizResultViewModel model = new QuizResultViewModel
            {
                Attempt = attempt,
                Quiz = quiz,
                Questions = questions,
                Answers = answers.ToDictionary(a => a.QuestionId),
                TotalMarks = questions.Sum(q => q.Marks),
                AttemptsUsed = used,
                CanRetake = quiz.IsPublished && used < quiz.MaxAttempts
            };
            return View(model);
        }

        // An attempt is private: only the learner who made it can open it (NFR-3)
        private async Task<Attempt> GetOwnAttempt(int attemptId)
        {
            int userId = User.GetUserId();
            return await _db.Attempts.FirstOrDefaultAsync(a => a.AttemptId == attemptId && a.LearnerId == userId);
        }
    }
}
