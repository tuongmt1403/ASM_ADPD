using StudentManagement.Models.Entities;
using StudentManagement.Models.Enums;
using StudentManagement.Repositories;
using StudentManagement.Security;

namespace StudentManagement.Data;

/// <summary>
/// Seeds initial default data into the system, including default Super Admin: admin@gmail.com / 123456.
/// </summary>
public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var userRepository = serviceProvider.GetRequiredService<IUserRepository>();
        var courseRepository = serviceProvider.GetRequiredService<ICourseRepository>();
        var enrollmentRepository = serviceProvider.GetRequiredService<IEnrollmentRepository>();
        var majorRepository = serviceProvider.GetRequiredService<IMajorRepository>();
        var sectionRepository = serviceProvider.GetRequiredService<IClassSectionRepository>();
        var notifRepository = serviceProvider.GetRequiredService<INotificationRepository>();
        var announcementRepository = serviceProvider.GetRequiredService<IAnnouncementRepository>();
        var examRepository = serviceProvider.GetRequiredService<IExamScheduleRepository>();
        var tuitionRepository = serviceProvider.GetRequiredService<ITuitionFeeRepository>();
        var materialRepository = serviceProvider.GetRequiredService<ICourseMaterialRepository>();
        var conductRepository = serviceProvider.GetRequiredService<IConductScoreRepository>();
        var passwordHasher = serviceProvider.GetRequiredService<IPasswordHasher>();
        var config = serviceProvider.GetRequiredService<IConfiguration>();

        // 1. Seed Majors
        var existingMajor = await majorRepository.GetByCodeAsync("SE");
        if (existingMajor == null)
        {
            await majorRepository.AddAsync(new Major("SE", "Software Engineering", "Kỹ thuật phần mềm & Kiến trúc hệ thống Clean Code", 120));
            await majorRepository.AddAsync(new Major("GD", "Graphic Design", "Thiết kế đồ họa số & UI/UX Design", 115));
            await majorRepository.AddAsync(new Major("BM", "Business Management", "Quản trị kinh doanh & Phân tích dữ liệu", 120));
        }

        // 2. Seed Default Admin: admin@gmail.com / 123456
        var adminEmail = config["DefaultAdmin:Email"] ?? "admin@gmail.com";
        var adminPassword = config["DefaultAdmin:Password"] ?? "123456";
        var adminName = config["DefaultAdmin:FullName"] ?? "System Administrator";

        var existingAdmin = await userRepository.GetByEmailAsync(adminEmail);
        Guid adminId;
        if (existingAdmin == null)
        {
            var admin = new AdminUser(
                email: adminEmail,
                passwordHash: passwordHasher.HashPassword(adminPassword),
                fullName: adminName,
                department: "University Central Administration"
            )
            {
                PhoneNumber = "0901234567"
            };
            await userRepository.AddAsync(admin);
            adminId = admin.Id;
        }
        else
        {
            adminId = existingAdmin.Id;
        }

        // 3. Seed Sample Instructor: instructor@gmail.com / 123456
        var instructorEmail = "instructor@gmail.com";
        var existingInstructor = await userRepository.GetByEmailAsync(instructorEmail);
        Guid instructorId;
        if (existingInstructor == null)
        {
            var instructor = new InstructorUser(
                email: instructorEmail,
                passwordHash: passwordHasher.HashPassword("123456"),
                fullName: "Dr. Alan Turing",
                faculty: "Faculty of Computer Science",
                academicDegree: "PhD in Software Engineering"
            )
            {
                PhoneNumber = "0912345678"
            };
            await userRepository.AddAsync(instructor);
            instructorId = instructor.Id;
        }
        else
        {
            instructorId = existingInstructor.Id;
        }

        // 4. Seed Sample Student: student@gmail.com / 123456 (STU2026001)
        var studentEmail = "student@gmail.com";
        var existingStudent = await userRepository.GetByEmailAsync(studentEmail);
        Guid studentId;
        StudentUser studentUser;
        if (existingStudent == null)
        {
            studentUser = new StudentUser(
                email: studentEmail,
                passwordHash: passwordHasher.HashPassword("123456"),
                fullName: "Nguyen Van A",
                studentCode: "STU2026001",
                major: "Software Engineering",
                academicYear: "2024-2028",
                dateOfBirth: new DateTime(2004, 5, 15)
            )
            {
                PhoneNumber = "0987654321",
                PersonalEmail = "nguyenvana.personal@gmail.com",
                Address = "123 Cau Giay, Hanoi",
                AdminClass = "SE1801",
                StudyStatus = "Active",
                GPA = 3.6,
                TotalCompletedCredits = 15
            };
            await userRepository.AddAsync(studentUser);
            studentId = studentUser.Id;
        }
        else
        {
            studentId = existingStudent.Id;
            studentUser = (StudentUser)existingStudent;
        }

        // Seed 2nd Student
        var stu2Email = "student2@gmail.com";
        if (await userRepository.GetByEmailAsync(stu2Email) == null)
        {
            var s2 = new StudentUser(
                email: stu2Email,
                passwordHash: passwordHasher.HashPassword("123456"),
                fullName: "Tran Thi Bich",
                studentCode: "STU2026002",
                major: "Software Engineering",
                academicYear: "2024-2028"
            )
            {
                PhoneNumber = "0977889900",
                AdminClass = "SE1801",
                StudyStatus = "Active",
                GPA = 3.8
            };
            await userRepository.AddAsync(s2);
        }

        // Seed additional realistic students across majors (SE, GD, BM)
        var extraStudents = new[]
        {
            ("student3@gmail.com", "Le Hoang Minh", "STU2026003", "Graphic Design", "GD1801", "Active", 3.25),
            ("student4@gmail.com", "Pham Quoc Bao", "STU2026004", "Business Management", "BM1801", "Active", 2.95),
            ("student5@gmail.com", "Vu Thao Linh", "STU2026005", "Software Engineering", "SE1802", "Suspended", 2.60)
        };
        foreach (var (em, fn, sc, mj, cls, st, gpa) in extraStudents)
        {
            if (await userRepository.GetByEmailAsync(em) == null)
            {
                await userRepository.AddAsync(new StudentUser(em, passwordHasher.HashPassword("123456"), fn, sc, mj, "2024-2028")
                {
                    AdminClass = cls,
                    StudyStatus = st,
                    GPA = gpa,
                    PhoneNumber = "0912345678"
                });
            }
        }

        // 5. Seed Sample Courses with Prerequisites & Semesters
        var existingProg = await courseRepository.GetByCourseCodeAsync("PROG101");
        Guid progCourseId;
        if (existingProg == null)
        {
            var prog = new Course("PROG101", "Programming Fundamentals with C#", "Nhập môn lập trình, cấu trúc điều khiển, mảng và hướng đối tượng cơ bản.", 3, 40, instructorId, "Dr. Alan Turing")
            {
                RecommendedSemester = 1,
                MajorCode = "SE"
            };
            await courseRepository.AddAsync(prog);
            progCourseId = prog.Id;
        }
        else
        {
            progCourseId = existingProg.Id;
        }

        var existingCourse = await courseRepository.GetByCourseCodeAsync("APDP101");
        Guid apdpCourseId;
        if (existingCourse == null)
        {
            var course1 = new Course(
                courseCode: "APDP101",
                title: "Advanced Programming & Design Patterns",
                description: "Deep dive into OOP, SOLID principles, Clean Code architecture, and Design Patterns with C#.",
                credits: 4,
                maxCapacity: 35,
                instructorId: instructorId,
                instructorName: "Dr. Alan Turing"
            )
            {
                RecommendedSemester = 2,
                MajorCode = "SE",
                PrerequisiteCodes = new List<string> { "PROG101" }
            };
            await courseRepository.AddAsync(course1);
            apdpCourseId = course1.Id;

            var course2 = new Course(
                courseCode: "SE201",
                title: "Software Engineering Project Management",
                description: "Agile methodologies, CI/CD, system modeling with UML and clean architecture.",
                credits: 3,
                maxCapacity: 40,
                instructorId: instructorId,
                instructorName: "Dr. Alan Turing"
            )
            {
                RecommendedSemester = 3,
                MajorCode = "SE",
                PrerequisiteCodes = new List<string> { "APDP101" }
            };
            await courseRepository.AddAsync(course2);

            var course3 = new Course(
                courseCode: "DB101",
                title: "Database Systems & Design",
                description: "Relational database concepts, normalization, SQL, indexing and ACID transactions.",
                credits: 3,
                maxCapacity: 40,
                instructorId: instructorId,
                instructorName: "Dr. Alan Turing"
            )
            {
                RecommendedSemester = 2,
                MajorCode = "SE"
            };
            await courseRepository.AddAsync(course3);

            // 6. Seed Class Sections (Lớp học phần)
            var sec1 = new ClassSection("SE1801_APDP", apdpCourseId, "APDP101", "Advanced Programming & Design Patterns", "Fall 2026", instructorId, "Dr. Alan Turing", "P.302", "Ca 1 (07:30 - 09:30)", "Thứ 2, Thứ 5", 35);
            sec1.EnrolledCount = 1;
            await sectionRepository.AddAsync(sec1);

            var sec2 = new ClassSection("SE1802_APDP", apdpCourseId, "APDP101", "Advanced Programming & Design Patterns", "Fall 2026", instructorId, "Dr. Alan Turing", "P.305", "Ca 2 (09:45 - 11:45)", "Thứ 3, Thứ 6", 35);
            await sectionRepository.AddAsync(sec2);

            var sec3 = new ClassSection("SE1801_PROG", progCourseId, "PROG101", "Programming Fundamentals with C#", "Fall 2026", instructorId, "Dr. Alan Turing", "P.201", "Ca 3 (13:30 - 15:30)", "Thứ 2, Thứ 4", 40);
            await sectionRepository.AddAsync(sec3);

            var sec4 = new ClassSection("SE1801_DB", course3.Id, "DB101", "Database Systems & Design", "Fall 2026", instructorId, "Dr. Alan Turing", "Lab 304", "Ca 4 (15:45 - 17:45)", "Thứ 3, Thứ 6", 40);
            sec4.EnrolledCount = 1;
            await sectionRepository.AddAsync(sec4);

            // 7. Seed Initial Sample Enrollments
            // A completed prerequisite course for student
            var progEnroll = new Enrollment(studentId, studentUser.StudentCode, studentUser.FullName, studentUser.Email, progCourseId, "PROG101", "Programming Fundamentals with C#", "Đã hoàn thành môn tiên quyết")
            {
                AttendanceScore = 10.0,
                AssignmentScore = 9.0,
                FinalExamScore = 8.5,
                TotalScore = 8.85,
                Grade = 8.85,
                LetterGrade = "Distinction",
                Status = EnrollmentStatus.Completed,
                SectionId = sec3.Id,
                SectionCode = "SE1801_PROG",
                Shift = "Ca 3 (13:30 - 15:30)",
                Room = "P.201",
                DaysOfWeek = "Thứ 2, Thứ 4"
            };
            await enrollmentRepository.AddAsync(progEnroll);

            // Current enrollment in APDP101
            var apdpEnroll = new Enrollment(studentId, studentUser.StudentCode, studentUser.FullName, studentUser.Email, apdpCourseId, "APDP101", "Advanced Programming & Design Patterns", "Học phần kỳ 2")
            {
                SectionId = sec1.Id,
                SectionCode = sec1.SectionCode,
                Shift = sec1.Shift,
                Room = sec1.Room,
                DaysOfWeek = sec1.DaysOfWeek,
                AttendanceScore = 9.0,
                AssignmentScore = 8.5,
                FinalExamScore = 8.0,
                TotalScore = 8.3,
                Grade = 8.3,
                LetterGrade = "Distinction",
                Status = EnrollmentStatus.Enrolled
            };
            await enrollmentRepository.AddAsync(apdpEnroll);

            // Current enrollment in DB101
            var dbEnroll = new Enrollment(studentId, studentUser.StudentCode, studentUser.FullName, studentUser.Email, course3.Id, "DB101", "Database Systems & Design", "Học phần kỳ 2")
            {
                SectionId = sec4.Id,
                SectionCode = sec4.SectionCode,
                Shift = sec4.Shift,
                Room = sec4.Room,
                DaysOfWeek = sec4.DaysOfWeek,
                Status = EnrollmentStatus.Enrolled
            };
            await enrollmentRepository.AddAsync(dbEnroll);
        }

        // 8. Seed Announcements & Notifications
        var announcements = await announcementRepository.GetAllAsync();
        if (announcements.Count == 0)
        {
            await announcementRepository.AddAsync(new Announcement("Thông báo mở cổng Đăng ký học phần Học kỳ Fall 2026", "Phòng Đào tạo thông báo cổng đăng ký học phần sẽ mở từ ngày 20/11/2026 đến hết 30/11/2026. Sinh viên kiểm tra môn tiên quyết và lịch học trước khi đăng ký.", "Academic", "Phòng Đào Tạo", true));
            await announcementRepository.AddAsync(new Announcement("Quy định xét điều kiện dự thi và cấm thi chuyên cần", "Sinh viên nghỉ quá 20% tổng số buổi học sẽ tự động bị hệ thống cảnh báo và cấm thi theo quy chế đào tạo.", "Academic", "Thầy Trưởng Khoa", false));
            await announcementRepository.AddAsync(new Announcement("Kế hoạch thi học kỳ & phúc khảo điểm", "Lịch thi cuối kỳ dự kiến bắt đầu từ ngày 15/12/2026. Hạn nộp đơn phúc khảo trong vòng 7 ngày sau khi công bố điểm.", "Exam", "Phòng Khảo Thí", false));
        }

        var notifs = await notifRepository.GetAllAsync();
        if (notifs.Count == 0)
        {
            await notifRepository.AddAsync(new Notification(studentId, "Chào mừng bạn đến với SIMS Portal", "Hệ thống Quản lý Đào tạo đã cập nhật phiên bản mới hỗ trợ điểm danh và đăng ký trực tuyến.", "System"));
            await notifRepository.AddAsync(new Notification(studentId, "Đã công bố điểm môn học PROG101", "Điểm tổng kết: 8.85 (Distinction). Bạn đã hoàn thành môn học.", "NewGrade"));
        }

        // 9. Seed Exam Schedules (Lịch thi học kỳ)
        var exams = await examRepository.GetAllAsync();
        if (exams.Count == 0)
        {
            var apdpCourse = await courseRepository.GetByCourseCodeAsync("APDP101");
            var progCourse = await courseRepository.GetByCourseCodeAsync("PROG101");
            var dbCourse = await courseRepository.GetByCourseCodeAsync("DB101");

            if (apdpCourse != null)
            {
                await examRepository.AddAsync(new ExamSchedule(
                    apdpCourse.Id, apdpCourse.CourseCode, apdpCourse.Title, null, "SE1801_APDP",
                    "Fall 2026", DateTime.UtcNow.AddDays(18), "08:00 - 10:00", "Lab 402 - Tòa B",
                    "Bảo vệ đồ án & Thực hành", instructorId, "Dr. Alan Turing",
                    "Sinh viên mang thẻ sinh viên và chuẩn bị source code demo trên GitHub."));
            }
            if (progCourse != null)
            {
                await examRepository.AddAsync(new ExamSchedule(
                    progCourse.Id, progCourse.CourseCode, progCourse.Title, null, "SE1801_PROG",
                    "Fall 2026", DateTime.UtcNow.AddDays(12), "13:30 - 15:00", "Phòng máy 204 - Tòa A",
                    "Thực hành Lab trên máy", instructorId, "Dr. Alan Turing",
                    "Không sử dụng tài liệu và kết nối Internet trong giờ thi."));
            }
            if (dbCourse != null)
            {
                await examRepository.AddAsync(new ExamSchedule(
                    dbCourse.Id, dbCourse.CourseCode, dbCourse.Title, null, "SE1801_DB",
                    "Fall 2026", DateTime.UtcNow.AddDays(22), "09:45 - 11:15", "Hội trường 301 - Tòa A",
                    "Trắc nghiệm máy tính (EOS)", instructorId, "Dr. Alan Turing",
                    "Có mặt trước giờ thi 15 phút để kiểm tra tài khoản thi."));
            }
        }

        // 10. Seed Tuition Fees (Học phí & Công nợ)
        var tuitions = await tuitionRepository.GetAllAsync();
        if (tuitions.Count == 0 && studentUser != null)
        {
            var paidFee = new TuitionFee(studentId, studentUser.StudentCode, studentUser.FullName,
                "Summer 2026", "Học phí học kỳ Summer 2026 (Chuyên ngành SE)",
                "Bao gồm học phí 12 tín chỉ chính khóa và lệ phí sử dụng phòng Lab.",
                14500000m, DateTime.UtcNow.AddDays(-60))
            {
                PaidAmount = 14500000m,
                Status = "Paid",
                PaidAt = DateTime.UtcNow.AddDays(-65),
                TransactionCode = "SIMS2609158821"
            };
            await tuitionRepository.AddAsync(paidFee);

            var unpaidFee = new TuitionFee(studentId, studentUser.StudentCode, studentUser.FullName,
                "Fall 2026", "Học phí học kỳ Fall 2026 (Đợt 1)",
                "Học phí chuyên ngành Software Engineering - Gồm các học phần APDP101, DB101.",
                15200000m, DateTime.UtcNow.AddDays(15));
            await tuitionRepository.AddAsync(unpaidFee);

            var insuranceFee = new TuitionFee(studentId, studentUser.StudentCode, studentUser.FullName,
                "Fall 2026", "Bảo hiểm Y tế Sinh viên năm học 2026-2027",
                "Khoản thu bắt buộc theo quy định của Nhà trường & BHXH.",
                884520m, DateTime.UtcNow.AddDays(25));
            await tuitionRepository.AddAsync(insuranceFee);
        }

        // 11. Seed REAL University-Grade Course Materials on Disk
        var materials = await materialRepository.GetAllAsync();
        if (materials.Count == 0)
        {
            var env = serviceProvider.GetService<IWebHostEnvironment>();
            var webRoot = env?.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadDir = Path.Combine(webRoot, "uploads", "materials");
            Directory.CreateDirectory(uploadDir);

            async Task<(string stored, long size)> WriteRealFileAsync(string fileName, string content)
            {
                var path = Path.Combine(uploadDir, fileName);
                await File.WriteAllTextAsync(path, content, System.Text.Encoding.UTF8);
                var info = new FileInfo(path);
                return (fileName, info.Length);
            }

            var apdpCourse = await courseRepository.GetByCourseCodeAsync("APDP101");
            var progCourse = await courseRepository.GetByCourseCodeAsync("PROG101");
            var dbCourse = await courseRepository.GetByCourseCodeAsync("DB101");

            if (apdpCourse != null)
            {
                var fullBookName = "GiaoTrinh_LapTrinhCSharp_OOP_SOLID_DesignPatterns_Full.html";
                var fullBookPath = Path.Combine(uploadDir, fullBookName);
                if (File.Exists(fullBookPath))
                {
                    var bookInfo = new FileInfo(fullBookPath);
                    await materialRepository.AddAsync(new CourseMaterial(
                        apdpCourse.Id, apdpCourse.CourseCode, apdpCourse.Title,
                        "📘 GIÁO TRÌNH TOÀN TẬP (8 CHƯƠNG): Lập trình C#, OOP, SOLID, Design Patterns & Clean Architecture", "Reference",
                        "Giáo trình hoàn chỉnh từ đầu đến cuối gồm 8 chương chuyên sâu, Mục lục tương tác, ví dụ C# thực chiến, câu hỏi trắc nghiệm mở đáp án, bài tập thực hành từng chương và hỗ trợ in/xuất PDF.",
                        $"/uploads/materials/{fullBookName}", instructorId, "Dr. Alan Turing",
                        fullBookName, fullBookName, "text/html", bookInfo.Length));
                }

                var f1 = await WriteRealFileAsync("APDP101_DeCuong_Syllabus_2026.html", MaterialContentFactory.GetApdpSyllabusHtml());
                await materialRepository.AddAsync(new CourseMaterial(
                    apdpCourse.Id, apdpCourse.CourseCode, apdpCourse.Title,
                    "Đề cương chi tiết môn học APDP101 (Syllabus 2026 - Đầy đủ 15 buổi & Rubric)", "Syllabus",
                    "Đề cương chính thức gồm chuẩn đầu ra LO1-LO4, ma trận chấm điểm Pass/Merit/Distinction và giáo trình 15 buổi học.",
                    $"/uploads/materials/{f1.stored}", instructorId, "Dr. Alan Turing",
                    "APDP101_DeCuong_Syllabus_2026.html", f1.stored, "text/html", f1.size));

                var f2 = await WriteRealFileAsync("APDP101_Slide_SOLID_CleanArchitecture.html", MaterialContentFactory.GetSolidSlidesHtml());
                await materialRepository.AddAsync(new CourseMaterial(
                    apdpCourse.Id, apdpCourse.CourseCode, apdpCourse.Title,
                    "Slide Bài giảng (7 Slides): 5 Nguyên tắc SOLID & Clean Architecture", "Slide",
                    "So sánh trực tiếp Bad Code vs Good Code C# cho SRP, OCP, LSP, ISP, DIP, mô hình 4 tầng và câu hỏi vấn đáp.",
                    $"/uploads/materials/{f2.stored}", instructorId, "Dr. Alan Turing",
                    "APDP101_Slide_SOLID_CleanArchitecture.html", f2.stored, "text/html", f2.size));

                var f3 = await WriteRealFileAsync("APDP101_Lab03_DesignPatterns_Starter.cs", MaterialContentFactory.GetLab03CSharpCode());
                await materialRepository.AddAsync(new CourseMaterial(
                    apdpCourse.Id, apdpCourse.CourseCode, apdpCourse.Title,
                    "Bài tập Lab 03: Mã nguồn C# chạy được (Factory, Repository & Strategy Pattern)", "Lab",
                    "File mã nguồn C# hoàn chỉnh (140+ dòng) gồm Generic Repository, 3 Strategy Rules và hàm chạy kiểm thử.",
                    $"/uploads/materials/{f3.stored}", instructorId, "Dr. Alan Turing",
                    "APDP101_Lab03_DesignPatterns_Starter.cs", f3.stored, "text/plain; charset=utf-8", f3.size));
            }
            if (progCourse != null)
            {
                var f4 = await WriteRealFileAsync("PROG101_GiaoTrinh_CSharp_OOP.html", MaterialContentFactory.GetCSharpOopHandbookHtml());
                await materialRepository.AddAsync(new CourseMaterial(
                    progCourse.Id, progCourse.CourseCode, progCourse.Title,
                    "Giáo trình Lập trình C# căn bản & Hướng đối tượng OOP (5 Chương + Bài tập)", "Reference",
                    "Tổng hợp kiểu dữ liệu, 4 tính chất OOP, Collections & LINQ, Async/Await và bài tập tự luyện cuối chương.",
                    $"/uploads/materials/{f4.stored}", instructorId, "Dr. Alan Turing",
                    "PROG101_GiaoTrinh_CSharp_OOP.html", f4.stored, "text/html", f4.size));
            }
            if (dbCourse != null)
            {
                var f5 = await WriteRealFileAsync("DB101_Script_ChuanHoa_SQL.sql", MaterialContentFactory.GetDatabaseSqlScript());
                await materialRepository.AddAsync(new CourseMaterial(
                    dbCourse.Id, dbCourse.CourseCode, dbCourse.Title,
                    "Script SQL Server 3NF hoàn chỉnh (DDL, Index, CTE/RANK & Stored Procedure ACID)", "Slide",
                    "Bộ script T-SQL đầy đủ (160+ dòng): Tạo 7 bảng chuẩn 3NF, Non-Clustered Index, truy vấn cấm thi/xếp hạng GPA và Stored Procedure giao dịch ACID.",
                    $"/uploads/materials/{f5.stored}", instructorId, "Dr. Alan Turing",
                    "DB101_Script_ChuanHoa_SQL.sql", f5.stored, "text/plain; charset=utf-8", f5.size));
            }
        }

        // 12. Seed Conduct Scores (Điểm rèn luyện)
        var conducts = await conductRepository.GetAllAsync();
        if (conducts.Count == 0 && studentUser != null)
        {
            await conductRepository.AddAsync(new ConductScore(
                studentId, studentUser.StudentCode, studentUser.FullName, "Spring 2026", 88,
                "Tham gia đầy đủ tuần sinh hoạt công dân (+15đ), Hội thảo Công nghệ BTEC TechDay (+10đ), Không vi phạm nội quy (+63đ)."));
            await conductRepository.AddAsync(new ConductScore(
                studentId, studentUser.StudentCode, studentUser.FullName, "Summer 2026", 93,
                "Đạt giải Nhì Hackathon Sinh viên (+20đ), Thành viên tích cực CLB Lập trình (+10đ), Chuyên cần xuất sắc (+63đ)."));
            await conductRepository.AddAsync(new ConductScore(
                studentId, studentUser.StudentCode, studentUser.FullName, "Fall 2026", 85,
                "Tham gia định hướng học kỳ mới (+15đ), Hỗ trợ sự kiện Chào tân sinh viên (+7đ), Ý thức học tập tốt (+63đ)."));
        }
    }
}
