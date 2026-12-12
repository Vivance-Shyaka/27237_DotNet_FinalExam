using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WLAMS.Data;
using WLAMS.Models;

namespace WLAMS.Controllers
{
    [Authorize(Roles = "Instructor")]
    public class QuestionsController : Controller
    {
        private readonly Db _db;

        public QuestionsController(Db db)
        {
            _db = db;
        }

        private Task<Quiz> GetOwnQuiz(int quizId)
        {
            return _db.FirstAsync(Mappers.QuizSql + "WHERE q.QuizId = @quizId AND c.InstructorId = @userId",
                Mappers.Quiz, ("@quizId", quizId), ("@userId", User.GetUserId()));
        }

        private Task<Question> Find(int id)
        {
            return _db.FirstAsync(Mappers.QuestionSql + "WHERE QuestionId = @id", Mappers.Question, ("@id", id));
        }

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
                q.CorrectAnswer = null;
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
            await _db.ExecuteAsync(
                @"INSERT INTO Questions (QuizId, QuestionText, QuestionType, OptionA, OptionB, OptionC, OptionD, CorrectAnswer, Marks)
                  VALUES (@quizId, @text, @type, @a, @b, @c, @d, @correct, @marks)",
                ("@quizId", question.QuizId), ("@text", question.QuestionText), ("@type", question.QuestionType),
                ("@a", question.OptionA), ("@b", question.OptionB), ("@c", question.OptionC), ("@d", question.OptionD),
                ("@correct", question.CorrectAnswer), ("@marks", question.Marks));

            TempData["Success"] = "Question added.";
            return RedirectToAction("Details", "Quizzes", new { id = question.QuizId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Question question = await Find(id);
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
            Question question = await Find(id);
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
            await _db.ExecuteAsync(
                @"UPDATE Questions SET QuestionText = @text, QuestionType = @type, OptionA = @a, OptionB = @b,
                  OptionC = @c, OptionD = @d, CorrectAnswer = @correct, Marks = @marks WHERE QuestionId = @id",
                ("@text", model.QuestionText), ("@type", model.QuestionType),
                ("@a", model.OptionA), ("@b", model.OptionB), ("@c", model.OptionC), ("@d", model.OptionD),
                ("@correct", model.CorrectAnswer), ("@marks", model.Marks), ("@id", id));

            TempData["Success"] = "Question updated.";
            return RedirectToAction("Details", "Quizzes", new { id = question.QuizId });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            Question question = await Find(id);
            if (question == null) return NotFound();
            if (await GetOwnQuiz(question.QuizId) == null) return NotFound();
            return View(question);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Question question = await Find(id);
            if (question == null) return NotFound();
            if (await GetOwnQuiz(question.QuizId) == null) return NotFound();

            await _db.ExecuteAsync("DELETE FROM Questions WHERE QuestionId = @id", ("@id", id));
            TempData["Success"] = "Question deleted.";
            return RedirectToAction("Details", "Quizzes", new { id = question.QuizId });
        }
    }
}
