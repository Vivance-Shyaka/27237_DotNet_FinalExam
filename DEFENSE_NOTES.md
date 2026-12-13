# Defense notes - WLAMS (Vivance SHYAKA 27237)

## 1. MVC in one minute
- Model: classes in `Models/` (data and validation rules).
- View: Razor pages in `Views/`.
- Controller: receives the request, runs SQL, returns a view.
- Example: `/Courses/Details/3` -> `CoursesController.Details(3)` -> SQL -> `Views/Courses/Details.cshtml`.
- The route pattern is in `Program.cs`: `{controller=Home}/{action=Index}/{id?}`.

## 2. Database connection (same as the SmartConnect practical)
1. `appsettings.json`: `DefaultConnection` (server, port 3306, database `wlams_27237`, user root, `SslMode=Disabled`).
2. `Data/DbConnectionFactory.cs`: reads the connection string and returns a `MySqlConnection`.
3. `Program.cs`: `AddScoped<DbConnectionFactory>()` and `AddScoped<Db>()` register them for injection.
4. `Data/Db.cs`: one small class that does what the practical does in every action:
   open the connection, create a `MySqlCommand`, add parameters, execute.
   - `ListAsync` / `FirstAsync`: SELECT, read rows with `MySqlDataReader`.
   - `CountAsync`: SELECT COUNT(*) (ExecuteScalar).
   - `ExecuteAsync` / `InsertAsync`: INSERT, UPDATE, DELETE (ExecuteNonQuery).
   - `RunTransactionAsync`: several commands saved together (used when a quiz is submitted).
5. Controllers receive `Db` in the constructor and keep it in `_db`.
- Values are always sent as parameters (`@name`), never joined into the SQL text.
  This is the rule of the assessment guide and protects against SQL injection.

## 3. Reading rows
- `Data/Mappers.cs` turns one row into one object, like `GetStudentsAsync` in the practical:
  `StudentID = reader.GetString("studentID")`.
- Joins bring display data (`CategoryName`, `InstructorName`) so a page needs only one query.

## 4. CRUD pattern (same in every controller)
| Operation | Action | SQL |
|-----------|--------|-----|
| Read | `Index` | `SELECT ...` |
| Create | `Create` GET shows the form, POST saves | `INSERT INTO ...` |
| Update | `Edit` GET loads the record, POST saves | `UPDATE ... WHERE id = @id` |
| Delete | `Delete` GET asks to confirm, POST deletes | `DELETE FROM ... WHERE id = @id` |
- After a POST the action redirects (`RedirectToAction`), so refreshing the page does not repeat the operation.
- Show live: Categories (simplest), then Courses.

## 5. Validation and errors
- Data annotations on the model: `[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, `[Compare]`.
- `if (!ModelState.IsValid) return View(model);` shows the messages again; jQuery validation shows them before sending.
- Duplicates are checked with `SELECT COUNT(*)` before inserting (email, category name, enrolment);
  the UNIQUE keys in the database are the second protection.
- A category used by a course, or a user with data, cannot be deleted: the user gets a clear message.
- Messages after an operation: `TempData["Success"]` and `TempData["Error"]`, displayed in `_Layout.cshtml`.

## 6. Login and roles
- The password is stored as a SHA-256 hash (`Helpers.Hash`); the SQL script uses `SHA2('Pass@123', 256)`, the same value.
- Login creates a cookie with the user id, name and role.
- `[Authorize(Roles = "Instructor")]` blocks other roles. Ownership is checked in SQL
  (`WHERE InstructorId = @userId`, `WHERE LearnerId = @userId`).
- Limit to mention honestly: SHA-256 without salt is enough for this project; a real system would use ASP.NET Identity.

## 7. Where each SRS part is
| SRS | Controller |
|-----|------------|
| FR-1 accounts | Account, Users |
| FR-2 courses, modules, lessons | Courses, Modules, Lessons |
| FR-3 enrolment | Courses (browse, search), Enrollments |
| FR-4 self-paced learning | Study (+ `Helpers.GetProgress`) |
| FR-5 quizzes | Quizzes, Questions |
| FR-6 taking quizzes | TakeQuiz |
| FR-7 results, dashboard | Results, Home |
| FR-8 administration | Users, Categories, Courses, Quizzes |

## 8. Details you may be asked
- Progress % = completed lessons / all lessons x 100.
- Continue where you stopped: `Enrollments.LastLessonId` is updated each time a lesson is opened.
- Timer: the server computes the seconds left from `StartedAt`; JavaScript counts down and submits the form at 0.
  Answers that arrive more than 60 seconds late are refused.
- Grading: `TakeQuizController.Submit` compares each answer with `CorrectAnswer`. Short answers stay `NULL`
  until the instructor grades them (`ResultsController.Grade`).
- Answers and the attempt result are saved in one transaction, so a result is never half saved.
- ON DELETE CASCADE in the SQL removes modules, lessons, quizzes and enrolments when a course is deleted.
- Anti-forgery token on every POST form (`AutoValidateAntiforgeryToken` in `Program.cs`).

## 9. Not implemented
- FR-1.3 password reset by email: needs a mail server and a token column. An administrator can set a new password
  (Users > Edit) and a user can change his own (Profile).
- A changed role is applied at the next login.
