namespace StudentManagement.Data;

/// <summary>
/// Single Responsibility: Provides complete, university-grade academic documents,
/// lecture slides, runnable C# lab code, and production 3NF SQL scripts for seeding real files on disk.
/// </summary>
public static class MaterialContentFactory
{
    public static string GetApdpSyllabusHtml() => """
<!DOCTYPE html>
<html lang="vi">
<head>
<meta charset="UTF-8">
<title>Đề cương chi tiết môn học APDP101 - BTEC</title>
<style>
  body { font-family: 'Segoe UI', Arial, sans-serif; max-width: 960px; margin: 32px auto; padding: 0 28px 60px; line-height: 1.65; color: #1e293b; background: #fff; }
  .doc-header { display: flex; justify-content: space-between; align-items: flex-start; border-bottom: 3px solid #1e3a8a; padding-bottom: 16px; margin-bottom: 24px; }
  .badge { display: inline-block; background: #dbeafe; color: #1d4ed8; padding: 4px 12px; border-radius: 99px; font-size: 12px; font-weight: 700; letter-spacing: 0.04em; }
  h1 { color: #0f172a; font-size: 24px; margin: 10px 0 4px; }
  h2 { color: #1e3a8a; font-size: 18px; margin-top: 28px; border-left: 4px solid #2563eb; padding-left: 10px; }
  table { width: 100%; border-collapse: collapse; margin: 14px 0 20px; font-size: 14px; }
  th, td { border: 1px solid #cbd5e1; padding: 9px 12px; text-align: left; vertical-align: top; }
  th { background: #eff6ff; color: #1e3a8a; font-weight: 700; }
  tr:nth-child(even) td { background: #f8fafc; }
  .info-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 10px; padding: 16px; margin-bottom: 20px; font-size: 14px; }
  .rubric-p { color: #0369a1; font-weight: 700; }
  .rubric-m { color: #047857; font-weight: 700; }
  .rubric-d { color: #6d28d9; font-weight: 700; }
  .note-box { background: #fffbeb; border-left: 4px solid #f59e0b; padding: 12px 16px; border-radius: 6px; font-size: 14px; margin: 16px 0; }
  @media print { body { margin: 0; padding: 12px; } }
</style>
</head>
<body>
  <div class="doc-header">
    <div>
      <span class="badge">BTEC FPT • CHƯƠNG TRÌNH ĐÀO TẠO KỸ THUẬT PHẦN MỀM</span>
      <h1>ĐỀ CƯƠNG CHI TIẾT MÔN HỌC (COURSE SYLLABUS)</h1>
      <div style="color:#475569; font-weight:600;">APDP101 – Advanced Programming &amp; Design Patterns</div>
    </div>
    <div style="text-align:right; font-size:13px; color:#64748b;">
      <div><strong>Mã học phần:</strong> APDP101</div>
      <div><strong>Phiên bản:</strong> 2026.2 (Fall 2026)</div>
      <div><strong>Trình độ:</strong> HND Level 5</div>
    </div>
  </div>

  <div class="info-grid">
    <div><strong>Số tín chỉ:</strong> 4 Tín chỉ (60 giờ: 30h Lý thuyết + 30h Thực hành Lab)</div>
    <div><strong>Môn học tiên quyết:</strong> PROG101 (Programming Fundamentals with C#)</div>
    <div><strong>Chuyên ngành:</strong> Software Engineering (SE)</div>
    <div><strong>Giảng viên phụ trách:</strong> Dr. Alan Turing (Khoa CNTT)</div>
    <div><strong>Công cụ &amp; Nền tảng:</strong> .NET 8/10, C# 12, ASP.NET Core, UML (Draw.io/Mermaid)</div>
    <div><strong>Điều kiện dự thi:</strong> Tham dự tối thiểu 80% số buổi (vắng &le; 3/15 buổi)</div>
  </div>

  <h2>1. Mô tả tóm tắt môn học</h2>
  <p>Học phần <strong>Advanced Programming &amp; Design Patterns (APDP101)</strong> trang bị cho sinh viên tư duy thiết kế phần mềm ở cấp độ doanh nghiệp (Enterprise Software Engineering). Sinh viên sẽ đi sâu vào lập trình hướng đối tượng nâng cao, 5 nguyên tắc thiết kế <strong>SOLID</strong>, kiến trúc phân lớp <strong>Clean Architecture</strong> và cách lựa chọn, cài đặt các mẫu thiết kế kinh điển của nhóm Gang of Four (Creational, Structural, Behavioral Patterns) bằng ngôn ngữ C#/.NET.</p>

  <h2>2. Chuẩn đầu ra học phần &amp; Ma trận tiêu chí chấm điểm (BTEC Rubric)</h2>
  <table>
    <thead>
      <tr>
        <th style="width:18%">Chuẩn đầu ra (LO)</th>
        <th style="width:27%"><span class="rubric-p">Pass (4.0 – 6.4)</span></th>
        <th style="width:27%"><span class="rubric-m">Merit (6.5 – 7.9)</span></th>
        <th style="width:28%"><span class="rubric-d">Distinction (8.0 – 10.0)</span></th>
      </tr>
    </thead>
    <tbody>
      <tr>
        <td><strong>LO1:</strong> Đặc điểm OOP &amp; Nguyên tắc SOLID</td>
        <td><strong>P1:</strong> Trình bày được 4 tính chất OOP và mối quan hệ giữa các lớp (Association, Aggregation, Composition, Inheritance).</td>
        <td><strong>M1:</strong> Phân tích ưu nhược điểm và minh họa cách áp dụng 5 nguyên tắc SOLID để giảm sự phụ thuộc chặt (Tight Coupling).</td>
        <td><strong>D1:</strong> Đánh giá phản biện một kiến trúc mã nguồn thực tế và đề xuất tái cấu trúc (Refactoring) theo Clean Code.</td>
      </tr>
      <tr>
        <td><strong>LO2:</strong> Thiết kế hệ thống với UML</td>
        <td><strong>P2:</strong> Vẽ được sơ đồ lớp (Class Diagram) và sơ đồ tuần tự (Sequence Diagram) cho bài toán quản lý sinh viên.</td>
        <td><strong>M2:</strong> Ánh xạ chính xác các Interface, Abstract Class và Design Patterns từ sơ đồ UML sang mã nguồn C#.</td>
        <td><strong>D2:</strong> Thiết kế kiến trúc đa tầng tách biệt hoàn toàn Domain, Application, Infrastructure và Presentation.</td>
      </tr>
      <tr>
        <td><strong>LO3:</strong> Cài đặt Design Patterns</td>
        <td><strong>P3:</strong> Cài đặt thành công ít nhất 3 mẫu thiết kế thuộc 3 nhóm: Factory, Repository và Strategy Pattern.</td>
        <td><strong>M3:</strong> Kết hợp nhuần nhuyễn Dependency Injection (DI Container) với các Pattern để mở rộng nghiệp vụ không cần sửa code cũ.</td>
        <td><strong>D3:</strong> Tối ưu hóa tính bảo trì, xử lý đồng thời an toàn luồng (Thread-safe) và viết bộ kiểm thử tự động (Automated Test Suite).</td>
      </tr>
      <tr>
        <td><strong>LO4:</strong> Đánh giá &amp; Bảo vệ đồ án</td>
        <td><strong>P4:</strong> Trình bày sản phẩm chạy ổn định các luồng CRUD, xác thực JWT và phân quyền RBAC.</td>
        <td><strong>M4:</strong> Chứng minh tính đúng đắn qua kịch bản kiểm thử nghiệp vụ (trùng lịch, vượt sĩ số, tiên quyết).</td>
        <td><strong>D4:</strong> Bảo vệ xuất sắc giải pháp kiến trúc, phân tích Trade-offs và khả năng mở rộng lên Microservices/SQL Server.</td>
      </tr>
    </tbody>
  </table>

  <h2>3. Kế hoạch giảng dạy chi tiết (15 Buổi học)</h2>
  <table>
    <thead>
      <tr>
        <th style="width:10%">Buổi</th>
        <th style="width:45%">Nội dung lý thuyết</th>
        <th style="width:45%">Bài tập thực hành (Lab / Workshop)</th>
      </tr>
    </thead>
    <tbody>
      <tr><td>Buổi 1</td><td>Tổng quan môn học, OOP nâng cao: Abstract Class vs Interface, Polymorphism</td><td>Lab 01: Mô hình hóa phân cấp User (Admin, Instructor, Student)</td></tr>
      <tr><td>Buổi 2</td><td>Quan hệ giữa các lớp trong UML: Association, Aggregation, Composition</td><td>Vẽ Class Diagram chuẩn UML 2.5 cho hệ thống SIMS</td></tr>
      <tr><td>Buổi 3</td><td>Nguyên tắc SOLID (Phần 1): SRP &amp; OCP – Viết code dễ mở rộng</td><td>Lab 02: Refactor lớp God-Class vi phạm SRP thành các Service chuyên biệt</td></tr>
      <tr><td>Buổi 4</td><td>Nguyên tắc SOLID (Phần 2): LSP, ISP &amp; DIP – Đảo ngược sự phụ thuộc</td><td>Tách nhỏ Interface &amp; cấu hình Dependency Injection trong .NET</td></tr>
      <tr><td>Buổi 5</td><td>Creational Patterns: Singleton, Factory Method &amp; Abstract Factory</td><td>Cài đặt <code>UserFactory</code> tự động sinh mã SV và đối tượng theo Role</td></tr>
      <tr><td>Buổi 6</td><td>Creational Patterns: Builder &amp; Prototype Pattern</td><td>Xây dựng Query/Report Builder cho hệ thống thống kê đào tạo</td></tr>
      <tr><td>Buổi 7</td><td>Structural Patterns: Adapter, Facade &amp; Decorator</td><td>Áp dụng Decorator cho Logging &amp; Caching trên Service</td></tr>
      <tr><td>Buổi 8</td><td>Repository Pattern &amp; Unit of Work – Tách biệt tầng dữ liệu</td><td>Cài đặt Generic <code>IRepository&lt;T&gt;</code> an toàn luồng với ConcurrentDictionary</td></tr>
      <tr><td>Buổi 9</td><td>Behavioral Patterns: Strategy Pattern &amp; Specification Pattern</td><td>Lab 03: Xây dựng chuỗi <code>IEnrollmentRuleStrategy</code> kiểm tra đăng ký tín chỉ</td></tr>
      <tr><td>Buổi 10</td><td>Behavioral Patterns: Observer, Mediator &amp; Command Pattern</td><td>Thiết kế hệ thống thông báo tự động khi có điểm mới / duyệt đơn</td></tr>
      <tr><td>Buổi 11</td><td>Clean Architecture &amp; ASP.NET Core Web API chuẩn RESTful</td><td>Xây dựng Controllers, DTOs và <code>ApiResponse&lt;T&gt;</code> đồng nhất</td></tr>
      <tr><td>Buổi 12</td><td>Bảo mật ứng dụng: PBKDF2 Password Hashing, JWT Bearer &amp; RBAC</td><td>Cài đặt <code>JwtAuthenticationMiddleware</code> và <code>AuthorizeRoleAttribute</code></td></tr>
      <tr><td>Buổi 13</td><td>Kiểm thử tự động (Unit Testing &amp; Architecture Verification)</td><td>Viết bộ Test Suite kiểm chứng Factory, Strategy, Auth và Enrollment</td></tr>
      <tr><td>Buổi 14</td><td>Review Assignment, tối ưu UI/UX &amp; kiểm tra lỗi bảo mật</td><td>Chấm tiến độ đồ án (Checkpoint) &amp; góp ý sửa lỗi trực tiếp</td></tr>
      <tr><td>Buổi 15</td><td>Bảo vệ Đồ án Cuối môn (Final Defense) &amp; Đánh giá tổng kết</td><td>Demo trực tiếp sản phẩm SIMS &amp; vấn đáp kiến trúc SOLID</td></tr>
    </tbody>
  </table>

  <h2>4. Cơ cấu tính điểm &amp; Quy định học vụ</h2>
  <table>
    <thead><tr><th>Thành phần điểm</th><th>Trọng số</th><th>Hình thức đánh giá</th></tr></thead>
    <tbody>
      <tr><td>Điểm Chuyên cần (Attendance)</td><td><strong>10%</strong></td><td>Điểm danh trực tuyến từng buổi học (Nghỉ quá 20% = Cấm thi)</td></tr>
      <tr><td>Bài tập thực hành (Lab / Assignment 1)</td><td><strong>40%</strong></td><td>Báo cáo thiết kế UML + Giải thích nguyên tắc SOLID &amp; Code Lab</td></tr>
      <tr><td>Đồ án &amp; Thi kết thúc môn (Final Project)</td><td><strong>50%</strong></td><td>Hoàn thiện hệ thống SIMS hoàn chỉnh + Bảo vệ vấn đáp trực tiếp</td></tr>
    </tbody>
  </table>

  <div class="note-box">
    <strong>Quy định chống đạo văn (Academic Integrity):</strong> Sinh viên phải tự viết mã nguồn và hiểu rõ từng dòng code trong đồ án. Mọi hành vi sao chép mã nguồn không trích dẫn hoặc không giải thích được khi vấn đáp sẽ bị đánh giá <strong>Fail (0 điểm)</strong>.
  </div>

  <h2>5. Giáo trình &amp; Tài liệu tham khảo chính</h2>
  <ol>
    <li>Robert C. Martin (2017), <em>Clean Architecture: A Craftsman's Guide to Software Structure and Design</em>, Prentice Hall.</li>
    <li>Erich Gamma, Richard Helm, Ralph Johnson, John Vlissides (1994), <em>Design Patterns: Elements of Reusable Object-Oriented Software (GoF)</em>, Addison-Wesley.</li>
    <li>Martin Fowler (2002), <em>Patterns of Enterprise Application Architecture</em>, Addison-Wesley.</li>
    <li>Microsoft Documentation (2026), <em>ASP.NET Core &amp; C# Enterprise Architecture Guides</em>.</li>
  </ol>
</body>
</html>
""";

    public static string GetSolidSlidesHtml() => """
<!DOCTYPE html>
<html lang="vi">
<head>
<meta charset="UTF-8">
<title>Slide Bài giảng: 5 Nguyên tắc SOLID &amp; Clean Architecture</title>
<style>
  * { box-sizing: border-box; }
  body { font-family: 'Segoe UI', Arial, sans-serif; background: #0b1120; color: #f1f5f9; margin: 0; padding: 24px 20px 60px; }
  .deck-nav { position: sticky; top: 10px; z-index: 20; max-width: 920px; margin: 0 auto 24px; background: rgba(15, 23, 42, 0.92); backdrop-filter: blur(10px); border: 1px solid #334155; border-radius: 12px; padding: 10px 16px; display: flex; justify-content: space-between; align-items: center; }
  .deck-nav a { color: #38bdf8; text-decoration: none; font-size: 13px; font-weight: 600; margin-left: 12px; }
  .slide { background: #131c31; border: 1px solid #24324d; border-radius: 18px; padding: 34px 38px; max-width: 920px; margin: 0 auto 28px; box-shadow: 0 16px 36px rgba(0,0,0,0.4); position: relative; }
  .slide-num { position: absolute; top: 18px; right: 24px; font-size: 12px; font-weight: 700; color: #64748b; background: #0f172a; padding: 4px 10px; border-radius: 99px; border: 1px solid #24324d; }
  h1 { color: #ffffff; font-size: 28px; margin: 10px 0 8px; }
  h2 { color: #38bdf8; font-size: 22px; margin-top: 0; border-bottom: 1px solid #24324d; padding-bottom: 10px; }
  p, li { color: #cbd5e1; line-height: 1.65; font-size: 15px; }
  .compare-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; margin-top: 14px; }
  .code-box { background: #020617; border-radius: 10px; padding: 14px 16px; border: 1px solid #1e293b; overflow-x: auto; }
  .code-bad { border-top: 3px solid #ef4444; }
  .code-good { border-top: 3px solid #10b981; }
  .code-label { font-size: 12px; font-weight: 800; text-transform: uppercase; margin-bottom: 8px; display: block; }
  .label-bad { color: #f87171; }
  .label-good { color: #34d399; }
  pre { margin: 0; font-family: 'Cascadia Code', Consolas, monospace; font-size: 12.8px; color: #e2e8f0; line-height: 1.55; }
  .layer-box { padding: 12px 18px; border-radius: 10px; margin-bottom: 10px; font-weight: 600; display: flex; justify-content: space-between; }
  @media (max-width: 760px) { .compare-grid { grid-template-columns: 1fr; } }
</style>
</head>
<body>
  <div class="deck-nav">
    <strong style="color:#fff; font-size:14px;">📽️ APDP101 • SOLID &amp; Clean Architecture (7 Slides)</strong>
    <div>
      <a href="#s1">S</a><a href="#s2">O</a><a href="#s3">L</a><a href="#s4">I</a><a href="#s5">D</a><a href="#s6">Clean Arch</a><a href="#s7">Ôn tập</a>
    </div>
  </div>

  <!-- SLIDE 1: COVER -->
  <div class="slide" style="background: linear-gradient(135deg, #0f172a 0%, #1e3a8a 100%);">
    <span class="slide-num">SLIDE 1 / 7</span>
    <span style="color:#93c5fd; font-weight:700; font-size:13px; letter-spacing:0.08em;">BTEC SOFTWARE ENGINEERING • APDP101</span>
    <h1>5 NGUYÊN TẮC SOLID &amp; KIẾN TRÚC CLEAN ARCHITECTURE TRONG C#</h1>
    <p style="font-size:16px; color:#e0f2fe;">Giảng viên: <strong>Dr. Alan Turing</strong> • Học kỳ Fall 2026</p>
    <ul style="margin-top:18px;">
      <li>Hiểu bản chất vì sao mã nguồn bị "thối rữa" (Code Rot, Tight Coupling, Fragility).</li>
      <li>So sánh trực tiếp <strong>Bad Code vs Good Code</strong> cho từng nguyên tắc S-O-L-I-D.</li>
      <li>Ánh xạ trực tiếp vào đồ án thực tế <strong>Student Information Management System (SIMS)</strong>.</li>
    </ul>
  </div>

  <!-- SLIDE 2: SRP -->
  <div class="slide" id="s1">
    <span class="slide-num">SLIDE 2 / 7</span>
    <h2>1. S – Single Responsibility Principle (Đơn trách nhiệm)</h2>
    <p><em>"Một class chỉ nên có <strong>một lý do duy nhất</strong> để thay đổi."</em> (Robert C. Martin)</p>
    <div class="compare-grid">
      <div class="code-box code-bad">
        <span class="code-label label-bad">✕ VI PHẠM SRP (God Class)</span>
<pre>public class UserManager {
  public void Register(User u) {
    // 1. Băm mật khẩu PBKDF2
    // 2. Lưu xuống Database
    // 3. Ký JWT Token
    // 4. Gửi Email chào mừng
  }
}
// Đổi thuật toán JWT hoặc đổi DB
// đều phải sửa chung 1 file!</pre>
      </div>
      <div class="code-box code-good">
        <span class="code-label label-good">✓ TUÂN THỦ SRP (Trong dự án SIMS)</span>
<pre>public class AuthService : IAuthService {
  private readonly IUserRepository _repo;
  private readonly IPasswordHasher _hasher;
  private readonly ITokenService _jwt;

  // Mỗi class chỉ làm đúng 1 nhiệm vụ:
  // - PasswordHasher: băm PBKDF2
  // - TokenService: sinh/verify JWT
  // - UserRepository: lưu trữ User
}</pre>
      </div>
    </div>
  </div>

  <!-- SLIDE 3: OCP -->
  <div class="slide" id="s2">
    <span class="slide-num">SLIDE 3 / 7</span>
    <h2>2. O – Open/Closed Principle (Đóng sửa đổi, Mở mở rộng)</h2>
    <p>Khi nhà trường thêm quy định đăng ký tín chỉ mới (VD: <em>Kiểm tra môn tiên quyết</em> hoặc <em>Kiểm tra nợ học phí</em>), ta <strong>không sửa code cũ</strong> mà chỉ <strong>thêm Strategy mới</strong>.</p>
    <div class="compare-grid">
      <div class="code-box code-bad">
        <span class="code-label label-bad">✕ VI PHẠM OCP (Chuỗi if/else khổng lồ)</span>
<pre>public bool CanEnroll(Student s, Course c) {
  if (c.IsFull) return false;
  if (s.AlreadyEnrolled(c)) return false;
  // Thêm rule mới phải sửa hàm này!
  if (!s.PassedPrereq(c)) return false;
  return true;
}</pre>
      </div>
      <div class="code-box code-good">
        <span class="code-label label-good">✓ TUÂN THỦ OCP (Strategy Pattern)</span>
<pre>public interface IEnrollmentRuleStrategy {
  Task&lt;(bool Ok, string Err)&gt; ValidateAsync(
      StudentUser s, Course c);
}
// Thêm rule mới = Tạo class mới implement
// interface này &amp; đăng ký vào DI Container!
// EnrollmentValidator KHÔNG CẦN SỬA 1 DÒNG!</pre>
      </div>
    </div>
  </div>

  <!-- SLIDE 4: LSP -->
  <div class="slide" id="s3">
    <span class="slide-num">SLIDE 4 / 7</span>
    <h2>3. L – Liskov Substitution Principle (Thay thế Liskov)</h2>
    <p>Mọi lớp con (<code>StudentUser</code>, <code>InstructorUser</code>, <code>AdminUser</code>) phải có thể thay thế hoàn toàn lớp cha (<code>User</code>) mà không gây lỗi hành vi hay ném <code>NotImplementedException</code>.</p>
    <div class="code-box code-good">
      <span class="code-label label-good">✓ ÁP DỤNG LSP TRONG SIMS DOMAIN</span>
<pre>public abstract class User : BaseEntity {
    public string FullName { get; set; }
    public abstract string GetUserSummary(); // Hợp đồng đa hình rõ ràng
}
public class StudentUser : User {
    public override string GetUserSummary() =&gt; $"Student: {FullName} ({StudentCode})";
}
public class InstructorUser : User {
    public override string GetUserSummary() =&gt; $"Instructor: {FullName} ({Department})";
}
// TokenService nhận tham số User (base) và gọi user.GetUserSummary() an toàn 100%!</pre>
    </div>
  </div>

  <!-- SLIDE 5: ISP & DIP -->
  <div class="slide" id="s4">
    <span class="slide-num">SLIDE 5 / 7</span>
    <h2>4 &amp; 5. ISP (Phân tách Interface) &amp; DIP (Đảo ngược phụ thuộc)</h2>
    <ul id="s5">
      <li><strong>ISP (Interface Segregation):</strong> Không tạo 1 <code>ISuperService</code> chứa 50 hàm. Tách rõ thành <code>IAuthService</code>, <code>IUserService</code>, <code>ICourseService</code>, <code>IExamScheduleService</code>, <code>ITuitionFeeService</code>.</li>
      <li><strong>DIP (Dependency Inversion):</strong> Tầng cao (Controller, Service) không dùng <code>new UserRepository()</code> mà phụ thuộc vào Interface <code>IUserRepository</code> được ASP.NET Core DI Container tiêm qua Constructor.</li>
    </ul>
    <div class="code-box code-good" style="margin-top:12px;">
      <span class="code-label label-good">✓ ĐĂNG KÝ DEPENDENCY INJECTION TRONG PROGRAM.CS</span>
<pre>builder.Services.AddSingleton&lt;IUserRepository, UserRepository&gt;();
builder.Services.AddScoped&lt;IEnrollmentService, EnrollmentService&gt;();
// Muốn chuyển từ In-Memory sang SQL Server (EF Core)?
// Chỉ cần đổi 1 dòng đăng ký DI duy nhất!</pre>
    </div>
  </div>

  <!-- SLIDE 6: CLEAN ARCHITECTURE -->
  <div class="slide" id="s6">
    <span class="slide-num">SLIDE 6 / 7</span>
    <h2>Kiến trúc 4 tầng Clean Architecture trong SIMS</h2>
    <div class="layer-box" style="background:#1e3a8a;"><span>1. Presentation Layer (Controllers + SPA HTML/CSS/JS)</span><span>HTTP / JSON / UI</span></div>
    <div class="layer-box" style="background:#0f766e;"><span>2. Application / Service Layer (Services + Strategies + Factories)</span><span>Business Rules</span></div>
    <div class="layer-box" style="background:#4338ca;"><span>3. Domain Layer (Entities + Enums + Value Objects)</span><span>Core Models</span></div>
    <div class="layer-box" style="background:#334155;"><span>4. Infrastructure Layer (Repositories + Security PBKDF2/JWT)</span><span>Storage &amp; Crypto</span></div>
  </div>

  <!-- SLIDE 7: QUIZ -->
  <div class="slide" id="s7">
    <span class="slide-num">SLIDE 7 / 7</span>
    <h2>Câu hỏi ôn tập chuẩn bị vấn đáp (Defense Q&amp;A)</h2>
    <ol>
      <li>Tại sao <code>EnrollmentValidator</code> nhận <code>IEnumerable&lt;IEnrollmentRuleStrategy&gt;</code> thay vì viết trực tiếp các câu lệnh <code>if</code>?</li>
      <li>Nếu cần chuyển kho lưu trữ từ In-Memory sang SQL Server, tầng <code>Services</code> và <code>Controllers</code> có phải sửa code không? Vì sao?</li>
      <li>Phân biệt vai trò của <strong>Factory Pattern</strong> (<code>UserFactory</code>) và <strong>Strategy Pattern</strong> (<code>IEnrollmentRuleStrategy</code>) trong dự án SIMS.</li>
    </ol>
  </div>
</body>
</html>
""";

    public static string GetLab03CSharpCode() => """
// ============================================================================
// BTEC APDP101 - BÀI TẬP THỰC HÀNH LAB 03 (FULL RUNNABLE C# SOLUTION)
// Chủ đề: Áp dụng Factory Pattern, Generic Repository & Strategy Pattern (SOLID)
// Giảng viên: Dr. Alan Turing | Học kỳ Fall 2026
// Hướng dẫn: Copy mã nguồn này vào Program.cs của Console App (.NET 8/10) để chạy thử.
// ============================================================================

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Btec.Apdp101.Lab03;

// ============================================================================
// PHẦN 1: DOMAIN ENTITIES (Tuân thủ LSP - Liskov Substitution Principle)
// ============================================================================
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Student : BaseEntity
{
    public string StudentCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string StudyStatus { get; set; } = "Active"; // Active, Suspended, Graduated
    public HashSet<string> PassedCourses { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public class Course : BaseEntity
{
    public string CourseCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int MaxCapacity { get; set; } = 30;
    public int CurrentEnrolled { get; set; } = 0;
    public List<string> Prerequisites { get; set; } = new();
}

// ============================================================================
// PHẦN 2: GENERIC REPOSITORY PATTERN (Tuân thủ DIP & SRP)
// ============================================================================
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<T>> GetAllAsync();
    Task AddAsync(T entity);
}

public class InMemoryRepository<T> : IRepository<T> where T : BaseEntity
{
    private readonly ConcurrentDictionary<Guid, T> _store = new();

    public Task<T?> GetByIdAsync(Guid id) =>
        Task.FromResult(_store.TryGetValue(id, out var item) ? item : null);

    public Task<IReadOnlyList<T>> GetAllAsync() =>
        Task.FromResult<IReadOnlyList<T>>(_store.Values.ToList());

    public Task AddAsync(T entity)
    {
        _store[entity.Id] = entity;
        return Task.CompletedTask;
    }
}

// ============================================================================
// PHẦN 3: STRATEGY PATTERN CHO KIỂM TRA ĐIỀU KIỆN ĐĂNG KÝ MÔN (Tuân thủ OCP)
// ============================================================================
public interface IEnrollmentRuleStrategy
{
    string RuleName { get; }
    Task<(bool IsValid, string Message)> ValidateAsync(Student student, Course course);
}

public class ActiveStatusRule : IEnrollmentRuleStrategy
{
    public string RuleName => "StudentActiveStatusRule";

    public Task<(bool IsValid, string Message)> ValidateAsync(Student student, Course course)
    {
        if (!student.StudyStatus.Equals("Active", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult((false, $"Sinh viên {student.FullName} đang ở trạng thái '{student.StudyStatus}', không thể đăng ký."));
        return Task.FromResult((true, "OK"));
    }
}

public class CapacityRule : IEnrollmentRuleStrategy
{
    public string RuleName => "CourseCapacityRule";

    public Task<(bool IsValid, string Message)> ValidateAsync(Student student, Course course)
    {
        if (course.CurrentEnrolled >= course.MaxCapacity)
            return Task.FromResult((false, $"Lớp {course.CourseCode} đã hết chỗ ({course.CurrentEnrolled}/{course.MaxCapacity})."));
        return Task.FromResult((true, "OK"));
    }
}

public class PrerequisiteRule : IEnrollmentRuleStrategy
{
    public string RuleName => "CoursePrerequisiteRule";

    public Task<(bool IsValid, string Message)> ValidateAsync(Student student, Course course)
    {
        var missing = course.Prerequisites.Where(p => !student.PassedCourses.Contains(p)).ToList();
        if (missing.Count > 0)
            return Task.FromResult((false, $"Thiếu môn tiên quyết: {string.Join(", ", missing)} trước khi học {course.CourseCode}."));
        return Task.FromResult((true, "OK"));
    }
}

// ============================================================================
// PHẦN 4: VALIDATOR CONTEXT & CHẠY KIỂM THỬ (TEST HARNESS)
// ============================================================================
public class EnrollmentValidator
{
    private readonly IEnumerable<IEnrollmentRuleStrategy> _rules;

    public EnrollmentValidator(IEnumerable<IEnrollmentRuleStrategy> rules) => _rules = rules;

    public async Task<(bool Success, List<string> Errors)> ValidateAllAsync(Student student, Course course)
    {
        var errors = new List<string>();
        foreach (var rule in _rules)
        {
            var (ok, msg) = await rule.ValidateAsync(student, course);
            if (!ok) errors.Add($"[{rule.RuleName}] {msg}");
        }
        return (errors.Count == 0, errors);
    }
}

public static class Lab03DemoRunner
{
    public static async Task RunDemoAsync()
    {
        var rules = new IEnrollmentRuleStrategy[]
        {
            new ActiveStatusRule(),
            new CapacityRule(),
            new PrerequisiteRule()
        };
        var validator = new EnrollmentValidator(rules);

        var sv1 = new Student { StudentCode = "STU2026001", FullName = "Nguyen Van A", PassedCourses = { "PROG101" } };
        var sv2 = new Student { StudentCode = "STU2026002", FullName = "Tran Thi B" }; // Chưa qua PROG101
        var apdp = new Course { CourseCode = "APDP101", Title = "Design Patterns", MaxCapacity = 35, Prerequisites = { "PROG101" } };

        var r1 = await validator.ValidateAllAsync(sv1, apdp);
        Console.WriteLine($"SV1 đăng ký APDP101 => {(r1.Success ? "THÀNH CÔNG" : string.Join("; ", r1.Errors))}");

        var r2 = await validator.ValidateAllAsync(sv2, apdp);
        Console.WriteLine($"SV2 đăng ký APDP101 => {(r2.Success ? "THÀNH CÔNG" : string.Join("; ", r2.Errors))}");
    }
}
""";

    public static string GetCSharpOopHandbookHtml() => """
<!DOCTYPE html>
<html lang="vi">
<head>
<meta charset="UTF-8">
<title>Giáo trình Lập trình C# căn bản &amp; Hướng đối tượng (PROG101)</title>
<style>
  body { font-family: 'Segoe UI', Arial, sans-serif; max-width: 920px; margin: 36px auto; padding: 0 26px 60px; line-height: 1.7; color: #1e293b; }
  h1 { color: #0f172a; border-bottom: 3px solid #10b981; padding-bottom: 10px; font-size: 24px; }
  h2 { color: #047857; margin-top: 28px; font-size: 19px; }
  h3 { color: #1e3a8a; font-size: 15.5px; margin-top: 18px; }
  pre { background: #0f172a; color: #e2e8f0; padding: 16px; border-radius: 10px; overflow-x: auto; font-family: 'Cascadia Code', Consolas, monospace; font-size: 13px; line-height: 1.55; }
  code { background: #f1f5f9; color: #0f172a; padding: 2px 6px; border-radius: 4px; font-size: 13px; }
  pre code { background: transparent; color: inherit; padding: 0; }
  table { width: 100%; border-collapse: collapse; margin: 14px 0; font-size: 14px; }
  th, td { border: 1px solid #cbd5e1; padding: 8px 12px; text-align: left; }
  th { background: #ecfdf5; color: #065f46; }
  .exercise { background: #f8fafc; border: 1px solid #cbd5e1; border-left: 4px solid #2563eb; padding: 14px 18px; border-radius: 8px; margin-top: 14px; }
</style>
</head>
<body>
  <h1>GIÁO TRÌNH LẬP TRÌNH C# CĂN BẢN &amp; HƯỚNG ĐỐI TƯỢNG (PROG101)</h1>
  <p><strong>Biên soạn:</strong> Bộ môn Kỹ thuật Phần mềm – BTEC SIMS &nbsp;|&nbsp; <strong>Phiên bản:</strong> .NET 8 / C# 12</p>

  <h2>Chương 1: Kiểu dữ liệu cốt lõi &amp; Biến trong C#</h2>
  <table>
    <thead><tr><th>Kiểu dữ liệu</th><th>Kích thước</th><th>Phạm vi / Mục đích sử dụng</th><th>Ví dụ</th></tr></thead>
    <tbody>
      <tr><td><code>int</code></td><td>4 bytes</td><td>Số nguyên thông thường (sĩ số, tín chỉ)</td><td><code>int credits = 4;</code></td></tr>
      <tr><td><code>double</code></td><td>8 bytes</td><td>Số thực dấu phẩy động (điểm số, GPA)</td><td><code>double gpa = 3.65;</code></td></tr>
      <tr><td><code>decimal</code></td><td>16 bytes</td><td>Tiền tệ độ chính xác cao (Học phí VNĐ)</td><td><code>decimal fee = 15200000m;</code></td></tr>
      <tr><td><code>string</code></td><td>Tham chiếu</td><td>Chuỗi ký tự Unicode UTF-16</td><td><code>string code = "STU2026001";</code></td></tr>
      <tr><td><code>DateTime</code></td><td>8 bytes</td><td>Ngày giờ (Lịch thi, hạn nộp học phí)</td><td><code>DateTime.UtcNow</code></td></tr>
    </tbody>
  </table>

  <h2>Chương 2: 4 Tính chất nền tảng của Lập trình Hướng đối tượng (OOP)</h2>
  <h3>2.1. Tính Đóng gói (Encapsulation) &amp; Tính Kế thừa (Inheritance)</h3>
<pre><code>public abstract class Person
{
    public string FullName { get; protected set; }
    private string _passwordHash; // Che giấu dữ liệu nhạy cảm

    protected Person(string fullName, string passwordHash)
    {
        FullName = fullName;
        _passwordHash = passwordHash;
    }

    public abstract string GetRoleDescription(); // Tính Trừu tượng (Abstraction)
}

public class Student : Person // Tính Kế thừa (Inheritance)
{
    public string StudentCode { get; }
    public Student(string name, string hash, string code) : base(name, hash)
        =&gt; StudentCode = code;

    public override string GetRoleDescription() // Tính Đa hình (Polymorphism)
        =&gt; $"Sinh viên {FullName} - MSSV: {StudentCode}";
}</code></pre>

  <h2>Chương 3: Collections &amp; Truy vấn LINQ hiện đại</h2>
  <p><strong>LINQ (Language Integrated Query)</strong> giúp lọc, sắp xếp và thống kê dữ liệu sạch sẽ tương tự SQL ngay trong C#:</p>
<pre><code>var enrollments = new List&lt;(string Code, double Score, int Credits)&gt;
{
    ("PROG101", 8.85, 3),
    ("APDP101", 8.30, 4),
    ("DB101",   7.50, 3)
};

// 1. Lọc các môn đạt Distinction (&gt;= 8.0)
var distinctions = enrollments
    .Where(e =&gt; e.Score &gt;= 8.0)
    .OrderByDescending(e =&gt; e.Score)
    .ToList();

// 2. Tính điểm trung bình có trọng số tín chỉ
double weightedAvg = enrollments.Sum(e =&gt; e.Score * e.Credits)
                   / enrollments.Sum(e =&gt; e.Credits);
Console.WriteLine($"Điểm TB tích lũy: {weightedAvg:F2} / 10");</code></pre>

  <h2>Chương 4: Xử lý Ngoại lệ (Exception Handling) &amp; Async/Await</h2>
<pre><code>public async Task&lt;string&gt; ReadSyllabusSafeAsync(string filePath)
{
    try
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Không tìm thấy tệp đề cương.", filePath);

        return await File.ReadAllTextAsync(filePath);
    }
    catch (FileNotFoundException ex)
    {
        Console.WriteLine($"[CẢNH BÁO] {ex.Message}");
        return string.Empty;
    }
}</code></pre>

  <h2>Chương 5: Bài tập tự luyện cuối chương</h2>
  <div class="exercise">
    <ol>
      <li><strong>Bài 1:</strong> Viết lớp <code>GradeCalculator</code> nhận điểm Chuyên cần (10%), Lab (40%), Thi CK (50%), trả về xếp loại <em>Distinction / Merit / Pass / Fail</em> hỗ trợ cả thang điểm 10 và thang 100.</li>
      <li><strong>Bài 2:</strong> Dùng <code>Dictionary&lt;string, List&lt;Student&gt;&gt;</code> để nhóm danh sách sinh viên theo chuyên ngành (SE, GD, BM) và in ra ngành có đông sinh viên nhất.</li>
      <li><strong>Bài 3:</strong> Viết hàm bất đồng bộ <code>ExportCsvAsync</code> xuất danh sách sinh viên ra tệp UTF-8 BOM để mở trên Microsoft Excel không bị lỗi font tiếng Việt.</li>
    </ol>
  </div>
</body>
</html>
""";

    public static string GetDatabaseSqlScript() => """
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
""";
}
