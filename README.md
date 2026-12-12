# WLAMS - Web-Based Learning and Assessment Management System
Student: Vivance SHYAKA - ID 27237
ASP.NET Core MVC (.NET 10) + Entity Framework Core + MariaDB/MySQL (XAMPP)

## Run it (short version)
1. XAMPP Control Panel: Start **Apache** and **MySQL**.
2. phpMyAdmin (http://localhost/phpmyadmin) -> Import -> `Database/WLAMS_Database.sql`.
3. Open `WLAMS.sln` in Visual Studio -> press **F5** (profile "https").

## Test accounts (password for all: `Pass@123`)
| Role          | Email                  |
|---------------|------------------------|
| Administrator | admin@wlams.com        |
| Instructor    | instructor@wlams.com   |
| Learner       | alice@wlams.com        |
| Learner       | bob@wlams.com          |

## Folder map
- `Models/`      one class per table + `ViewModels.cs` (data carried between controller and view)
- `Data/`        `AppDbContext.cs` (database connection), `Helpers.cs` (password hash, progress %)
- `Controllers/` one controller per feature (Account, Users, Categories, Courses, Modules, Lessons,
                 Enrollments, Study, Quizzes, Questions, TakeQuiz, Results, Home)
- `Views/`       Razor pages, one folder per controller; `Shared/_Layout.cshtml` = menu and page frame
- `Program.cs`   start-up: MVC, database, login cookie, routing
- `appsettings.json` connection string
- `Database/`    the SQL script

## Git history = one commit per requirement
Run `git log --oneline` to see them.
