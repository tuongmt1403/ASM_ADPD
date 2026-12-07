using System.Security.Claims;
using StudentManagement.Factories;
using StudentManagement.Models.DTOs.Auth;
using StudentManagement.Models.DTOs.Course;
using StudentManagement.Models.DTOs.Enrollment;
using StudentManagement.Models.DTOs.User;
using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;
using StudentManagement.Repositories;
using StudentManagement.Security;
using StudentManagement.Services;
using StudentManagement.Strategies;

namespace StudentManagement.Tests;

public static class ArchitectureTestSuite
{
    public static async Task<int> RunAllTestsAsync(IServiceProvider services)
    {
        Console.WriteLine("\n===============================================================================");
        Console.WriteLine(" [SIMS] RUNNING AUTOMATED ARCHITECTURE, SOLID & DESIGN PATTERNS TEST SUITE");
        Console.WriteLine("===============================================================================\n");

        int passed = 0;
        int failed = 0;

        void Assert(bool condition, string testName, string? details = null)
        {
            if (condition)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.Write("[PASS] ");
                Console.ResetColor();
                Console.WriteLine(testName);
                if (details != null) Console.WriteLine($"       -> {details}");
                passed++;
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.Write("[FAIL] ");
                Console.ResetColor();
                Console.WriteLine(testName);
                if (details != null) Console.WriteLine($"       -> {details}");
                failed++;
            }
        }

        try
        {
            using var scope = services.CreateScope();
            var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
            var userService = scope.ServiceProvider.GetRequiredService<IUserService>();
            var courseService = scope.ServiceProvider.GetRequiredService<ICourseService>();
            var enrollmentService = scope.ServiceProvider.GetRequiredService<IEnrollmentService>();
            var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();
            var userRepo = scope.ServiceProvider.GetRequiredService<IUserRepository>();

            // TEST 1: Default Admin Seeding
            Console.WriteLine("--- Requirement 1: Default Admin Seeding ---");
            var adminUser = await userRepo.GetByEmailAsync("admin@gmail.com");
            Assert(adminUser != null && adminUser.Role == UserRole.Admin, 
                "Admin account 'admin@gmail.com' is automatically seeded",
                $"Admin ID: {adminUser?.Id}, Role: {adminUser?.Role}");

            // TEST 2: JWT Login for Admin
            Console.WriteLine("\n--- Requirement 4: JWT Authentication ---");
            var loginResult = await authService.LoginAsync(new LoginRequestDto
            {
                Email = "admin@gmail.com",
                Password = "123456"
            });
            Assert(loginResult.Success && !string.IsNullOrEmpty(loginResult.Data?.Token),
                "Admin logs in with 'admin@gmail.com / 123456' and receives JWT Token",
                $"Token: {loginResult.Data?.Token[..30]}...");

            // TEST 3: JWT Claims & RBAC Validation
            var principal = tokenService.ValidateToken(loginResult.Data!.Token);
            var roleClaim = principal?.FindFirst(ClaimTypes.Role)?.Value;
            Assert(principal != null && roleClaim == "Admin",
                "JWT Token validation confirms 'Admin' Role claim",
                $"Role Claim: '{roleClaim}'");

            // TEST 4: Invalid Password Rejection
            var invalidLogin = await authService.LoginAsync(new LoginRequestDto
            {
                Email = "admin@gmail.com",
                Password = "WrongPassword999"
            });
            Assert(!invalidLogin.Success, "Login rejected for invalid password (PBKDF2 SHA256 verification)");

            // TEST 5: Requirement 2 - Admin creates Role
            Console.WriteLine("\n--- Requirement 2: Admin Creates Roles & Users ---");
            var roleResult = await userService.CreateRoleAsync(new CreateRoleDto
            {
                Name = "AcademicAffairs",
                Description = "Manages syllabus and curriculum scheduling",
                Permissions = ["curriculum.manage", "reports.view"]
            });
            Assert(roleResult.Success && roleResult.Data?.Name == "AcademicAffairs",
                "Admin creates new Role 'AcademicAffairs' dynamically",
                $"Role: {roleResult.Data?.Name} - {roleResult.Data?.Description}");

            // TEST 6: Factory Pattern - Admin creates Student User
            var studentResult = await userService.CreateUserAsync(new CreateUserDto
            {
                Email = "student.test@university.edu",
                Password = "Password123!",
                FullName = "Le Thi Huong",
                Role = UserRole.Student,
                StudentCode = "STU2026888",
                Major = "Information Systems",
                AcademicYear = "2024-2028"
            });
            Assert(studentResult.Success && studentResult.Data?.StudentCode == "STU2026888",
                "Admin creates Student user using UserFactory (Factory Pattern)",
                $"Created: {studentResult.Data?.FullName} ({studentResult.Data?.StudentCode})");

            // TEST 7: Admin creates Course
            Console.WriteLine("\n--- Functional Requirement: Course Management ---");
            var courseResult = await courseService.CreateCourseAsync(new CreateCourseDto
            {
                CourseCode = "APDP202",
                Title = "Enterprise Design Patterns & Clean Architecture",
                Description = "Advanced study of GoF design patterns, SOLID principles, and microservice patterns.",
                Credits = 4,
                MaxCapacity = 2
            });
            Assert(courseResult.Success && courseResult.Data?.CourseCode == "APDP202",
                "Admin creates new Course 'APDP202'",
                $"Course: {courseResult.Data?.CourseCode} - {courseResult.Data?.Title}");

            // TEST 8: Requirement 3 - Admin enrolls Student into Course
            Console.WriteLine("\n--- Requirement 3: Admin Enrolls Student into Course ---");
            var studentId = studentResult.Data!.Id;
            var courseId = courseResult.Data!.Id;

            var enrollResult = await enrollmentService.EnrollStudentAsync(new EnrollStudentDto
            {
                StudentId = studentId,
                CourseId = courseId,
                Remarks = "Mandatory course in curriculum"
            });
            Assert(enrollResult.Success,
                "Admin successfully enrolls student into course",
                $"Enrollment Message: {enrollResult.Message}");

            // TEST 9: Strategy Pattern - Duplicate Enrollment Prevention
            Console.WriteLine("\n--- Strategy Pattern Validation ---");
            var dupEnrollResult = await enrollmentService.EnrollStudentAsync(new EnrollStudentDto
            {
                StudentId = studentId,
                CourseId = courseId,
                Remarks = "Duplicate enrollment attempt"
            });
            Assert(!dupEnrollResult.Success && dupEnrollResult.Message.Contains("already enrolled"),
                "DuplicateEnrollmentStrategy successfully blocks duplicate enrollment",
                $"Strategy Response: {dupEnrollResult.Message}");

            // TEST 10: Strategy Pattern - Course Capacity Enforcement
            // Enroll second student (reaches capacity = 2)
            var seededStudent = await userRepo.GetByEmailAsync("student@gmail.com");
            await enrollmentService.EnrollStudentAsync(new EnrollStudentDto
            {
                StudentId = seededStudent!.Id,
                CourseId = courseId,
                Remarks = "Second student"
            });

            // Try to enroll third student into full course
            var thirdStudent = await userService.CreateUserAsync(new CreateUserDto
            {
                Email = "third.student@university.edu",
                Password = "Password123!",
                FullName = "Tran Van C",
                Role = UserRole.Student,
                StudentCode = "STU2026777"
            });

            var fullCourseEnroll = await enrollmentService.EnrollStudentAsync(new EnrollStudentDto
            {
                StudentId = thirdStudent.Data!.Id,
                CourseId = courseId,
                Remarks = "Over capacity attempt"
            });
            Assert(!fullCourseEnroll.Success && fullCourseEnroll.Message.Contains("full"),
                "CourseCapacityStrategy blocks enrollment when course reaches max capacity",
                $"Strategy Response: {fullCourseEnroll.Message}");

            // TEST 11: Student views their enrolled courses
            var myEnrollments = await enrollmentService.GetEnrollmentsByStudentAsync(studentId);
            Assert(myEnrollments.Success && myEnrollments.Data?.Count == 1,
                "Student retrieves list of their enrolled courses",
                $"Enrolled in: {myEnrollments.Data?[0].CourseCode} - {myEnrollments.Data?[0].CourseTitle}");

            Console.WriteLine("\n===============================================================================");
            Console.ForegroundColor = failed == 0 ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($" RESULTS: {passed} PASSED, {failed} FAILED (TOTAL: {passed + failed})");
            Console.ResetColor();
            Console.WriteLine("===============================================================================\n");

            return failed == 0 ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[CRITICAL ERROR] Test suite crashed: {ex}");
            Console.ResetColor();
            return 1;
        }
    }
}
