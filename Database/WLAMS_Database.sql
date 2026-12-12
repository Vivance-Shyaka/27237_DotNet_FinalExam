/* =====================================================================
   WLAMS - Web-Based Learning and Assessment Management System
   Student : Vivance SHYAKA   ID: 27237
   Database: wlams_27237      Server: MariaDB / MySQL (XAMPP)
   How to use: phpMyAdmin -> Import tab -> choose this file -> Import.
   It creates the database, the tables and the sample data.
   ===================================================================== */

-- Step 1: create the database (only if it does not exist yet)
CREATE DATABASE IF NOT EXISTS wlams_27237
    CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci;
USE wlams_27237;

-- Step 2: drop old tables (so the script can be run again)
SET FOREIGN_KEY_CHECKS = 0;
DROP TABLE IF EXISTS Answers;
DROP TABLE IF EXISTS Attempts;
DROP TABLE IF EXISTS Questions;
DROP TABLE IF EXISTS Quizzes;
DROP TABLE IF EXISTS LessonProgress;
DROP TABLE IF EXISTS Enrollments;
DROP TABLE IF EXISTS Lessons;
DROP TABLE IF EXISTS Modules;
DROP TABLE IF EXISTS Courses;
DROP TABLE IF EXISTS Categories;
DROP TABLE IF EXISTS Users;
DROP TABLE IF EXISTS Roles;
SET FOREIGN_KEY_CHECKS = 1;

/* ---------------------------------------------------------------------
   Step 3: tables
   PRIMARY KEY = unique id of each row
   FOREIGN KEY = link to a row in another table (relationship)
   UNIQUE      = stops duplicates (e.g. two users with the same email)
   --------------------------------------------------------------------- */

-- FR-1.5 / FR-8.2 : the three roles of the SRS
CREATE TABLE Roles (
    RoleId   INT AUTO_INCREMENT PRIMARY KEY,
    RoleName VARCHAR(30) NOT NULL UNIQUE          -- Learner, Instructor, Administrator
);

-- FR-1.x / FR-8.1 : all people who use the system
CREATE TABLE Users (
    UserId       INT AUTO_INCREMENT PRIMARY KEY,
    FullName     VARCHAR(100) NOT NULL,
    Email        VARCHAR(100) NOT NULL UNIQUE,    -- UNIQUE = no duplicate accounts
    PasswordHash VARCHAR(64)  NOT NULL,           -- NFR-2: password stored hashed (SHA-256), never plain text
    RoleId       INT NOT NULL,
    IsActive     TINYINT(1) NOT NULL DEFAULT 1,   -- FR-8.1: deactivate a user
    CreatedAt    DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES Roles(RoleId)
);

-- FR-8.3 : course categories managed by the Administrator
CREATE TABLE Categories (
    CategoryId   INT AUTO_INCREMENT PRIMARY KEY,
    CategoryName VARCHAR(80) NOT NULL UNIQUE,
    Description  VARCHAR(300) NULL
);

-- FR-2.1 / FR-2.4 : courses created by instructors
CREATE TABLE Courses (
    CourseId     INT AUTO_INCREMENT PRIMARY KEY,
    Title        VARCHAR(150) NOT NULL,
    Description  VARCHAR(1000) NOT NULL,
    CategoryId   INT NOT NULL,
    InstructorId INT NOT NULL,
    IsPublished  TINYINT(1) NOT NULL DEFAULT 0,   -- only published courses are visible to learners
    CreatedAt    DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Courses_Categories FOREIGN KEY (CategoryId)   REFERENCES Categories(CategoryId),
    CONSTRAINT FK_Courses_Users      FOREIGN KEY (InstructorId) REFERENCES Users(UserId)
);

-- FR-2.2 : a course has modules
CREATE TABLE Modules (
    ModuleId  INT AUTO_INCREMENT PRIMARY KEY,
    CourseId  INT NOT NULL,
    Title     VARCHAR(150) NOT NULL,
    SortOrder INT NOT NULL DEFAULT 1,
    CONSTRAINT FK_Modules_Courses FOREIGN KEY (CourseId) REFERENCES Courses(CourseId) ON DELETE CASCADE
);

-- FR-2.2 : a module has lessons (text, video or document)
CREATE TABLE Lessons (
    LessonId   INT AUTO_INCREMENT PRIMARY KEY,
    ModuleId   INT NOT NULL,
    Title      VARCHAR(150) NOT NULL,
    LessonType VARCHAR(20) NOT NULL,
    Content    TEXT NOT NULL,                     -- the text, or the link of the video / document
    SortOrder  INT NOT NULL DEFAULT 1,
    CONSTRAINT CK_Lessons_Type CHECK (LessonType IN ('Text','Video','Document')),
    CONSTRAINT FK_Lessons_Modules FOREIGN KEY (ModuleId) REFERENCES Modules(ModuleId) ON DELETE CASCADE
);

-- FR-3.3 / FR-4.4 : a learner enrols in a course
CREATE TABLE Enrollments (
    EnrollmentId INT AUTO_INCREMENT PRIMARY KEY,
    CourseId     INT NOT NULL,
    LearnerId    INT NOT NULL,
    EnrolledAt   DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    LastLessonId INT NULL,                        -- the last lesson opened ("continue where you stopped")
    CONSTRAINT FK_Enrollments_Courses FOREIGN KEY (CourseId)     REFERENCES Courses(CourseId) ON DELETE CASCADE,
    CONSTRAINT FK_Enrollments_Users   FOREIGN KEY (LearnerId)    REFERENCES Users(UserId),
    CONSTRAINT FK_Enrollments_Lessons FOREIGN KEY (LastLessonId) REFERENCES Lessons(LessonId) ON DELETE SET NULL,
    CONSTRAINT UQ_Enrollment UNIQUE (CourseId, LearnerId)      -- a learner cannot enrol twice
);

-- FR-4.2 / FR-4.3 : lessons marked complete (used to compute the progress %)
CREATE TABLE LessonProgress (
    ProgressId   INT AUTO_INCREMENT PRIMARY KEY,
    EnrollmentId INT NOT NULL,
    LessonId     INT NOT NULL,
    CompletedAt  DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Progress_Enrollments FOREIGN KEY (EnrollmentId) REFERENCES Enrollments(EnrollmentId) ON DELETE CASCADE,
    CONSTRAINT FK_Progress_Lessons     FOREIGN KEY (LessonId)     REFERENCES Lessons(LessonId) ON DELETE CASCADE,
    CONSTRAINT UQ_Progress UNIQUE (EnrollmentId, LessonId)
);

-- FR-5.1 / FR-5.4 / FR-5.5 : quizzes of a course
CREATE TABLE Quizzes (
    QuizId           INT AUTO_INCREMENT PRIMARY KEY,
    CourseId         INT NOT NULL,
    Title            VARCHAR(150) NOT NULL,
    TimeLimitMinutes INT NULL,                    -- NULL = no time limit
    PassingMark      INT NOT NULL,
    MaxAttempts      INT NOT NULL DEFAULT 1,
    IsPublished      TINYINT(1) NOT NULL DEFAULT 0,
    CONSTRAINT FK_Quizzes_Courses FOREIGN KEY (CourseId) REFERENCES Courses(CourseId) ON DELETE CASCADE
);

-- FR-5.2 / FR-5.3 : questions (multiple-choice, true/false, short-answer)
CREATE TABLE Questions (
    QuestionId    INT AUTO_INCREMENT PRIMARY KEY,
    QuizId        INT NOT NULL,
    QuestionText  VARCHAR(500) NOT NULL,
    QuestionType  VARCHAR(20) NOT NULL,
    OptionA       VARCHAR(200) NULL,              -- only used by multiple-choice
    OptionB       VARCHAR(200) NULL,
    OptionC       VARCHAR(200) NULL,
    OptionD       VARCHAR(200) NULL,
    CorrectAnswer VARCHAR(200) NULL,              -- A/B/C/D, True/False, or NULL for short-answer (graded by hand)
    Marks         INT NOT NULL DEFAULT 1,
    CONSTRAINT CK_Questions_Type CHECK (QuestionType IN ('MultipleChoice','TrueFalse','ShortAnswer')),
    CONSTRAINT FK_Questions_Quizzes FOREIGN KEY (QuizId) REFERENCES Quizzes(QuizId) ON DELETE CASCADE
);

-- FR-6.x : one attempt = one time a learner takes a quiz
CREATE TABLE Attempts (
    AttemptId     INT AUTO_INCREMENT PRIMARY KEY,
    QuizId        INT NOT NULL,
    LearnerId     INT NOT NULL,
    StartedAt     DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    SubmittedAt   DATETIME NULL,                  -- NULL = still in progress
    Score         INT NULL,
    Passed        TINYINT(1) NULL,
    IsFullyGraded TINYINT(1) NOT NULL DEFAULT 0,  -- 0 while short answers wait for the instructor (FR-7.2)
    CONSTRAINT FK_Attempts_Quizzes FOREIGN KEY (QuizId)    REFERENCES Quizzes(QuizId) ON DELETE CASCADE,
    CONSTRAINT FK_Attempts_Users   FOREIGN KEY (LearnerId) REFERENCES Users(UserId)
);

-- FR-6.6 / FR-7.2 : the answer given to each question
CREATE TABLE Answers (
    AnswerId     INT AUTO_INCREMENT PRIMARY KEY,
    AttemptId    INT NOT NULL,
    QuestionId   INT NOT NULL,
    AnswerText   VARCHAR(500) NULL,
    MarksAwarded INT NULL,                        -- NULL = short answer not graded yet
    CONSTRAINT FK_Answers_Attempts  FOREIGN KEY (AttemptId)  REFERENCES Attempts(AttemptId) ON DELETE CASCADE,
    CONSTRAINT FK_Answers_Questions FOREIGN KEY (QuestionId) REFERENCES Questions(QuestionId) ON DELETE CASCADE
);

/* ---------------------------------------------------------------------
   Step 4: sample data for testing
   Every sample user has the password:  Pass@123
   (stored as a SHA-256 hash, the same way the application will do it)
   --------------------------------------------------------------------- */

INSERT INTO Roles (RoleName) VALUES ('Learner'), ('Instructor'), ('Administrator');
-- RoleId: 1 = Learner, 2 = Instructor, 3 = Administrator

INSERT INTO Users (FullName, Email, PasswordHash, RoleId) VALUES
 ('System Admin',       'admin@wlams.com',      SHA2('Pass@123', 256), 3),
 ('Patrick Instructor', 'instructor@wlams.com', SHA2('Pass@123', 256), 2),
 ('Alice Learner',      'alice@wlams.com',      SHA2('Pass@123', 256), 1),
 ('Bob Learner',        'bob@wlams.com',        SHA2('Pass@123', 256), 1);
-- UserId: 1 admin, 2 instructor, 3 Alice, 4 Bob

INSERT INTO Categories (CategoryName, Description) VALUES
 ('Programming', 'Courses about writing software'),
 ('Databases',   'Courses about storing and querying data'),
 ('Networking',  'Courses about computer networks');

INSERT INTO Courses (Title, Description, CategoryId, InstructorId, IsPublished) VALUES
 ('Introduction to C#', 'Learn the basics of the C# language: variables, conditions, loops and methods.', 1, 2, 1),
 ('SQL for Beginners',  'Learn to create tables and write SELECT, INSERT, UPDATE and DELETE statements.', 2, 2, 1),
 ('Computer Networks',  'A draft course that is not visible to learners yet.',                           3, 2, 0);
-- CourseId: 1 C#, 2 SQL, 3 Networks (unpublished)

INSERT INTO Modules (CourseId, Title, SortOrder) VALUES
 (1, 'Getting Started', 1),
 (1, 'Control Flow',    2),
 (2, 'Tables and Data', 1);
-- ModuleId: 1, 2 (C#), 3 (SQL)

INSERT INTO Lessons (ModuleId, Title, LessonType, Content, SortOrder) VALUES
 (1, 'What is C#?',        'Text',     'C# is a modern, object-oriented language created by Microsoft. It is used to build web, desktop and mobile applications.', 1),
 (1, 'Your first program', 'Text',     'Every C# program starts in the Main method. Console.WriteLine prints text on the screen.', 2),
 (2, 'If and else',        'Text',     'The if statement runs code only when a condition is true. else runs when it is false.', 1),
 (2, 'Loops (video)',      'Video',    'https://www.youtube.com/watch?v=GhQdlIFylQ8', 2),
 (3, 'Creating a table',   'Text',     'CREATE TABLE defines the columns, data types and the primary key of a table.', 1),
 (3, 'SQL cheat sheet',    'Document', 'https://www.w3schools.com/sql/sql_quickref.asp', 2);
-- LessonId 1-4 belong to the C# course, 5-6 to the SQL course

INSERT INTO Enrollments (CourseId, LearnerId, LastLessonId) VALUES
 (1, 3, 2),      -- Alice in C#, last opened lesson 2
 (2, 3, NULL),   -- Alice in SQL
 (1, 4, NULL);   -- Bob in C#

INSERT INTO LessonProgress (EnrollmentId, LessonId) VALUES
 (1, 1),
 (1, 2);         -- Alice completed 2 of 4 lessons of C# = 50 %

INSERT INTO Quizzes (CourseId, Title, TimeLimitMinutes, PassingMark, MaxAttempts, IsPublished) VALUES
 (1, 'C# Basics Quiz', 10, 5, 2, 1);
-- QuizId 1

INSERT INTO Questions (QuizId, QuestionText, QuestionType, OptionA, OptionB, OptionC, OptionD, CorrectAnswer, Marks) VALUES
 (1, 'Which company created C#?',                                   'MultipleChoice', 'Google', 'Microsoft', 'Apple', 'Oracle', 'B', 2),
 (1, 'Which method is the starting point of a C# program?',         'MultipleChoice', 'Start', 'Run', 'Main', 'Begin', 'C', 2),
 (1, 'The "if" statement runs code only when a condition is true.', 'TrueFalse',      NULL, NULL, NULL, NULL, 'True', 1),
 (1, 'In your own words, what is a loop?',                          'ShortAnswer',    NULL, NULL, NULL, NULL, NULL, 5);

-- One finished attempt of Alice (short answer still waiting for the instructor)
INSERT INTO Attempts (QuizId, LearnerId, StartedAt, SubmittedAt, Score, Passed, IsFullyGraded) VALUES
 (1, 3, DATE_SUB(NOW(), INTERVAL 30 MINUTE), DATE_SUB(NOW(), INTERVAL 22 MINUTE), 5, 0, 0);
-- AttemptId 1

INSERT INTO Answers (AttemptId, QuestionId, AnswerText, MarksAwarded) VALUES
 (1, 1, 'B', 2),
 (1, 2, 'C', 2),
 (1, 3, 'True', 1),
 (1, 4, 'A loop repeats a block of code many times.', NULL);

-- Step 5: quick check - you should see 3 roles, 4 users, 3 courses ...
SELECT 'Roles' AS TableName, COUNT(*) AS Total FROM Roles
UNION ALL SELECT 'Users', COUNT(*) FROM Users
UNION ALL SELECT 'Categories', COUNT(*) FROM Categories
UNION ALL SELECT 'Courses', COUNT(*) FROM Courses
UNION ALL SELECT 'Modules', COUNT(*) FROM Modules
UNION ALL SELECT 'Lessons', COUNT(*) FROM Lessons
UNION ALL SELECT 'Enrollments', COUNT(*) FROM Enrollments
UNION ALL SELECT 'Quizzes', COUNT(*) FROM Quizzes
UNION ALL SELECT 'Questions', COUNT(*) FROM Questions;
