# Defense notes - why each piece is used (WLAMS, Vivance SHYAKA 27237)

## 1. The big picture (MVC)
- **Model** = data (classes in `Models/`, one per database table).
- **View** = what the user sees (Razor `.cshtml` files in `Views/`).
- **Controller** = the code that receives a request, talks to the database, and chooses the view.
- Flow of one request: browser -> route `/Courses/Details/3` -> `CoursesController.Details(3)` -> database
  (through `AppDbContext`) -> `Views/Courses/Details.cshtml` -> HTML back to the browser.
- The route pattern is in `Program.cs`: `{controller=Home}/{action=Index}/{id?}`.

## 2. Database connection (4 marks)
1. `appsettings.json` -> `ConnectionStrings:DefaultConnection` = server, port, database `wlams_27237`, user root.
2. `Program.cs` -> `AddDbContext<AppDbContext>(... UseMySQL(connectionString))` registers the connection.
3. `Data/AppDbContext.cs` -> one `DbSet<T>` per table. A DbSet is "the table as a C# list".
4. Each controller receives the context in its constructor (dependency injection) and keeps it in `_db`.
- **Why Entity Framework Core?** The guide allows "a suitable ORM". EF Core builds parameterized SQL itself,
  so user input is never concatenated into SQL (protection against SQL injection).
- Package used: `MySql.EntityFrameworkCore` (the EF Core provider for MySQL/MariaDB).

## 3. CRUD pattern (16 marks) - same in every controller
| Operation | Controller action | What happens |
|-----------|-------------------|--------------|
| Read (list) | `Index()` | `_db.X.ToListAsync()` then `return View(list)` |
| Create | `Create()` GET shows form, `Create(model)` POST saves | `_db.X.Add(model); SaveChangesAsync()` |
| Update | `Edit(id)` GET loads record, `Edit(id, model)` POST saves | change properties, `SaveChangesAsync()` |
| Delete | `Delete(id)` GET asks confirmation, `DeleteConfirmed(id)` POST deletes | `_db.X.Remove(x); SaveChangesAsync()` |
- GET vs POST: GET only shows a page, POST changes data. All changes are POST (safer).
- `async/await`: the database call runs without blocking the web server.
- After a POST we `RedirectToAction(...)` so a page refresh does not repeat the operation (Post-Redirect-Get).
- Example to show live: **Categories** (simplest full CRUD), then **Courses**.

## 4. Validation (4 marks)
- Rules are written on the model with data annotations: `[Required]`, `[StringLength]`, `[Range]`,
  `[EmailAddress]`, `[Compare]`.
- Server side: `if (!ModelState.IsValid) return View(model);` shows the messages again.
- Client side: `_ValidationScriptsPartial` (jQuery validation) shows the same messages before sending.
- Duplicates are checked in code: duplicate email (`Register`, `Users`), duplicate category name,
  double enrolment. The database also has UNIQUE keys as a second protection.
- Friendly errors: deleting a category used by a course, or a user who has data, is refused with a message.
- Feedback to the user: `TempData["Success"]` / `TempData["Error"]` shown in `_Layout.cshtml`.

## 5. Login and roles (SRS FR-1.x, NFR-2, NFR-3)
- Password is hashed with SHA-256 (`Helpers.Hash`); the SQL script stores the same hash. Plain passwords are never stored.
- Login creates a **cookie** holding id, name and role (`AccountController.SignInUser`).
- `[Authorize(Roles = "Instructor")]` on a controller or action blocks other roles (shows AccessDenied).
- Ownership: an instructor can only change his own courses (`InstructorId == User.GetUserId()`); a learner sees
  only his own results (`LearnerId == userId`).
- Honest limit: SHA-256 without salt is acceptable for a course project; a real system would use PBKDF2/BCrypt
  (ASP.NET Core Identity).

## 6. Where each SRS requirement lives
| Requirement | Where |
|-------------|-------|
| FR-1 accounts | `AccountController`, `UsersController` |
| FR-2 course management | `CoursesController`, `ModulesController`, `LessonsController` |
| FR-3 enrolment | `CoursesController.Index/Details`, `EnrollmentsController` |
| FR-4 self-paced learning | `StudyController`, `Helpers.GetProgress` |
| FR-5 quiz management | `QuizzesController`, `QuestionsController` |
| FR-6 taking quizzes | `TakeQuizController` (+ timer script in `Views/TakeQuiz/Take.cshtml`) |
| FR-7 results, dashboard | `ResultsController`, `HomeController` |
| FR-8 administration | `UsersController`, `CategoriesController`, `CoursesController`/`QuizzesController` (unpublish, delete) |

## 7. Pieces you may be asked about
- **Progress %** = completed lessons / all lessons of the course x 100 (`Helpers.GetProgress`).
- **Continue from last lesson**: `Enrollments.LastLessonId` is updated each time a lesson is opened.
- **Timer**: JavaScript counts down from the seconds left (computed on the server from `StartedAt`);
  at 0 it submits the form. The server also refuses answers that arrive more than 60 s after the limit.
- **Auto-grading**: `TakeQuizController.Submit` compares the answer with `CorrectAnswer`; short answers stay
  `MarksAwarded = NULL` until the instructor grades them in `ResultsController.Grade`.
- **Attempts**: one row in `Attempts` per try; allowed tries = `Quizzes.MaxAttempts`.
- **ON DELETE CASCADE** in the SQL: deleting a course removes its modules, lessons, quizzes and enrolments.
- **Anti-forgery token**: every POST form carries a hidden token (`AutoValidateAntiforgeryToken` in `Program.cs`).
- **ViewModel**: a small class built for one page (e.g. `RegisterViewModel`) when a page needs data that is
  not exactly one table.

## 8. Not implemented (and why)
- **FR-1.3 password reset by email**: needs an SMTP mail server and a reset-token column, which are outside
  the lecturer's guide. Administrators can set a new password for a user (Users > Edit), and users can
  change their own password in Profile.
- Roles in the cookie refresh at the next login (if the admin changes a role, the user logs in again).
