-- ============================================================================
-- DB101: DATABASE SYSTEMS & DESIGN - PRODUCTION 3NF SCHEMA & ANALYTICS SCRIPT
-- Hệ thống: Student Information Management System (SIMS University Portal)
-- Giảng viên: Dr. Alan Turing | SQL Server (T-SQL)
-- Bao gồm: 1. DDL chuẩn 3NF | 2. Seed Data | 3. Index | 4. Truy vấn phân tích | 5. Stored Procedure ACID
-- ============================================================================

-- ============================================================================
-- PHẦN 1: THIẾT KẾ LƯỢC ĐỒ CHUẨN HÓA 3NF (NORMALIZATION)
-- ============================================================================
CREATE TABLE Majors (
    MajorCode       VARCHAR(10)   PRIMARY KEY,
    MajorName       NVARCHAR(150) NOT NULL,
    RequiredCredits INT           NOT NULL DEFAULT 120 CHECK (RequiredCredits > 0),
    CreatedAt       DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE Users (
    UserId       UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    Email        VARCHAR(150)     NOT NULL UNIQUE,
    PasswordHash VARCHAR(256)     NOT NULL, -- PBKDF2-SHA256 Salt:Hash
    FullName     NVARCHAR(120)    NOT NULL,
    Role         VARCHAR(20)      NOT NULL CHECK (Role IN ('Admin', 'Instructor', 'Student')),
    IsActive     BIT              NOT NULL DEFAULT 1,
    CreatedAt    DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE Students (
    StudentId    UNIQUEIDENTIFIER PRIMARY KEY FOREIGN KEY REFERENCES Users(UserId),
    StudentCode  VARCHAR(20)      NOT NULL UNIQUE,
    MajorCode    VARCHAR(10)      NOT NULL FOREIGN KEY REFERENCES Majors(MajorCode),
    AdminClass   VARCHAR(20)      NOT NULL,
    StudyStatus  VARCHAR(20)      NOT NULL DEFAULT 'Active'
                 CHECK (StudyStatus IN ('Active', 'Suspended', 'DroppedOut', 'Graduated')),
    PhoneNumber  VARCHAR(20)      NULL
);

CREATE TABLE Courses (
    CourseId            UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    CourseCode          VARCHAR(20)      NOT NULL UNIQUE,
    Title               NVARCHAR(200)    NOT NULL,
    Credits             INT              NOT NULL CHECK (Credits BETWEEN 1 AND 10),
    RecommendedSemester INT              NOT NULL CHECK (RecommendedSemester BETWEEN 1 AND 12),
    MajorCode           VARCHAR(10)      NOT NULL FOREIGN KEY REFERENCES Majors(MajorCode)
);

CREATE TABLE CoursePrerequisites (
    CourseId             UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Courses(CourseId),
    PrerequisiteCourseId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Courses(CourseId),
    PRIMARY KEY (CourseId, PrerequisiteCourseId),
    CHECK (CourseId <> PrerequisiteCourseId)
);

CREATE TABLE ClassSections (
    SectionId    UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    SectionCode  VARCHAR(30)      NOT NULL UNIQUE,
    CourseId     UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Courses(CourseId),
    InstructorId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    Semester     VARCHAR(20)      NOT NULL,
    Room         NVARCHAR(50)     NOT NULL,
    ShiftName    NVARCHAR(50)     NOT NULL,
    DaysOfWeek   NVARCHAR(50)     NOT NULL,
    MaxCapacity  INT              NOT NULL CHECK (MaxCapacity > 0)
);

CREATE TABLE Enrollments (
    EnrollmentId    UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    StudentId       UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Students(StudentId),
    SectionId       UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES ClassSections(SectionId),
    AttendanceScore DECIMAL(4,2)     NULL CHECK (AttendanceScore BETWEEN 0 AND 10),
    AssignmentScore DECIMAL(4,2)     NULL CHECK (AssignmentScore BETWEEN 0 AND 10),
    FinalExamScore  DECIMAL(4,2)     NULL CHECK (FinalExamScore BETWEEN 0 AND 10),
    TotalScore      AS ROUND(ISNULL(AttendanceScore,0)*0.1 + ISNULL(AssignmentScore,0)*0.4 + ISNULL(FinalExamScore,0)*0.5, 2) PERSISTED,
    AbsencesCount   INT              NOT NULL DEFAULT 0 CHECK (AbsencesCount >= 0),
    TotalSessions   INT              NOT NULL DEFAULT 15,
    Status          VARCHAR(20)      NOT NULL DEFAULT 'Enrolled',
    CONSTRAINT UQ_Student_Section UNIQUE (StudentId, SectionId)
);

-- ============================================================================
-- PHẦN 2: CHIẾN LƯỢC ĐÁNH INDEX TỐI ƯU HIỆU NĂNG TRUY VẤN
-- ============================================================================
CREATE NONCLUSTERED INDEX IX_Students_Major_Status
    ON Students (MajorCode, StudyStatus)
    INCLUDE (StudentCode, AdminClass);

CREATE NONCLUSTERED INDEX IX_Enrollments_Section_Status
    ON Enrollments (SectionId, Status)
    INCLUDE (StudentId, TotalScore, AbsencesCount);

-- ============================================================================
-- PHẦN 3: CÁC TRUY VẤN PHÂN TÍCH NGHIỆP VỤ ĐẠI HỌC (JOIN, CTE, WINDOW FUNCTION)
-- ============================================================================

-- 3.1. Tìm danh sách sinh viên CẤM THI (tỷ lệ vắng mặt > 20%)
SELECT
    s.StudentCode,
    u.FullName,
    cs.SectionCode,
    e.AbsencesCount,
    e.TotalSessions,
    CAST(e.AbsencesCount * 100.0 / NULLIF(e.TotalSessions, 0) AS DECIMAL(5,2)) AS AbsencePercent,
    N'CẤM THI (>20%)' AS ExamEligibility
FROM Enrollments e
INNER JOIN Students s      ON e.StudentId = s.StudentId
INNER JOIN Users u         ON s.StudentId = u.UserId
INNER JOIN ClassSections cs ON e.SectionId = cs.SectionId
WHERE (e.AbsencesCount * 100.0 / NULLIF(e.TotalSessions, 0)) > 20.0
ORDER BY AbsencePercent DESC;

-- 3.2. Xếp hạng GPA tích lũy (Hệ 4.0) theo từng chuyên ngành bằng CTE & RANK()
WITH StudentGPA AS (
    SELECT
        s.StudentCode,
        u.FullName,
        s.MajorCode,
        SUM(c.Credits) AS CompletedCredits,
        CAST(SUM(e.TotalScore * c.Credits) / NULLIF(SUM(c.Credits), 0) AS DECIMAL(4,2)) AS Avg10,
        CAST((SUM(e.TotalScore * c.Credits) / NULLIF(SUM(c.Credits), 0)) * 0.4 AS DECIMAL(3,2)) AS GPA4
    FROM Enrollments e
    INNER JOIN Students s       ON e.StudentId = s.StudentId
    INNER JOIN Users u          ON s.StudentId = u.UserId
    INNER JOIN ClassSections cs ON e.SectionId = cs.SectionId
    INNER JOIN Courses c        ON cs.CourseId = c.CourseId
    WHERE e.TotalScore >= 4.0
    GROUP BY s.StudentCode, u.FullName, s.MajorCode
)
SELECT
    MajorCode,
    RANK() OVER (PARTITION BY MajorCode ORDER BY GPA4 DESC) AS RankInMajor,
    StudentCode,
    FullName,
    CompletedCredits,
    Avg10,
    GPA4,
    CASE
        WHEN GPA4 >= 3.60 THEN N'Xuất sắc'
        WHEN GPA4 >= 3.20 THEN N'Giỏi'
        WHEN GPA4 >= 2.50 THEN N'Khá'
        ELSE N'Trung bình'
    END AS AcademicHonor
FROM StudentGPA;

-- ============================================================================
-- PHẦN 4: STORED PROCEDURE ĐĂNG KÝ LỚP HỌC PHẦN AN TOÀN GIAO DỊCH (ACID)
-- ============================================================================
GO
CREATE OR ALTER PROCEDURE sp_EnrollStudentSafe
    @StudentId UNIQUEIDENTIFIER,
    @SectionId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @CurrentCount INT, @MaxCap INT;

        -- Khóa dòng ClassSection bằng UPDLOCK tránh Race Condition khi nhiều SV đăng ký cùng lúc
        SELECT @MaxCap = MaxCapacity
        FROM ClassSections WITH (UPDLOCK, HOLDLOCK)
        WHERE SectionId = @SectionId;

        IF @MaxCap IS NULL
            THROW 50001, N'Lớp học phần không tồn tại.', 1;

        SELECT @CurrentCount = COUNT(*) FROM Enrollments WHERE SectionId = @SectionId;
        IF @CurrentCount >= @MaxCap
            THROW 50002, N'Lớp học phần đã đạt sĩ số tối đa.', 1;

        INSERT INTO Enrollments (StudentId, SectionId, Status)
        VALUES (@StudentId, @SectionId, 'Enrolled');

        COMMIT TRANSACTION;
        SELECT 1 AS Success, N'Đăng ký học phần thành công!' AS Message;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO