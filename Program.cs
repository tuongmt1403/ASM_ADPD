using StudentManagement.Data;
using StudentManagement.Factories;
using StudentManagement.Repositories;
using StudentManagement.Security;
using StudentManagement.Services;
using StudentManagement.Strategies;
using StudentManagement.Tests;

var builder = WebApplication.CreateBuilder(args);

// 1. Add Configuration
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));

// 2. Add Security & Infrastructure (Single Responsibility & Dependency Inversion)
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddSingleton<IUserFactory, UserFactory>();

// 3. Add Repositories (Repository Pattern - Singleton for persistent In-Memory data)
builder.Services.AddSingleton<IUserRepository, UserRepository>();
builder.Services.AddSingleton<ICourseRepository, CourseRepository>();
builder.Services.AddSingleton<IEnrollmentRepository, EnrollmentRepository>();
builder.Services.AddSingleton<IMajorRepository, MajorRepository>();
builder.Services.AddSingleton<IClassSectionRepository, ClassSectionRepository>();
builder.Services.AddSingleton<IAttendanceRepository, AttendanceRepository>();
builder.Services.AddSingleton<IStudentRequestRepository, StudentRequestRepository>();
builder.Services.AddSingleton<INotificationRepository, NotificationRepository>();
builder.Services.AddSingleton<IAnnouncementRepository, AnnouncementRepository>();
builder.Services.AddSingleton<IExamScheduleRepository, ExamScheduleRepository>();
builder.Services.AddSingleton<ITuitionFeeRepository, TuitionFeeRepository>();
builder.Services.AddSingleton<ICourseMaterialRepository, CourseMaterialRepository>();
builder.Services.AddSingleton<IConductScoreRepository, ConductScoreRepository>();

// 4. Add Strategy Pattern for Enrollment Validation (Open/Closed Principle)
builder.Services.AddTransient<IEnrollmentRuleStrategy, StudentEligibilityStrategy>();
builder.Services.AddTransient<IEnrollmentRuleStrategy, CourseAvailabilityStrategy>();
builder.Services.AddTransient<IEnrollmentRuleStrategy, CourseCapacityStrategy>();
builder.Services.AddTransient<IEnrollmentRuleStrategy, DuplicateEnrollmentStrategy>();
builder.Services.AddTransient<IEnrollmentRuleStrategy, PrerequisiteStrategy>();
builder.Services.AddTransient<IEnrollmentValidator, EnrollmentValidator>();

// 5. Add Business Services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
builder.Services.AddScoped<IMajorService, MajorService>();
builder.Services.AddScoped<IClassSectionService, ClassSectionService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<IStudentRequestService, StudentRequestService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IExamScheduleService, ExamScheduleService>();
builder.Services.AddScoped<ITuitionFeeService, TuitionFeeService>();
builder.Services.AddScoped<ICourseMaterialService, CourseMaterialService>();
builder.Services.AddScoped<IConductScoreService, ConductScoreService>();
builder.Services.AddScoped<IAssistantService, AssistantService>();

// 6. Add Web Framework & CORS
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// 7. Seed Initial Default Data (Admin: admin@gmail.com / 123456, Sample courses & student)
using (var scope = app.Services.CreateScope())
{
    await DbInitializer.SeedAsync(scope.ServiceProvider);
}

// 8. Handle Automated Test Mode
if (args.Contains("--test") || args.Contains("--run-tests"))
{
    var exitCode = await ArchitectureTestSuite.RunAllTestsAsync(app.Services);
    Environment.Exit(exitCode);
    return;
}

// 9. Configure HTTP Middleware Pipeline
app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();

// Custom JWT Authentication Middleware
app.UseMiddleware<JwtAuthenticationMiddleware>();

app.MapControllers();

// 10. Fallback for Single Page Application client-side routing
app.MapFallbackToFile("index.html");

// Welcome / health endpoint
app.MapGet("/api/health", () => Results.Ok(new
{
    system = "SIMS (Student Information Management System)",
    status = "Healthy",
    time = DateTime.UtcNow,
    architecture = "Clean Architecture with SOLID & Design Patterns (Repository, Factory, Strategy, DI)"
}));

Console.WriteLine("===============================================================");
Console.WriteLine(" [SIMS] Student Information Management System Backend Running");
Console.WriteLine(" Default Admin: admin@gmail.com / 123456");
Console.WriteLine(" Default Instructor: instructor@gmail.com / 123456");
Console.WriteLine(" Default Student: student@gmail.com / 123456");
Console.WriteLine("===============================================================");

app.Run();



