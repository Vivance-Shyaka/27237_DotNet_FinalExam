using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    // FR-5.2 multiple-choice, true/false and short-answer questions
    // FR-5.3 correct answers and marks
    [Authorize(Roles = "Instructor")]
    public class QuestionsController : Controller
    {
        private readonly AppDbContext _db;

        public QuestionsController(AppDbContext db)
        {
            _db = db;
        }

        private async Task<Quiz> GetOwnQuiz(int quizId)
        {
            int userId = User.GetUserId();
            return await _db.Quizzes.Include(q => q.Course)
                .FirstOrDefaultAsync(q => q.QuizId == quizId && q.Course.InstructorId == userId);
        }

        // Checks the fields that depend on the question type
        private void ValidateByType(Question q)
        {
            if (q.QuestionType == "MultipleChoice")
            {
                if (string.IsNullOrWhiteSpace(q.OptionA)) ModelState.AddModelError("OptionA", "Option A is required");
                if (string.IsNullOrWhiteSpace(q.OptionB)) ModelState.AddModelError("OptionB", "Option B is required");
                if (string.IsNullOrWhiteSpace(q.OptionC)) ModelState.AddModelError("OptionC", "Option C is required");
                if (string.IsNullOrWhiteSpace(q.OptionD)) ModelState.AddModelError("OptionD", "Option D is required");
                if (q.CorrectAnswer != "A" && q.CorrectAnswer != "B" && q.CorrectAnswer != "C" && q.CorrectAnswer != "D")
                    ModelState.AddModelError("CorrectAnswer", "Choose the correct option (A, B, C or D)");
            }
            else if (q.QuestionType == "TrueFalse")
            {
                if (q.CorrectAnswer != "True" && q.CorrectAnswer != "False")
                    ModelState.AddModelError("CorrectAnswer", "Choose True or False");
            }
        }

        // Clears the fields that the chosen type does not use
        private void CleanByType(Question q)
        {
            q.QuestionText = q.QuestionText.Trim();
            if (q.QuestionType != "MultipleChoice")
            {
                q.OptionA = null; q.OptionB = null; q.OptionC = null; q.OptionD = null;
            }
            if (q.QuestionType == "ShortAnswer")
                q.CorrectAnswer = null;   // short answers are graded by the instructor (FR-7.2)
        }

        [HttpGet]
        public async Task<IActionResult> Create(int quizId)
        {
            Quiz quiz = await GetOwnQuiz(quizId);
            if (quiz == null) return NotFound();
            ViewBag.QuizTitle = quiz.Title;
            return View(new Question { QuizId = quizId });
        }

        [HttpPost]
        public async Task<IActionResult> Create([Bind("QuizId,QuestionText,QuestionType,OptionA,OptionB,OptionC,OptionD,CorrectAnswer,Marks")] Question question)
        {
            Quiz quiz = await GetOwnQuiz(question.QuizId);
            if (quiz == null) return NotFound();

            ValidateByType(question);
            if (!ModelState.IsValid)
            {
                ViewBag.QuizTitle = quiz.Title;
                return View(question);
            }

            CleanByType(question);
            _db.Questions.Add(question);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Question added.";
            return RedirectToAction("Details", "Quizzes", new { id = question.QuizId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Question question = await _db.Questions.FindAsync(id);
            if (question == null) return NotFound();
            Quiz quiz = await GetOwnQuiz(question.QuizId);
            if (quiz == null) return NotFound();

            ViewBag.QuizTitle = quiz.Title;
            return View(question);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("QuestionId,QuestionText,QuestionType,OptionA,OptionB,OptionC,OptionD,CorrectAnswer,Marks")] Question model)
        {
            if (id != model.QuestionId) return NotFound();
            Question question = await _db.Questions.FindAsync(id);
            if (question == null) return NotFound();
            Quiz quiz = await GetOwnQuiz(question.QuizId);
            if (quiz == null) return NotFound();

            ValidateByType(model);
            if (!ModelState.IsValid)
            {
                model.QuizId = question.QuizId;
                ViewBag.QuizTitle = quiz.Title;
                return View(model);
            }

            CleanByType(model);
            question.QuestionText = model.QuestionText;
            question.QuestionType = model.QuestionType;
            question.OptionA = model.OptionA;
            question.OptionB = model.OptionB;
            question.OptionC = model.OptionC;
            question.OptionD = model.OptionD;
            question.CorrectAnswer = model.CorrectAnswer;
            question.Marks = model.Marks;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Question updated.";
            return RedirectToAction("Details", "Quizzes", new { id = question.QuizId });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            Question question = await _db.Questions.FindAsync(id);
            if (question == null) return NotFound();
            if (await GetOwnQuiz(question.QuizId) == null) return NotFound();
            return View(question);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Question question = await _db.Questions.FindAsync(id);
            if (question == null) return NotFound();
            if (await GetOwnQuiz(question.QuizId) == null) return NotFound();

            int quizId = question.QuizId;
            _db.Questions.Remove(question);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Question deleted.";
            return RedirectToAction("Details", "Quizzes", new { id = quizId });
        }
    }
}
