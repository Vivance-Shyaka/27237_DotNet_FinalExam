# WLAMS - Web-Based Learning and Assessment Management System
Vivance SHYAKA - 27237
ASP.NET Core MVC (.NET 10), C#, MySql.Data (ADO.NET), MariaDB/MySQL on XAMPP

## Run
1. XAMPP Control Panel: start Apache and MySQL.
2. phpMyAdmin: Import `Database/WLAMS_Database.sql` (creates the database `wlams_27237`).
3. Open `WLAMS.sln` in Visual Studio and press F5 (profile "https").

## Test accounts (password `Pass@123`)
| Role          | Email                |
|---------------|----------------------|
| Administrator | admin@wlams.com      |
| Instructor    | instructor@wlams.com |
| Learner       | alice@wlams.com      |
| Learner       | bob@wlams.com        |

## Structure
- `Models/`      table classes, validation rules, view models
- `Data/`        `DbConnectionFactory` (opens the connection), `Db` (runs the SQL commands),
                 `Mappers` (row to object), `Helpers` (password hash, progress %)
- `Controllers/` one controller per feature
- `Views/`       Razor pages; `Shared/_Layout.cshtml` is the menu and page frame
- `appsettings.json` connection string
- `Database/`    SQL script

`git log --oneline` shows the commits.
