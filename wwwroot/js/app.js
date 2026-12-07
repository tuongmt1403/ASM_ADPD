/**
 * SIMS - Student Information Management System
 * Enterprise Single Page Application Controller
 * Strict SOLID principles & Clean Architecture implementation
 */

// Application Global State
let currentToken = localStorage.getItem('sims_jwt') || '';
let currentUser = null;
try {
  currentUser = JSON.parse(localStorage.getItem('sims_user') || 'null');
} catch(e) {
  currentUser = null;
}

// Global cached datasets for responsive UI
let cachedUsers = [];
let cachedCourses = [];
let cachedSections = [];
let cachedEnrollments = [];
let cachedMajors = [];
let cachedRequests = [];
let cachedNotifications = [];
let cachedAnnouncements = [];

// Session check interval timer
let sessionCheckTimer = null;

// =========================================================================
// GLOBAL FETCH INTERCEPTOR FOR BEARER AUTH & 401 REDIRECTION
// =========================================================================
const originalFetch = window.fetch;
window.fetch = async function (...args) {
  let [resource, config] = args;

  // Auto-inject Authorization Bearer header for /api requests if token exists
  if (typeof resource === 'string' && resource.startsWith('/api') && currentToken) {
    config = config || {};
    if (!config.headers) {
      config.headers = { 'Authorization': `Bearer ${currentToken}` };
    } else if (config.headers instanceof Headers) {
      if (!config.headers.has('Authorization')) {
        config.headers.append('Authorization', `Bearer ${currentToken}`);
      }
    } else if (typeof config.headers === 'object') {
      if (!config.headers['Authorization']) {
        config.headers['Authorization'] = `Bearer ${currentToken}`;
      }
    }
    args[1] = config;
  }

  const response = await originalFetch.apply(this, args);

  // If 401 Unauthorized occurs on an API call (except login attempt), immediately redirect to /login
  if (response.status === 401 && typeof resource === 'string' && resource.startsWith('/api') && !resource.includes('/api/auth/login')) {
    console.warn('API returned 401 Unauthorized for:', resource);
    if (currentToken) {
      currentToken = '';
      currentUser = null;
      localStorage.removeItem('sims_jwt');
      localStorage.removeItem('sims_user');
      if (sessionCheckTimer) clearInterval(sessionCheckTimer);
      showToast('Phiên làm việc đã hết hạn hoặc không hợp lệ. Vui lòng đăng nhập lại.', 'error');
    }
    ProtectedRoute('/login');
  }

  return response;
};

// =========================================================================
// 1. ROUTER & PROTECTED ROUTE SYSTEM
// =========================================================================

/**
 * Validates JWT token presence and expiry.
 */
function isTokenValid(token) {
  if (!token || typeof token !== 'string') return false;
  try {
    const parts = token.split('.');
    if (parts.length !== 3) return false;
    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    const jsonPayload = decodeURIComponent(
      atob(base64)
        .split('')
        .map(c => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    );
    const payload = JSON.parse(jsonPayload);
    if (payload.exp) {
      const nowSeconds = Math.floor(Date.now() / 1000);
      if (payload.exp <= nowSeconds) {
        return false;
      }
    }
    return true;
  } catch (err) {
    return false;
  }
}

/**
 * Decodes JWT Payload for Claim Inspector
 */
function decodeJwt(token) {
  try {
    const parts = token.split('.');
    if (parts.length !== 3) return null;
    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    return JSON.parse(atob(base64));
  } catch (e) {
    return null;
  }
}

/**
 * ProtectedRoute Guard
 * Verifies authentication token before rendering any page.
 * Enforces Role-Based Access Control (RBAC).
 */
function ProtectedRoute(targetPath) {
  let path = targetPath || window.location.pathname || '/dashboard';
  if (path === '/' || path === '') path = '/dashboard';

  const validAuth = isTokenValid(currentToken);

  if (!validAuth) {
    if (currentToken) {
      currentToken = '';
      currentUser = null;
      localStorage.removeItem('sims_jwt');
      localStorage.removeItem('sims_user');
      showToast('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.', 'error');
    }

    document.getElementById('loginView').classList.remove('hidden');
    document.getElementById('appView').classList.add('hidden');

    if (window.location.pathname !== '/login') {
      window.history.replaceState({ path: '/login' }, '', '/login');
    }
    return false;
  }

  // If user is authenticated and is on /login -> redirect to /dashboard
  if (path === '/login') {
    path = '/dashboard';
  }

  document.getElementById('loginView').classList.add('hidden');
  document.getElementById('appView').classList.remove('hidden');

  if (window.location.pathname !== path) {
    window.history.pushState({ path }, '', path);
  }

  // RBAC Permission Checking
  const role = currentUser ? currentUser.role : 'Student';
  const adminOnlyRoutes = ['/users', '/sections', '/requests', '/reports', '/roles'];
  const instructorOnlyRoutes = ['/teaching', '/attendance', '/gradebook'];
  const studentOnlyRoutes = ['/progress', '/timetable', '/registration', '/my-grades', '/student-requests'];

  if (adminOnlyRoutes.includes(path) && role !== 'Admin') {
    showToast('Bạn không có quyền quản trị để truy cập trang này.', 'error');
    path = '/dashboard';
  } else if (instructorOnlyRoutes.includes(path) && role !== 'Instructor' && role !== 'Admin') {
    showToast('Trang này chỉ dành cho Giảng viên giảng dạy.', 'error');
    path = '/dashboard';
  } else if (studentOnlyRoutes.includes(path) && role !== 'Student') {
    // Only student or admin preview
  }

  renderView(path);
  return true;
}

/**
 * Programmatic Navigation
 */
function navigate(path) {
  ProtectedRoute(path);
  const sb = document.getElementById('mainSidebar');
  if (sb) sb.classList.remove('mobile-open');
}

window.addEventListener('popstate', (e) => {
  const path = (e.state && e.state.path) ? e.state.path : window.location.pathname;
  ProtectedRoute(path);
});

// =========================================================================
// 2. AUTHENTICATION & SESSION MANAGEMENT
// =========================================================================

function quickFill(email, pwd) {
  const emailInput = document.getElementById('loginEmail');
  const pwdInput = document.getElementById('loginPassword');
  if (emailInput) emailInput.value = email;
  if (pwdInput) pwdInput.value = pwd;
  
  // Instant auto-submit for swift testing
  const form = document.getElementById('loginForm');
  if (form) {
    handleLogin(new Event('submit'));
  }
}

function togglePasswordVisibility(fieldId) {
  const input = document.getElementById(fieldId);
  input.type = input.type === 'password' ? 'text' : 'password';
}

async function handleLogin(e) {
  e.preventDefault();
  const submitBtn = document.getElementById('loginSubmitBtn');
  const email = document.getElementById('loginEmail').value.trim();
  const password = document.getElementById('loginPassword').value;

  submitBtn.disabled = true;
  submitBtn.innerHTML = `
    <svg style="animation: spin 1s linear infinite;" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M21 12a9 9 0 1 1-6.219-8.56"/></svg>
    <span>Đang xác thực bảo mật...</span>
  `;

  try {
    const res = await fetch('/api/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password })
    });
    const result = await res.json();

    if (result.success && result.data && result.data.token) {
      currentToken = result.data.token;
      currentUser = result.data.user;

      localStorage.setItem('sims_jwt', currentToken);
      localStorage.setItem('sims_user', JSON.stringify(currentUser));

      showToast(`Đăng nhập thành công! Xin chào ${currentUser.fullName} (${currentUser.role}).`, 'success');
      
      updateAppHeaderAndSidebar();
      startSessionTimer();
      refreshAllData();
      navigate('/dashboard');
    } else {
      showToast(result.message || 'Sai thông tin đăng nhập hoặc tài khoản đã bị khóa.', 'error');
    }
  } catch (err) {
    showToast('Lỗi kết nối máy chủ: ' + err.message, 'error');
  } finally {
    submitBtn.disabled = false;
    submitBtn.innerHTML = '<span>Đăng Nhập Vào Hệ Thống</span>';
  }
}

function logout() {
  currentToken = '';
  currentUser = null;
  localStorage.removeItem('sims_jwt');
  localStorage.removeItem('sims_user');
  if (sessionCheckTimer) clearInterval(sessionCheckTimer);
  showToast('Đã đăng xuất khỏi hệ thống.', 'info');
  ProtectedRoute('/login');
}

function startSessionTimer() {
  if (sessionCheckTimer) clearInterval(sessionCheckTimer);
  // Auto-check session timeout every 60 seconds
  sessionCheckTimer = setInterval(() => {
    if (!isTokenValid(currentToken)) {
      logout();
    }
  }, 60000);
}

function authHeader() {
  return {
    'Content-Type': 'application/json',
    'Authorization': `Bearer ${currentToken}`
  };
}

// =========================================================================
// 3. DYNAMIC SIDEBAR RENDERING BY ROLE
// =========================================================================

function updateAppHeaderAndSidebar() {
  if (!currentUser) return;

  const initial = (currentUser.fullName || 'U').charAt(0).toUpperCase();
  const avatarEl = document.getElementById('sidebarAvatar');
  const nameEl = document.getElementById('sidebarUserName');
  const roleEl = document.getElementById('sidebarUserRole');
  const roleTitleEl = document.getElementById('sidebarRoleTitle');

  if (avatarEl) avatarEl.textContent = initial;
  if (nameEl) nameEl.textContent = currentUser.fullName;
  if (roleEl) roleEl.textContent = currentUser.role;

  if (roleTitleEl) {
    if (currentUser.role === 'Admin') roleTitleEl.textContent = 'Phòng Đào Tạo';
    else if (currentUser.role === 'Instructor') roleTitleEl.textContent = 'Cổng Giảng Viên';
    else roleTitleEl.textContent = 'Cổng Sinh Viên';
  }

  renderSidebarNav();
}

function renderSidebarNav() {
  const nav = document.getElementById('sidebarNav');
  if (!nav || !currentUser) return;

  const role = currentUser.role;
  let html = '';

  // 1. Dashboard (All roles)
  html += `
    <div class="nav-section-title">Hệ thống</div>
    <a class="nav-item" data-route="/dashboard" onclick="navigate('/dashboard')">
      <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="3" width="7" height="7"/><rect x="14" y="3" width="7" height="7"/><rect x="14" y="14" width="7" height="7"/><rect x="3" y="14" width="7" height="7"/></svg>
      <span>Bảng điều khiển</span>
    </a>
    <a class="nav-item" data-route="/announcements" onclick="navigate('/announcements')">
      <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"/><path d="M13.73 21a2 2 0 0 1-3.46 0"/></svg>
      <span>Bảng tin & Thông báo</span>
    </a>
  `;

  // 2. Admin Specific Nav
  if (role === 'Admin') {
    html += `
      <div class="nav-section-title">Quản trị đào tạo</div>
      <a class="nav-item" data-route="/users" onclick="navigate('/users')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg>
        <span>Sinh viên & Người dùng</span>
      </a>
      <a class="nav-item" data-route="/courses" onclick="navigate('/courses')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M4 19.5A2.5 2.5 0 0 1 6.5 17H20"/><path d="M6.5 2H20v20H6.5A2.5 2.5 0 0 1 4 19.5v-15A2.5 2.5 0 0 1 6.5 2z"/></svg>
        <span>Chuyên ngành & Môn học</span>
      </a>
      <a class="nav-item" data-route="/sections" onclick="navigate('/sections')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg>
        <span>Lớp học phần & Phân bổ</span>
      </a>
      <a class="nav-item" data-route="/enrollments" onclick="navigate('/enrollments')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/><line x1="16" y1="17" x2="8" y2="17"/></svg>
        <span>Ghi danh (Enrollment)</span>
      </a>
      <a class="nav-item" data-route="/requests" onclick="navigate('/requests')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><polyline points="9 11 12 14 22 4"/><path d="M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11"/></svg>
        <span>Duyệt đơn từ sinh viên</span>
        <span class="nav-badge" id="pendingRequestsBadge">0</span>
      </a>
      <a class="nav-item" data-route="/reports" onclick="navigate('/reports')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><line x1="18" y1="20" x2="18" y2="10"/><line x1="12" y1="20" x2="12" y2="4"/><line x1="6" y1="20" x2="6" y2="14"/></svg>
        <span>Thống kê & Xuất báo cáo</span>
      </a>
      <a class="nav-item" data-route="/roles" onclick="navigate('/roles')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/></svg>
        <span>Phân quyền & Roles</span>
      </a>
      <div class="nav-section-title">Cổng Đại học</div>
      <a class="nav-item" data-route="/teaching" onclick="navigate('/teaching')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg>
        <span>Lịch giảng dạy toàn trường</span>
      </a>
      <a class="nav-item" data-route="/exams" onclick="navigate('/exams')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><path d="M9 14l2 2 4-4"/></svg>
        <span>Lịch thi học kỳ</span>
      </a>
      <a class="nav-item" data-route="/tuition" onclick="navigate('/tuition')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="2" y="5" width="20" height="14" rx="2"/><line x1="2" y1="10" x2="22" y2="10"/></svg>
        <span>Học phí & Công nợ</span>
      </a>
      <a class="nav-item" data-route="/materials" onclick="navigate('/materials')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M2 3h6a4 4 0 0 1 4 4v14a3 3 0 0 0-3-3H2z"/><path d="M22 3h-6a4 4 0 0 0-4 4v14a3 3 0 0 1 3-3h7z"/></svg>
        <span>Thư viện Tài liệu</span>
      </a>
      <a class="nav-item" data-route="/conduct" onclick="navigate('/conduct')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/></svg>
        <span>Điểm rèn luyện</span>
      </a>
    `;
  }

  // 3. Instructor Specific Nav
  if (role === 'Instructor') {
    html += `
      <div class="nav-section-title">Giảng dạy</div>
      <a class="nav-item" data-route="/teaching" onclick="navigate('/teaching')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg>
        <span>Lịch giảng dạy & Lớp</span>
      </a>
      <a class="nav-item" data-route="/attendance" onclick="navigate('/attendance')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><polyline points="16 11 18 13 22 9"/></svg>
        <span>Điểm danh trực tuyến</span>
      </a>
      <a class="nav-item" data-route="/gradebook" onclick="navigate('/gradebook')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/></svg>
        <span>Sổ điểm & Chốt điểm</span>
      </a>
      <div class="nav-section-title">Học liệu & Khảo thí</div>
      <a class="nav-item" data-route="/exams" onclick="navigate('/exams')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><path d="M9 14l2 2 4-4"/></svg>
        <span>Lịch coi thi</span>
      </a>
      <a class="nav-item" data-route="/materials" onclick="navigate('/materials')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M2 3h6a4 4 0 0 1 4 4v14a3 3 0 0 0-3-3H2z"/><path d="M22 3h-6a4 4 0 0 0-4 4v14a3 3 0 0 1 3-3h7z"/></svg>
        <span>Tài liệu & Đề cương</span>
      </a>
    `;
  }

  // 4. Student Specific Nav
  if (role === 'Student') {
    html += `
      <div class="nav-section-title">Học tập & Khảo thí</div>
      <a class="nav-item" data-route="/progress" onclick="navigate('/progress')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M22 12h-4l-3 9L9 3l-3 9H2"/></svg>
        <span>Tiến độ & Khung đào tạo</span>
      </a>
      <a class="nav-item" data-route="/timetable" onclick="navigate('/timetable')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg>
        <span>Thời khóa biểu & Điểm danh</span>
      </a>
      <a class="nav-item" data-route="/exams" onclick="navigate('/exams')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><path d="M9 14l2 2 4-4"/></svg>
        <span>Lịch thi & Phòng thi</span>
      </a>
      <a class="nav-item" data-route="/registration" onclick="navigate('/registration')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7"/><path d="M18.5 2.5a2.121 2.121 0 0 1 3 3L12 15l-4 1 1-4 9.5-9.5z"/></svg>
        <span>Đăng ký tín chỉ / Lớp</span>
      </a>
      <a class="nav-item" data-route="/my-grades" onclick="navigate('/my-grades')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="8" r="7"/><polyline points="8.21 13.89 7 23 12 20 17 23 15.79 13.88"/></svg>
        <span>Tra cứu Điểm số & GPA</span>
      </a>
      <a class="nav-item" data-route="/gpa-simulator" onclick="navigate('/gpa-simulator')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="10"/><circle cx="12" cy="12" r="6"/><circle cx="12" cy="12" r="2"/></svg>
        <span>Mô phỏng GPA & Mục tiêu</span>
        <span class="nav-badge-new">NEW</span>
      </a>
      <a class="nav-item" data-route="/materials" onclick="navigate('/materials')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M2 3h6a4 4 0 0 1 4 4v14a3 3 0 0 0-3-3H2z"/><path d="M22 3h-6a4 4 0 0 0-4 4v14a3 3 0 0 1 3-3h7z"/></svg>
        <span>Thư viện Tài liệu</span>
      </a>
      <div class="nav-section-title">Tài chính & Dịch vụ</div>
      <a class="nav-item" data-route="/tuition" onclick="navigate('/tuition')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="2" y="5" width="20" height="14" rx="2"/><line x1="2" y1="10" x2="22" y2="10"/></svg>
        <span>Học phí & Thanh toán</span>
      </a>
      <a class="nav-item" data-route="/conduct" onclick="navigate('/conduct')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/></svg>
        <span>Điểm rèn luyện</span>
      </a>
      <a class="nav-item" data-route="/student-requests" onclick="navigate('/student-requests')">
        <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg>
        <span>Dịch vụ trực tuyến (Đơn từ)</span>
      </a>
    `;
  }

  // 5. Profile & Security (All roles)
  html += `
    <div class="nav-section-title">Tài khoản</div>
    <a class="nav-item" data-route="/profile" onclick="navigate('/profile')">
      <svg class="nav-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/></svg>
      <span>Hồ sơ & Thẻ SV điện tử</span>
    </a>
  `;

  nav.innerHTML = html;
}

function toggleMobileSidebar() {
  const sb = document.getElementById('mainSidebar');
  if (sb) sb.classList.toggle('mobile-open');
}

function toggleDesktopSidebar() {
  const sb = document.getElementById('mainSidebar');
  const main = document.querySelector('.main-wrapper');
  if (sb && main) {
    sb.classList.toggle('collapsed');
    main.classList.toggle('sidebar-collapsed');
  }
}

function toggleDarkMode() {
  const isDark = document.body.classList.toggle('dark-mode');
  localStorage.setItem('sims_theme', isDark ? 'dark' : 'light');
  showToast(isDark ? 'Đã bật chế độ giao diện Tối (Dark Mode)' : 'Đã chuyển sang chế độ giao diện Sáng', 'info');
}

function handleGlobalSearch(query) {
  const dropdown = document.getElementById('globalSearchDropdown');
  if (!dropdown) return;
  const q = (query || '').trim().toLowerCase();
  if (!q) {
    dropdown.classList.add('hidden');
    return;
  }

  const navItems = Array.from(document.querySelectorAll('#sidebarNav .nav-item')).map(el => ({
    route: el.getAttribute('data-route'),
    label: el.textContent.trim()
  }));

  const matched = navItems.filter(i => i.label.toLowerCase().includes(q) || i.route.toLowerCase().includes(q));
  if (matched.length === 0) {
    dropdown.innerHTML = '<div style="padding:0.75rem; font-size:0.8rem; color:var(--text-muted); text-align:center;">Không tìm thấy chức năng phù hợp</div>';
  } else {
    dropdown.innerHTML = matched.map(m => `
      <div class="search-result-item" onclick="navigate('${m.route}'); document.getElementById('globalQuickSearch').value=''; document.getElementById('globalSearchDropdown').classList.add('hidden');">
        <span>${escapeHtml(m.label)}</span>
        <small style="color:var(--text-light);">${m.route}</small>
      </div>
    `).join('');
  }
  dropdown.classList.remove('hidden');
}

// =========================================================================
// 4. MAIN VIEW RENDERER DISPATCHER
// =========================================================================

function renderView(path) {
  // Hide all page containers
  const pageIds = [
    'Dashboard', 'Users', 'Courses', 'Sections', 'Enrollments', 'Requests',
    'Reports', 'Roles', 'Teaching', 'Attendance', 'Gradebook', 'Progress',
    'Timetable', 'Registration', 'Grades', 'StudentRequests', 'Announcements', 'Profile',
    'Exams', 'Tuition', 'Materials', 'Conduct', 'GpaSimulator'
  ];

  pageIds.forEach(id => {
    const el = document.getElementById('page' + id);
    if (el) el.classList.add('hidden');
  });

  // Update active sidebar nav item
  document.querySelectorAll('.nav-item').forEach(el => {
    if (el.getAttribute('data-route') === path) el.classList.add('active');
    else el.classList.remove('active');
  });

  const headingEl = document.getElementById('pageHeading');
  const breadcrumbEl = document.getElementById('pageBreadcrumb');

  switch (path) {
    case '/dashboard':
      showPage('pageDashboard');
      headingEl.textContent = 'Bảng điều khiển hệ thống';
      breadcrumbEl.textContent = 'SIMS > Tổng quan hệ thống';
      renderDashboardView();
      break;

    case '/users':
      showPage('pageUsers');
      headingEl.textContent = 'Quản lý Sinh viên & Người dùng';
      breadcrumbEl.textContent = 'SIMS > Quản trị > Hồ sơ người dùng';
      renderUsersView();
      break;

    case '/courses':
      showPage('pageCourses');
      headingEl.textContent = 'Quản lý Chuyên ngành & Môn học';
      breadcrumbEl.textContent = 'SIMS > Chương trình đào tạo > Danh mục môn học';
      renderCoursesView();
      break;

    case '/sections':
      showPage('pageSections');
      headingEl.textContent = 'Quản lý Lớp học phần & Phân bổ';
      breadcrumbEl.textContent = 'SIMS > Đào tạo > Phân công lớp & phòng học';
      renderSectionsView();
      break;

    case '/enrollments':
      showPage('pageEnrollments');
      headingEl.textContent = 'Phân bổ & Ghi danh (Enrollment)';
      breadcrumbEl.textContent = 'SIMS > Nghiệp vụ đào tạo > Strategy Pattern Check';
      renderEnrollmentsView();
      break;

    case '/requests':
      showPage('pageRequests');
      headingEl.textContent = 'Duyệt Đơn Từ Trực Tuyến Sinh Viên';
      breadcrumbEl.textContent = 'SIMS > Dịch vụ sinh viên > Phê duyệt đơn';
      renderRequestsView();
      break;

    case '/reports':
      showPage('pageReports');
      headingEl.textContent = 'Báo cáo & Thống kê Đào tạo';
      breadcrumbEl.textContent = 'SIMS > Thống kê & Xuất file CSV';
      renderReportsView();
      break;

    case '/roles':
      showPage('pageRoles');
      headingEl.textContent = 'Quản lý Vai trò & Phân quyền (RBAC)';
      breadcrumbEl.textContent = 'SIMS > Quản trị > Vai trò người dùng';
      renderRolesView();
      break;

    case '/teaching':
      showPage('pageTeaching');
      headingEl.textContent = 'Lịch Giảng Dạy & Lớp Phụ Trách';
      breadcrumbEl.textContent = 'SIMS > Giảng viên > Thời khóa biểu giảng dạy';
      renderTeachingView();
      break;

    case '/attendance':
      showPage('pageAttendance');
      headingEl.textContent = 'Điểm Danh Trực Tuyến & Cảnh Báo Vắng';
      breadcrumbEl.textContent = 'SIMS > Giảng viên > Điểm danh học viên';
      renderAttendanceView();
      break;

    case '/gradebook':
      showPage('pageGradebook');
      headingEl.textContent = 'Sổ Điểm Lớp Học Phần & Chốt Điểm';
      breadcrumbEl.textContent = 'SIMS > Giảng viên > Nhập điểm thành phần & CSV';
      renderGradebookView();
      break;

    case '/progress':
      showPage('pageProgress');
      headingEl.textContent = 'Hồ Sơ & Khung Chương Trình Đào Tạo';
      breadcrumbEl.textContent = 'SIMS > Sinh viên > Lộ trình học tập';
      renderProgressView();
      break;

    case '/timetable':
      showPage('pageTimetable');
      headingEl.textContent = 'Thời Khóa Biểu & Lịch Sử Điểm Danh';
      breadcrumbEl.textContent = 'SIMS > Sinh viên > Lịch học theo tuần';
      renderTimetableView();
      break;

    case '/registration':
      showPage('pageRegistration');
      headingEl.textContent = 'Đăng Ký Tín Chỉ & Lớp Học Phần';
      breadcrumbEl.textContent = 'SIMS > Đăng ký trực tuyến > Strategy Validation';
      renderRegistrationView();
      break;

    case '/my-grades':
      showPage('pageGrades');
      headingEl.textContent = 'Tra Cứu Điểm Số & GPA Tích Lũy';
      breadcrumbEl.textContent = 'SIMS > Kết quả học tập > Bảng điểm cá nhân';
      renderMyGradesView();
      break;

    case '/student-requests':
      showPage('pageStudentRequests');
      headingEl.textContent = 'Dịch Vụ Sinh Viên Trực Tuyến';
      breadcrumbEl.textContent = 'SIMS > Dịch vụ một cửa > Nộp đơn trực tuyến';
      renderStudentRequestsView();
      break;

    case '/announcements':
      showPage('pageAnnouncements');
      headingEl.textContent = 'Bảng Tin & Thông Báo Nhà Trường';
      breadcrumbEl.textContent = 'SIMS > Tin tức đào tạo';
      renderAnnouncementsView();
      break;

    case '/profile':
      showPage('pageProfile');
      headingEl.textContent = 'Hồ Sơ Tài Khoản & Thẻ Sinh Viên Điện Tử';
      breadcrumbEl.textContent = 'SIMS > Tài khoản > Hồ sơ & Bảo mật JWT';
      renderProfileView();
      break;

    case '/exams':
      showPage('pageExams');
      headingEl.textContent = 'Lịch Thi Kết Thúc Học Phần';
      breadcrumbEl.textContent = 'SIMS > Khảo thí > Lịch thi & Điều kiện dự thi';
      renderExamsView();
      break;

    case '/tuition':
      showPage('pageTuition');
      headingEl.textContent = 'Học Phí & Thanh Toán Công Nợ';
      breadcrumbEl.textContent = 'SIMS > Tài chính > Học phí & VietQR';
      renderTuitionView();
      break;

    case '/materials':
      showPage('pageMaterials');
      headingEl.textContent = 'Thư Viện Tài Liệu & Đề Cương Môn Học';
      breadcrumbEl.textContent = 'SIMS > Học liệu số > Syllabus, Slide & Lab';
      renderMaterialsView();
      break;

    case '/conduct':
      showPage('pageConduct');
      headingEl.textContent = 'Điểm Rèn Luyện & Hoạt Động Ngoại Khóa';
      breadcrumbEl.textContent = 'SIMS > Công tác sinh viên > Điểm rèn luyện';
      renderConductView();
      break;

    case '/gpa-simulator':
      showPage('pageGpaSimulator');
      headingEl.textContent = 'Mô Phỏng Điểm GPA & Dự Đoán Tốt Nghiệp';
      breadcrumbEl.textContent = 'SIMS > Học tập > Phòng mô phỏng GPA thông minh';
      renderGpaSimulatorView();
      break;

    default:
      showPage('pageDashboard');
      renderDashboardView();
      break;
  }
}

function showPage(pageId) {
  const el = document.getElementById(pageId);
  if (el) el.classList.remove('hidden');
}

// =========================================================================
// 5. DATA REFRESH & NOTIFICATIONS
// =========================================================================

async function refreshAllData() {
  if (!isTokenValid(currentToken)) return;
  await Promise.allSettled([
    loadUsers(),
    loadCourses(),
    loadSections(),
    loadEnrollments(),
    loadMajors(),
    loadNotifications(),
    loadAnnouncements()
  ]);
}

async function loadNotifications() {
  if (!isTokenValid(currentToken)) return;
  try {
    const res = await fetch('/api/notifications', { headers: authHeader() });
    const json = await res.json();
    if (json.success && json.data) {
      cachedNotifications = json.data;
      updateNotifBadge();
    }
  } catch (e) {
    console.error(e);
  }
}

function updateNotifBadge() {
  const badge = document.getElementById('notifBadge');
  const unreadCount = cachedNotifications.filter(n => !n.isRead).length;
  if (badge) {
    if (unreadCount > 0) {
      badge.textContent = unreadCount;
      badge.classList.remove('hidden');
    } else {
      badge.classList.add('hidden');
    }
  }

  const list = document.getElementById('notifList');
  if (list) {
    if (cachedNotifications.length === 0) {
      list.innerHTML = '<div style="padding: 1.5rem; text-align: center; color: var(--text-muted); font-size: 0.8rem;">Không có thông báo mới.</div>';
    } else {
      list.innerHTML = cachedNotifications.map(n => `
        <div class="notif-item ${n.isRead ? '' : 'unread'}" onclick="markNotifRead('${n.id}')">
          <div class="notif-item-title">${escapeHtml(n.title)}</div>
          <div style="font-size: 0.78rem; color: var(--text-muted);">${escapeHtml(n.content)}</div>
          <div class="notif-item-time">${new Date(n.createdAt).toLocaleTimeString('vi-VN')} • ${new Date(n.createdAt).toLocaleDateString('vi-VN')}</div>
        </div>
      `).join('');
    }
  }
}

function toggleNotifDropdown() {
  const d = document.getElementById('notifDropdown');
  if (d) d.classList.toggle('hidden');
}

async function markNotifRead(id) {
  try {
    await fetch(`/api/notifications/${id}/read`, { method: 'PUT', headers: authHeader() });
    loadNotifications();
  } catch (e) { }
}

async function loadAnnouncements() {
  try {
    const res = await fetch('/api/notifications/announcements');
    const json = await res.json();
    if (json.success && json.data) {
      cachedAnnouncements = json.data;
    }
  } catch (e) { }
}

async function loadUsers() {
  if (!isTokenValid(currentToken)) return;
  if (!currentUser || currentUser.role !== 'Admin') return;
  try {
    const res = await fetch('/api/users');
    const json = await res.json();
    if (json.success && json.data) cachedUsers = json.data;
  } catch (e) { }
}

async function loadCourses() {
  if (!isTokenValid(currentToken)) return;
  try {
    const res = await fetch('/api/courses');
    const json = await res.json();
    if (json.success && json.data) cachedCourses = json.data;
  } catch (e) { }
}

async function loadSections() {
  if (!isTokenValid(currentToken)) return;
  try {
    const res = await fetch('/api/classsections');
    const json = await res.json();
    if (json.success && json.data) cachedSections = json.data;
  } catch (e) { }
}

async function loadEnrollments() {
  if (!isTokenValid(currentToken)) return;
  if (!currentUser) return;
  try {
    const url = currentUser.role === 'Student' ? '/api/enrollments/my-courses' : '/api/enrollments';
    const res = await fetch(url);
    const json = await res.json();
    if (json.success && json.data) cachedEnrollments = json.data;
  } catch (e) { }
}

async function loadMajors() {
  if (!isTokenValid(currentToken)) return;
  try {
    const res = await fetch('/api/majors');
    const json = await res.json();
    if (json.success && json.data) cachedMajors = json.data;
  } catch (e) { }
}

// =========================================================================
// 6. SPECIFIC VIEW IMPLEMENTATIONS
// =========================================================================

// --- VIEW 1: DASHBOARD ---
function renderDashboardView() {
  const container = document.getElementById('pageDashboard');
  const role = currentUser ? currentUser.role : 'Student';
  const stuCount = cachedUsers.filter(u => u.role === 'Student').length;
  const courseCount = cachedCourses.length;
  const secCount = cachedSections.length;
  const enrollCount = cachedEnrollments.length;

  const hour = new Date().getHours();
  const greeting = hour < 12 ? 'Chào buổi sáng' : (hour < 18 ? 'Chào buổi chiều' : 'Chào buổi tối');
  const todayStr = new Date().toLocaleDateString('vi-VN', { weekday: 'long', day: '2-digit', month: '2-digit', year: 'numeric' });

  let quickActionsHtml = '';
  if (role === 'Student') {
    quickActionsHtml = `
      <button class="btn-glass" onclick="navigate('/exams')">📅 Xem Lịch thi</button>
      <button class="btn-glass" onclick="navigate('/tuition')">💳 Học phí & Công nợ</button>
      <button class="btn-glass" onclick="navigate('/materials')">📚 Tài liệu môn học</button>
      <button class="btn-glass" onclick="navigate('/my-grades')">🏆 Bảng điểm GPA</button>
    `;
  } else if (role === 'Instructor') {
    quickActionsHtml = `
      <button class="btn-glass" onclick="navigate('/attendance')">✓ Điểm danh lớp</button>
      <button class="btn-glass" onclick="navigate('/gradebook')">📝 Nhập điểm</button>
      <button class="btn-glass" onclick="navigate('/materials')">📚 Đăng tài liệu</button>
      <button class="btn-glass" onclick="navigate('/exams')">📅 Lịch coi thi</button>
    `;
  } else {
    quickActionsHtml = `
      <button class="btn-glass" onclick="navigate('/users')">👥 Quản lý Sinh viên</button>
      <button class="btn-glass" onclick="navigate('/exams')">📅 Xếp Lịch thi</button>
      <button class="btn-glass" onclick="navigate('/tuition')">💳 Quản lý Học phí</button>
      <button class="btn-glass" onclick="navigate('/reports')">📊 Báo cáo Thống kê</button>
    `;
  }

  container.innerHTML = `
    <!-- Executive University Welcome Banner -->
    <div class="welcome-banner">
      <div>
        <div style="font-size:0.78rem; color:#93c5fd; font-weight:600; margin-bottom:4px; text-transform:capitalize;">
          ${todayStr} • Học kỳ Fall 2026
        </div>
        <h2>${greeting}, ${escapeHtml(currentUser ? currentUser.fullName : 'Người dùng')} 👋</h2>
        <p>Chào mừng bạn trở lại Cổng thông tin Đào tạo Đại học SIMS (${role === 'Admin' ? 'Phòng Đào Tạo' : role === 'Instructor' ? 'Giảng viên' : 'Sinh viên'}${currentUser && currentUser.studentCode ? ' • MSSV: ' + currentUser.studentCode : ''}).</p>
      </div>
      <div class="welcome-actions">
        ${quickActionsHtml}
      </div>
    </div>

    <!-- Top Stat Metrics -->
    <div class="stats-grid">
      <div class="stat-card" style="cursor:pointer;" onclick="navigate('${role === 'Admin' ? '/users' : '/timetable'}')">
        <div class="stat-icon-wrapper stat-icon-blue">
          <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/></svg>
        </div>
        <div>
          <div class="stat-value">${role === 'Student' ? enrollCount : (stuCount || enrollCount)}</div>
          <div class="stat-label">${role === 'Student' ? 'Học phần đã ghi danh' : 'Sinh viên hệ thống'}</div>
        </div>
      </div>

      <div class="stat-card" style="cursor:pointer;" onclick="navigate('${role === 'Student' ? '/materials' : '/courses'}')">
        <div class="stat-icon-wrapper stat-icon-purple">
          <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M4 19.5A2.5 2.5 0 0 1 6.5 17H20"/><path d="M6.5 2H20v20H6.5A2.5 2.5 0 0 1 4 19.5v-15A2.5 2.5 0 0 1 6.5 2z"/></svg>
        </div>
        <div>
          <div class="stat-value">${courseCount}</div>
          <div class="stat-label">Môn học chương trình</div>
        </div>
      </div>

      <div class="stat-card" style="cursor:pointer;" onclick="navigate('${role === 'Student' ? '/exams' : '/sections'}')">
        <div class="stat-icon-wrapper stat-icon-emerald">
          <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg>
        </div>
        <div>
          <div class="stat-value">${secCount}</div>
          <div class="stat-label">Lớp học phần mở</div>
        </div>
      </div>

      <div class="stat-card" style="cursor:pointer;" onclick="navigate('${role === 'Instructor' ? '/materials' : '/conduct'}')">
        <div class="stat-icon-wrapper stat-icon-amber">
          <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/></svg>
        </div>
        <div>
          <div class="stat-value">Fall 2026</div>
          <div class="stat-label">Học kỳ đang hoạt động</div>
        </div>
      </div>
    </div>

    <!-- Quick Announcements & Action Row -->
    <div style="display: grid; grid-template-columns: 2fr 1fr; gap: 1.5rem;">
      <div class="card">
        <div class="card-header">
          <div class="card-title">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"/><path d="M13.73 21a2 2 0 0 1-3.46 0"/></svg>
            Bảng Tin & Thông Báo Mới Nhất
          </div>
          <button class="btn btn-outline btn-sm" onclick="navigate('/announcements')">Xem tất cả</button>
        </div>

        <div style="display: flex; flex-direction: column; gap: 12px;">
          ${cachedAnnouncements.slice(0, 3).map(a => `
            <div style="padding: 1rem; background: var(--bg-subtle); border: 1px solid var(--border-color); border-radius: var(--radius-md);">
              <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 4px;">
                <strong style="color: var(--primary); font-size: 0.95rem;">${a.isPinned ? '📌 ' : ''}${escapeHtml(a.title)}</strong>
                <span class="badge badge-default">${escapeHtml(a.category)}</span>
              </div>
              <p style="font-size: 0.85rem; color: var(--text-muted); line-height: 1.5;">${escapeHtml(a.content)}</p>
              <div style="font-size: 0.72rem; color: var(--text-light); margin-top: 6px;">Đăng bởi: ${escapeHtml(a.authorName)} • ${new Date(a.createdAt).toLocaleDateString('vi-VN')}</div>
            </div>
          `).join('') || '<div style="color: var(--text-muted); font-size: 0.85rem;">Chưa có thông báo.</div>'}
        </div>
      </div>

      <!-- Quick Actions by Role -->
      <div class="card">
        <div class="card-header">
          <div class="card-title">⚡ Lối tắt chức năng (${role})</div>
        </div>
        <div style="display: flex; flex-direction: column; gap: 10px;">
          ${role === 'Admin' ? `
            <button class="btn btn-outline" style="justify-content: flex-start;" onclick="navigate('/users')">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/></svg>
              Quản lý sinh viên & Import CSV
            </button>
            <button class="btn btn-outline" style="justify-content: flex-start;" onclick="navigate('/sections')">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"/></svg>
              Mở lớp học phần mới
            </button>
            <button class="btn btn-outline" style="justify-content: flex-start;" onclick="navigate('/requests')">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"><polyline points="9 11 12 14 22 4"/></svg>
              Duyệt đơn từ trực tuyến
            </button>
            <button class="btn btn-outline" style="justify-content: flex-start;" onclick="navigate('/reports')">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"><line x1="18" y1="20" x2="18" y2="10"/><line x1="12" y1="20" x2="12" y2="4"/><line x1="6" y1="20" x2="6" y2="14"/></svg>
              Xuất báo cáo & Dữ liệu CSV
            </button>
          ` : role === 'Instructor' ? `
            <button class="btn btn-outline" style="justify-content: flex-start;" onclick="navigate('/teaching')">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"/></svg>
              Xem thời khóa biểu giảng dạy
            </button>
            <button class="btn btn-outline" style="justify-content: flex-start;" onclick="navigate('/attendance')">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"><polyline points="16 11 18 13 22 9"/></svg>
              Điểm danh & Kiểm tra cấm thi
            </button>
            <button class="btn btn-outline" style="justify-content: flex-start;" onclick="navigate('/gradebook')">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/></svg>
              Nhập điểm thành phần & Chốt điểm
            </button>
          ` : `
            <button class="btn btn-outline" style="justify-content: flex-start;" onclick="navigate('/progress')">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M22 12h-4l-3 9L9 3l-3 9H2"/></svg>
              Xem tiến độ & Khung đào tạo
            </button>
            <button class="btn btn-outline" style="justify-content: flex-start;" onclick="navigate('/timetable')">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="10"/></svg>
              Xem thời khóa biểu & Số buổi nghỉ
            </button>
            <button class="btn btn-outline" style="justify-content: flex-start;" onclick="navigate('/registration')">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7"/></svg>
              Đăng ký tín chỉ / Lớp học phần
            </button>
            <button class="btn btn-outline" style="justify-content: flex-start;" onclick="navigate('/my-grades')">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="8" r="7"/></svg>
              Tra cứu Điểm & GPA tích lũy
            </button>
            <button class="btn btn-outline" style="justify-content: flex-start;" onclick="navigate('/student-requests')">
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg>
              Gửi đơn xin chuyển lớp / bảo lưu
            </button>
          `}
        </div>
      </div>
    </div>
  `;
}

// --- VIEW 2: ADMIN - USERS & STUDENTS MANAGEMENT ---
let userPage = 1;
let userPageSize = 10;
let userSearch = '';
let userMajor = 'ALL';
let userStatus = 'ALL';

async function renderUsersView() {
  const container = document.getElementById('pageUsers');
  container.innerHTML = `
    <div class="card">
      <div class="card-header">
        <div>
          <div class="card-title">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg>
            Quản Lý Sinh Viên & Người Dùng
          </div>
          <div class="card-subtitle">Hỗ trợ tìm kiếm nâng cao, phân trang, sinh mã tự động và nhập/xuất file CSV</div>
        </div>
        <div style="display: flex; gap: 8px;">
          <button class="btn btn-outline btn-sm" onclick="exportStudentsCsv()">
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="7 10 12 15 17 10"/><line x1="12" y1="15" x2="12" y2="3"/></svg>
            Xuất CSV
          </button>
          <button class="btn btn-outline btn-sm" onclick="openModal('importCsvModal')">
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="17 8 12 3 7 8"/><line x1="12" y1="3" x2="12" y2="15"/></svg>
            Nhập CSV Hàng Loạt
          </button>
          <button class="btn btn-primary btn-sm" onclick="openModal('createUserModal')">
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><line x1="12" y1="8" x2="12" y2="16"/><line x1="8" y1="12" x2="16" y2="12"/></svg>
            Thêm Mới
          </button>
        </div>
      </div>

      <!-- Advanced Filter Toolbar -->
      <div style="display: grid; grid-template-columns: 2fr 1fr 1fr auto; gap: 10px; margin-bottom: 1.25rem;">
        <input type="text" id="filterUserSearch" class="form-control" placeholder="Tìm kiếm theo Mã SV, Họ tên, Email..." oninput="handleUserSearch(this.value)">
        <select id="filterUserMajor" class="form-control" onchange="handleUserMajorFilter(this.value)">
          <option value="ALL">Tất cả ngành</option>
          <option value="Software Engineering">Software Engineering</option>
          <option value="Graphic Design">Graphic Design</option>
          <option value="Business Management">Business Management</option>
        </select>
        <select id="filterUserStatus" class="form-control" onchange="handleUserStatusFilter(this.value)">
          <option value="ALL">Tất cả trạng thái</option>
          <option value="Active">Đang học (Active)</option>
          <option value="Suspended">Bảo lưu (Suspended)</option>
          <option value="DroppedOut">Thôi học (Dropped)</option>
          <option value="Graduated">Đã tốt nghiệp (Graduated)</option>
        </select>
        <button class="btn btn-outline" onclick="loadUsersTable()">Lọc</button>
      </div>

      <div class="table-responsive">
        <table>
          <thead>
            <tr>
              <th>Sinh viên / Họ tên</th>
              <th>Mã SV</th>
              <th>Ngành & Lớp</th>
              <th>Email</th>
              <th>Trạng thái học tập</th>
              <th>Tài khoản</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody id="userTableBody">
            <tr><td colspan="7" style="text-align:center; padding: 2rem;">Đang tải dữ liệu...</td></tr>
          </tbody>
        </table>
      </div>

      <div class="pagination-wrapper" id="userPaginationWrapper"></div>
    </div>
  `;

  loadUsersTable();
}

async function loadUsersTable() {
  const tbody = document.getElementById('userTableBody');
  const pag = document.getElementById('userPaginationWrapper');
  if (!tbody) return;

  try {
    const url = `/api/users/students-paged?search=${encodeURIComponent(userSearch)}&major=${encodeURIComponent(userMajor)}&status=${encodeURIComponent(userStatus)}&page=${userPage}&pageSize=${userPageSize}`;
    const res = await fetch(url, { headers: authHeader() });
    const json = await res.json();

    if (json.success && json.data) {
      const paged = json.data;
      if (paged.items.length === 0) {
        tbody.innerHTML = '<tr><td colspan="7" style="text-align:center; color: var(--text-muted); padding: 2rem;">Không tìm thấy sinh viên nào phù hợp.</td></tr>';
        pag.innerHTML = '';
        return;
      }

      tbody.innerHTML = paged.items.map(u => {
        const initial = (u.fullName || 'U').charAt(0).toUpperCase();
        let statusBadge = '<span class="badge badge-active">Đang học</span>';
        if (u.studyStatus === 'Suspended') statusBadge = '<span class="badge badge-suspended">Bảo lưu</span>';
        else if (u.studyStatus === 'DroppedOut') statusBadge = '<span class="badge badge-droppedout">Thôi học</span>';
        else if (u.studyStatus === 'Graduated') statusBadge = '<span class="badge badge-graduated">Đã tốt nghiệp</span>';

        return `
          <tr>
            <td>
              <div style="display: flex; align-items: center; gap: 8px;">
                <div class="avatar-circle" style="width: 32px; height: 32px; font-size: 0.8rem;">${initial}</div>
                <div>
                  <strong>${escapeHtml(u.fullName)}</strong>
                  <br><small style="color: var(--text-muted);">${escapeHtml(u.phoneNumber || 'Chưa có SĐT')}</small>
                </div>
              </div>
            </td>
            <td><strong style="color: var(--primary);">${escapeHtml(u.studentCode || '-')}</strong></td>
            <td>
              <strong>${escapeHtml(u.major || 'CNTT')}</strong>
              <br><small style="color: var(--text-light);">${escapeHtml(u.adminClass || 'SE1801')}</small>
            </td>
            <td>${escapeHtml(u.email)}</td>
            <td>
              <select class="form-control" style="padding: 2px 6px; font-size: 0.75rem; width: auto;" onchange="updateStudentStudyStatus('${u.id}', this.value)">
                <option value="Active" ${u.studyStatus === 'Active' ? 'selected' : ''}>Đang học (Active)</option>
                <option value="Suspended" ${u.studyStatus === 'Suspended' ? 'selected' : ''}>Bảo lưu (Suspended)</option>
                <option value="DroppedOut" ${u.studyStatus === 'DroppedOut' ? 'selected' : ''}>Thôi học (Dropped)</option>
                <option value="Graduated" ${u.studyStatus === 'Graduated' ? 'selected' : ''}>Tốt nghiệp (Graduated)</option>
              </select>
            </td>
            <td>
              ${u.isActive 
                ? '<span style="color:var(--success); font-weight:600; font-size:0.8rem;">✓ Hoạt động</span>' 
                : '<span style="color:var(--danger); font-weight:600; font-size:0.8rem;">✕ Đã khóa</span>'}
            </td>
            <td>
              <div style="display: flex; gap: 6px;">
                <button class="btn btn-outline btn-sm" onclick="toggleUserActive('${u.id}', ${!u.isActive})" title="${u.isActive ? 'Khóa tài khoản' : 'Mở khóa tài khoản'}">
                  ${u.isActive ? 'Khóa' : 'Mở'}
                </button>
                <button class="btn btn-outline btn-sm" onclick="resetUserPassword('${u.id}')" title="Cấp lại mật khẩu mặc định (123456)">
                  Cấp lại MK
                </button>
                <button class="btn btn-danger-outline btn-sm" onclick="deleteUser('${u.id}')" title="Xóa tài khoản">
                  Xóa
                </button>
              </div>
            </td>
          </tr>
        `;
      }).join('');

      // Render Pagination
      pag.innerHTML = `
        <div>Hiển thị trang ${paged.page} / ${paged.totalPages || 1} (Tổng cộng ${paged.totalCount} sinh viên)</div>
        <div class="pagination-controls">
          <button class="btn btn-outline btn-sm" ${paged.page <= 1 ? 'disabled' : ''} onclick="changeUserPage(${paged.page - 1})">Trang trước</button>
          <button class="btn btn-outline btn-sm" ${paged.page >= paged.totalPages ? 'disabled' : ''} onclick="changeUserPage(${paged.page + 1})">Trang sau</button>
        </div>
      `;
    }
  } catch (e) {
    tbody.innerHTML = '<tr><td colspan="7" style="color:var(--danger); text-align:center;">Lỗi tải dữ liệu.</td></tr>';
  }
}

function handleUserSearch(val) {
  userSearch = val;
  userPage = 1;
  loadUsersTable();
}

function handleUserMajorFilter(val) {
  userMajor = val;
  userPage = 1;
  loadUsersTable();
}

function handleUserStatusFilter(val) {
  userStatus = val;
  userPage = 1;
  loadUsersTable();
}

function changeUserPage(newPage) {
  userPage = newPage;
  loadUsersTable();
}

async function updateStudentStudyStatus(id, newStatus) {
  try {
    const res = await fetch(`/api/users/${id}/student-status`, {
      method: 'PUT',
      headers: authHeader(),
      body: JSON.stringify({ studyStatus: newStatus })
    });
    const json = await res.json();
    if (json.success) showToast(json.message, 'success');
    else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

async function toggleUserActive(id, newStatus) {
  try {
    const res = await fetch(`/api/users/${id}/active-status?isActive=${newStatus}`, {
      method: 'PUT',
      headers: authHeader()
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      loadUsersTable();
    } else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

async function resetUserPassword(id) {
  if (!confirm('Bạn có chắc muốn cấp lại mật khẩu mặc định (123456) cho người dùng này?')) return;
  try {
    const res = await fetch(`/api/users/${id}/reset-password`, {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify({ newPassword: '123456' })
    });
    const json = await res.json();
    if (json.success) showToast(json.message, 'success');
    else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

async function deleteUser(id) {
  if (!confirm('Bạn có chắc muốn xóa vĩnh viễn tài khoản này?')) return;
  try {
    const res = await fetch(`/api/users/${id}`, { method: 'DELETE', headers: authHeader() });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      loadUsersTable();
    } else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

function exportStudentsCsv() {
  window.open('/api/reports/export-students-csv', '_blank');
}

// --- VIEW 3: ADMIN - COURSES & MAJORS MANAGEMENT ---
function renderCoursesView() {
  const container = document.getElementById('pageCourses');
  container.innerHTML = `
    <div class="tabs">
      <div class="tab active" id="tabBtnCourses" onclick="switchCourseSubTab('courses')">📚 Danh mục Môn học (${cachedCourses.length})</div>
      <div class="tab" id="tabBtnMajors" onclick="switchCourseSubTab('majors')">🏛️ Chuyên ngành đào tạo (${cachedMajors.length})</div>
    </div>

    <!-- SUB-TAB 1: COURSES -->
    <div id="subTabCourses">
      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">Danh Mục Môn Học (Courses)</div>
            <div class="card-subtitle">Quy định số tín chỉ, học kỳ khuyến nghị và môn học tiên quyết (Prerequisites)</div>
          </div>
          <button class="btn btn-primary btn-sm" onclick="openModal('createCourseModal')">
            + Thêm Môn Học Mới
          </button>
        </div>

        <div class="table-responsive">
          <table>
            <thead>
              <tr>
                <th>Mã môn</th>
                <th>Tên môn học</th>
                <th>Tín chỉ</th>
                <th>Học kỳ gợi ý</th>
                <th>Ngành</th>
                <th>Môn tiên quyết (Prerequisites)</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              ${cachedCourses.map(c => `
                <tr>
                  <td><strong style="color:var(--primary);">${escapeHtml(c.courseCode)}</strong></td>
                  <td>
                    <strong>${escapeHtml(c.title)}</strong>
                    ${c.description ? `<br><small style="color:var(--text-muted);">${escapeHtml(c.description)}</small>` : ''}
                  </td>
                  <td><span class="solid-pill">${c.credits} tín chỉ</span></td>
                  <td>Kỳ ${c.recommendedSemester || 1}</td>
                  <td><span class="badge badge-default">${escapeHtml(c.majorCode || 'ALL')}</span></td>
                  <td>
                    ${c.prerequisiteCodes && c.prerequisiteCodes.length > 0 
                      ? c.prerequisiteCodes.map(p => `<span class="badge badge-suspended">${escapeHtml(p)}</span>`).join(' ') 
                      : '<em style="color:var(--text-light);">Không có</em>'}
                  </td>
                  <td>
                    <button class="btn btn-danger-outline btn-sm" onclick="deleteCourse('${c.id}')">Xóa</button>
                  </td>
                </tr>
              `).join('')}
            </tbody>
          </table>
        </div>
      </div>
    </div>

    <!-- SUB-TAB 2: MAJORS -->
    <div id="subTabMajors" class="hidden">
      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">Chuyên Ngành Đào Tạo (Majors)</div>
            <div class="card-subtitle">Quản trị danh mục chuyên ngành và yêu cầu tín chỉ tích lũy</div>
          </div>
          <button class="btn btn-primary btn-sm" onclick="promptCreateMajor()">+ Thêm Chuyên Ngành</button>
        </div>

        <div class="table-responsive">
          <table>
            <thead>
              <tr>
                <th>Mã ngành</th>
                <th>Tên chuyên ngành</th>
                <th>Mô tả chương trình</th>
                <th>Tín chỉ yêu cầu</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              ${cachedMajors.map(m => `
                <tr>
                  <td><strong style="color:var(--primary); font-size:1rem;">${escapeHtml(m.code)}</strong></td>
                  <td><strong>${escapeHtml(m.name)}</strong></td>
                  <td>${escapeHtml(m.description)}</td>
                  <td><span class="solid-pill">${m.totalCreditsRequired} tín chỉ</span></td>
                  <td>
                    <button class="btn btn-danger-outline btn-sm" onclick="deleteMajor('${m.id}')">Xóa</button>
                  </td>
                </tr>
              `).join('')}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  `;
}

function switchCourseSubTab(tab) {
  document.getElementById('tabBtnCourses').classList.toggle('active', tab === 'courses');
  document.getElementById('tabBtnMajors').classList.toggle('active', tab === 'majors');
  document.getElementById('subTabCourses').classList.toggle('hidden', tab !== 'courses');
  document.getElementById('subTabMajors').classList.toggle('hidden', tab !== 'majors');
}

async function promptCreateMajor() {
  const code = prompt('Nhập Mã chuyên ngành (VD: SE, GD, BM):');
  if (!code) return;
  const name = prompt('Nhập Tên chuyên ngành (VD: Software Engineering):');
  if (!name) return;
  const desc = prompt('Nhập Mô tả chuyên ngành:');
  const credits = parseInt(prompt('Nhập tổng tín chỉ yêu cầu (mặc định 120):') || '120');

  try {
    const res = await fetch('/api/majors', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify({ code, name, description: desc, totalCreditsRequired: credits })
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      await loadMajors();
      renderCoursesView();
      switchCourseSubTab('majors');
    } else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

async function deleteMajor(id) {
  if (!confirm('Bạn có chắc muốn xóa chuyên ngành này?')) return;
  try {
    const res = await fetch(`/api/majors/${id}`, { method: 'DELETE', headers: authHeader() });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      await loadMajors();
      renderCoursesView();
      switchCourseSubTab('majors');
    } else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

async function deleteCourse(id) {
  if (!confirm('Bạn có chắc muốn xóa môn học này?')) return;
  try {
    const res = await fetch(`/api/courses/${id}`, { method: 'DELETE', headers: authHeader() });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      await loadCourses();
      renderCoursesView();
    } else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

// --- VIEW 4: ADMIN - CLASS SECTIONS & ALLOCATION ---
function renderSectionsView() {
  const container = document.getElementById('pageSections');
  container.innerHTML = `
    <div class="card">
      <div class="card-header">
        <div>
          <div class="card-title">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg>
            Quản Lý Lớp Học Phần & Phân Bổ (Class Sections)
          </div>
          <div class="card-subtitle">Mở lớp theo kỳ, phân công Giảng viên, cấu hình Phòng học, Ca học và Sĩ số tối đa</div>
        </div>
        <button class="btn btn-primary btn-sm" onclick="openCreateSectionModal()">+ Mở Lớp Học Phần Mới</button>
      </div>

      <div class="table-responsive">
        <table>
          <thead>
            <tr>
              <th>Mã lớp</th>
              <th>Môn học</th>
              <th>Học kỳ</th>
              <th>Giảng viên</th>
              <th>Phòng học</th>
              <th>Ca học & Thứ</th>
              <th>Sĩ số / Sức chứa</th>
              <th>Bảng điểm</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            ${cachedSections.map(s => {
              const percent = Math.min(100, Math.round((s.enrolledCount / s.maxCapacity) * 100));
              return `
                <tr>
                  <td><strong style="color:var(--primary);">${escapeHtml(s.sectionCode)}</strong></td>
                  <td><strong>${escapeHtml(s.courseTitle)}</strong></td>
                  <td>${escapeHtml(s.semester)}</td>
                  <td>${escapeHtml(s.instructorName || 'Chưa phân công')}</td>
                  <td><span class="solid-pill">${escapeHtml(s.room)}</span></td>
                  <td>
                    <strong>${escapeHtml(s.shift)}</strong>
                    <br><small style="color:var(--text-muted);">${escapeHtml(s.daysOfWeek)}</small>
                  </td>
                  <td style="min-width: 110px;">
                    <div>${s.enrolledCount} / ${s.maxCapacity}</div>
                    <div style="background:var(--border-color); height:6px; border-radius:9999px; overflow:hidden; margin-top:3px;">
                      <div style="background:var(--primary); width:${percent}%; height:100%;"></div>
                    </div>
                  </td>
                  <td>
                    ${s.isGradeLocked 
                      ? '<span class="badge badge-suspended">🔒 Đã chốt</span>' 
                      : '<span class="badge badge-active">Mở sửa</span>'}
                  </td>
                  <td>
                    <div style="display:flex; gap:6px;">
                      <button class="btn btn-outline btn-sm" onclick="exportSectionCsv('${s.id}')" title="Xuất danh sách lớp ra CSV">Xuất CSV</button>
                      <button class="btn btn-danger-outline btn-sm" onclick="deleteSection('${s.id}')">Xóa</button>
                    </div>
                  </td>
                </tr>
              `;
            }).join('') || '<tr><td colspan="9" style="text-align:center; padding:2rem;">Chưa có lớp học phần nào.</td></tr>'}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

function openCreateSectionModal() {
  const courseSel = document.getElementById('secCourseSelect');
  const instSel = document.getElementById('secInstructorSelect');

  courseSel.innerHTML = cachedCourses.map(c => `<option value="${c.id}">${c.courseCode} - ${escapeHtml(c.title)}</option>`).join('');
  const instructors = cachedUsers.filter(u => u.role === 'Instructor');
  instSel.innerHTML = '<option value="">-- Chưa phân công --</option>' + 
    instructors.map(i => `<option value="${i.id}">${escapeHtml(i.fullName)} (${escapeHtml(i.faculty || 'GV')})</option>`).join('');

  openModal('createSectionModal');
}

async function handleCreateSection(e) {
  e.preventDefault();
  const dto = {
    courseId: document.getElementById('secCourseSelect').value,
    sectionCode: document.getElementById('secCode').value.trim(),
    semester: document.getElementById('secSemester').value.trim(),
    instructorId: document.getElementById('secInstructorSelect').value || null,
    maxCapacity: parseInt(document.getElementById('secCapacity').value),
    room: document.getElementById('secRoom').value.trim(),
    shift: document.getElementById('secShift').value,
    daysOfWeek: document.getElementById('secDays').value
  };

  try {
    const res = await fetch('/api/classsections', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify(dto)
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      closeModal('createSectionModal');
      await loadSections();
      renderSectionsView();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

async function deleteSection(id) {
  if (!confirm('Bạn có chắc muốn xóa lớp học phần này?')) return;
  try {
    const res = await fetch(`/api/classsections/${id}`, { method: 'DELETE', headers: authHeader() });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      await loadSections();
      renderSectionsView();
    } else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

function exportSectionCsv(secId) {
  window.open(`/api/reports/export-section-roster-csv?sectionId=${secId}`, '_blank');
}

// --- VIEW 5: ADMIN - ENROLLMENT MANAGEMENT ---
function renderEnrollmentsView() {
  const container = document.getElementById('pageEnrollments');
  const students = cachedUsers.filter(u => u.role === 'Student');

  container.innerHTML = `
    <!-- Form Ghi danh qua Strategy Pattern -->
    <div class="card">
      <div class="card-header">
        <div>
          <div class="card-title">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><line x1="19" y1="8" x2="19" y2="14"/><line x1="22" y1="11" x2="16" y2="11"/></svg>
            Phân Bổ Sinh Viên Vào Môn Học (Admin Enrollment)
          </div>
          <div class="card-subtitle">Áp dụng Strategy Pattern tự động kiểm tra: Môn tiên quyết, Sức chứa tối đa, Trạng thái sinh viên, Chống trùng lặp</div>
        </div>
        <span class="solid-pill">Strategy Pattern Validator</span>
      </div>

      <form id="adminEnrollForm" onsubmit="handleAdminEnroll(event)">
        <div style="display: grid; grid-template-columns: 1fr 1fr 1fr; gap: 1rem;">
          <div class="form-group">
            <label for="aeStudentSelect">Chọn Sinh viên *</label>
            <select id="aeStudentSelect" class="form-control" required>
              <option value="">-- Chọn sinh viên --</option>
              ${students.map(s => `<option value="${s.id}">${escapeHtml(s.fullName)} (${s.studentCode || s.email}) - ${s.major}</option>`).join('')}
            </select>
          </div>
          <div class="form-group">
            <label for="aeCourseSelect">Chọn Môn học *</label>
            <select id="aeCourseSelect" class="form-control" required onchange="populateSectionSelect(this.value)">
              <option value="">-- Chọn môn học --</option>
              ${cachedCourses.map(c => `<option value="${c.id}">${c.courseCode} - ${escapeHtml(c.title)}</option>`).join('')}
            </select>
          </div>
          <div class="form-group">
            <label for="aeSectionSelect">Chọn Lớp học phần</label>
            <select id="aeSectionSelect" class="form-control">
              <option value="">-- Chọn lớp học phần mở --</option>
            </select>
          </div>
        </div>

        <div class="form-group">
          <label for="aeRemarks">Ghi chú phân bổ</label>
          <input type="text" id="aeRemarks" class="form-control" placeholder="Ghi chú phân công kỳ học...">
        </div>

        <button type="submit" class="btn btn-primary">Xác Nhận Ghi Danh Sinh Viên</button>
      </form>
    </div>

    <!-- Bảng danh sách ghi danh -->
    <div class="card">
      <div class="card-header">
        <div class="card-title">Danh Sách Đăng Ký Khóa Học Hiện Có (${cachedEnrollments.length})</div>
        <button class="btn btn-outline btn-sm" onclick="loadEnrollments().then(() => renderEnrollmentsView())">Làm mới</button>
      </div>

      <div class="table-responsive">
        <table>
          <thead>
            <tr>
              <th>Sinh viên</th>
              <th>Môn học</th>
              <th>Lớp & Lịch học</th>
              <th>Ngày ghi danh</th>
              <th>Điểm tổng kết</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            ${cachedEnrollments.map(e => `
              <tr>
                <td>
                  <strong>${escapeHtml(e.studentName)}</strong>
                  <br><small style="color:var(--text-muted);">${escapeHtml(e.studentCode)}</small>
                </td>
                <td><strong style="color:var(--primary);">${escapeHtml(e.courseCode)}</strong> - ${escapeHtml(e.courseTitle)}</td>
                <td>
                  <strong>${escapeHtml(e.sectionCode || 'Chưa gán lớp')}</strong>
                  ${e.shift ? `<br><small style="color:var(--text-muted);">${escapeHtml(e.shift)} • ${escapeHtml(e.room || '')}</small>` : ''}
                </td>
                <td>${new Date(e.enrolledAt).toLocaleDateString('vi-VN')}</td>
                <td>
                  ${e.totalScore !== null && e.totalScore !== undefined 
                    ? `<strong>${e.totalScore}</strong> <small>(${e.letterGrade || ''})</small>` 
                    : e.grade !== null && e.grade !== undefined ? `<strong>${e.grade}</strong>` : '<em style="color:var(--text-light);">Chưa có</em>'}
                </td>
                <td><span class="badge badge-student">${escapeHtml(e.status)}</span></td>
                <td>
                  <div style="display:flex; gap:6px;">
                    <button class="btn btn-outline btn-sm" onclick="openGradeEntryModal('${e.id}', '${escapeHtml(e.studentName)}', '${escapeHtml(e.courseTitle)}', ${e.attendanceScore || 0}, ${e.assignmentScore || 0}, ${e.finalExamScore || 0}, '${escapeHtml(e.remarks || '')}')">Điểm</button>
                    <button class="btn btn-outline btn-sm" onclick="toggleGradeLock('${e.id}', ${!e.isGradeLocked})" title="${e.isGradeLocked ? 'Mở khóa bảng điểm' : 'Khóa bảng điểm'}">
                      ${e.isGradeLocked ? 'Mở khóa' : 'Khóa'}
                    </button>
                    <button class="btn btn-danger-outline btn-sm" onclick="dropEnrollment('${e.id}')">Hủy</button>
                  </div>
                </td>
              </tr>
            `).join('')}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

function populateSectionSelect(courseId) {
  const sel = document.getElementById('aeSectionSelect');
  if (!sel) return;
  const sections = cachedSections.filter(s => s.courseId === courseId);
  sel.innerHTML = '<option value="">-- Chọn lớp học phần --</option>' + 
    sections.map(s => `<option value="${s.id}">${s.sectionCode} (${s.room} - ${s.shift})</option>`).join('');
}

async function handleAdminEnroll(e) {
  e.preventDefault();
  const dto = {
    studentId: document.getElementById('aeStudentSelect').value,
    courseId: document.getElementById('aeCourseSelect').value,
    sectionId: document.getElementById('aeSectionSelect').value || null,
    remarks: document.getElementById('aeRemarks').value
  };

  try {
    const res = await fetch('/api/enrollments', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify(dto)
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      document.getElementById('aeRemarks').value = '';
      await loadEnrollments();
      renderEnrollmentsView();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

async function dropEnrollment(id) {
  if (!confirm('Bạn có chắc muốn hủy đăng ký môn học này cho sinh viên?')) return;
  try {
    const res = await fetch(`/api/enrollments/${id}`, { method: 'DELETE', headers: authHeader() });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      await loadEnrollments();
      renderEnrollmentsView();
    } else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

async function toggleGradeLock(id, isLocked) {
  try {
    const res = await fetch(`/api/enrollments/${id}/lock-grade?isLocked=${isLocked}`, {
      method: 'PUT',
      headers: authHeader()
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      await loadEnrollments();
      renderEnrollmentsView();
    } else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

// --- VIEW 6: ADMIN - STUDENT REQUESTS APPROVAL ---
let requestStatusFilter = 'ALL';

async function renderRequestsView() {
  const container = document.getElementById('pageRequests');
  container.innerHTML = '<div class="card"><div style="text-align:center; padding:2rem;">Đang tải danh sách đơn từ...</div></div>';

  try {
    const res = await fetch(`/api/studentrequests?status=${requestStatusFilter}`, { headers: authHeader() });
    const json = await res.json();
    cachedRequests = (json.success && json.data) ? json.data : [];

    const pendingCount = cachedRequests.filter(r => r.status === 'Pending').length;
    const badge = document.getElementById('pendingRequestsBadge');
    if (badge) {
      if (pendingCount > 0) { badge.textContent = pendingCount; badge.classList.remove('hidden'); }
      else badge.classList.add('hidden');
    }

    container.innerHTML = `
      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">
              <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><polyline points="9 11 12 14 22 4"/><path d="M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11"/></svg>
              Duyệt Đơn Dịch Vụ Trực Tuyến Sinh Viên
            </div>
            <div class="card-subtitle">Xét duyệt đơn xin chuyển lớp, bảo lưu, phúc khảo điểm và cấp giấy xác nhận</div>
          </div>
          <div style="display:flex; gap:8px;">
            <select class="form-control" style="width:auto;" onchange="requestStatusFilter=this.value; renderRequestsView();">
              <option value="ALL" ${requestStatusFilter === 'ALL' ? 'selected' : ''}>Tất cả trạng thái</option>
              <option value="Pending" ${requestStatusFilter === 'Pending' ? 'selected' : ''}>Chờ duyệt (Pending)</option>
              <option value="Approved" ${requestStatusFilter === 'Approved' ? 'selected' : ''}>Đã duyệt (Approved)</option>
              <option value="Rejected" ${requestStatusFilter === 'Rejected' ? 'selected' : ''}>Từ chối (Rejected)</option>
            </select>
          </div>
        </div>

        <div class="table-responsive">
          <table>
            <thead>
              <tr>
                <th>Sinh viên</th>
                <th>Loại đơn</th>
                <th>Tiêu đề & Lý do</th>
                <th>Thông tin chi tiết</th>
                <th>Ngày gửi</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              ${cachedRequests.map(r => {
                let badgeClass = 'badge-suspended';
                let statusText = 'Chờ duyệt';
                if (r.status === 'Approved') { badgeClass = 'badge-active'; statusText = 'Đã duyệt'; }
                else if (r.status === 'Rejected') { badgeClass = 'badge-droppedout'; statusText = 'Từ chối'; }

                return `
                  <tr>
                    <td>
                      <strong>${escapeHtml(r.studentName)}</strong>
                      <br><small style="color:var(--text-muted);">${escapeHtml(r.studentCode)}</small>
                    </td>
                    <td><span class="solid-pill">${escapeHtml(r.requestType)}</span></td>
                    <td>
                      <strong>${escapeHtml(r.title)}</strong>
                      <br><small style="color:var(--text-muted);">${escapeHtml(r.reason)}</small>
                      ${r.adminFeedback ? `<br><small style="color:var(--primary);"><strong>Phản hồi:</strong> ${escapeHtml(r.adminFeedback)}</small>` : ''}
                    </td>
                    <td>${escapeHtml(r.details || '-')}</td>
                    <td>${new Date(r.submittedAt).toLocaleDateString('vi-VN')}</td>
                    <td><span class="badge ${badgeClass}">${statusText}</span></td>
                    <td>
                      ${r.status === 'Pending' ? `
                        <button class="btn btn-primary btn-sm" onclick="openReviewRequestModal('${r.id}', '${escapeHtml(r.studentName)}', '${escapeHtml(r.title)}', '${escapeHtml(r.reason)}')">
                          Xử lý
                        </button>
                      ` : `<span style="font-size:0.75rem; color:var(--text-light);">${escapeHtml(r.reviewerName || 'Đã duyệt')}</span>`}
                    </td>
                  </tr>
                `;
              }).join('') || '<tr><td colspan="7" style="text-align:center; padding:2rem;">Không có đơn yêu cầu nào.</td></tr>'}
            </tbody>
          </table>
        </div>
      </div>
    `;
  } catch (e) { }
}

function openReviewRequestModal(id, studentName, title, reason) {
  document.getElementById('rrId').value = id;
  document.getElementById('rrStudentDisplay').value = studentName;
  document.getElementById('rrContentDisplay').innerHTML = `<strong>Tiêu đề:</strong> ${title}<br><strong>Lý do:</strong> ${reason}`;
  document.getElementById('rrFeedback').value = '';
  openModal('reviewRequestModal');
}

async function handleReviewRequestSubmit(e) {
  e.preventDefault();
  const id = document.getElementById('rrId').value;
  const status = document.getElementById('rrStatus').value;
  const feedback = document.getElementById('rrFeedback').value.trim();

  try {
    const res = await fetch(`/api/studentrequests/${id}/review`, {
      method: 'PUT',
      headers: authHeader(),
      body: JSON.stringify({ status, feedback })
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      closeModal('reviewRequestModal');
      renderRequestsView();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

// --- VIEW 7: ADMIN - REPORTS & ANALYTICS ---
async function renderReportsView() {
  const container = document.getElementById('pageReports');
  container.innerHTML = '<div class="card"><div style="text-align:center; padding:2rem;">Đang kết xuất báo cáo thống kê...</div></div>';

  try {
    const res = await fetch('/api/reports/analytics', { headers: authHeader() });
    const json = await res.json();
    if (!json.success || !json.data) return;

    const a = json.data;
    container.innerHTML = `
      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">
              <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><line x1="18" y1="20" x2="18" y2="10"/><line x1="12" y1="20" x2="12" y2="4"/><line x1="6" y1="20" x2="6" y2="14"/></svg>
              Báo Cáo & Thống Kê Học Vụ Đại Học
            </div>
            <div class="card-subtitle">Theo dõi tỷ lệ phân bổ sinh viên, tỷ lệ qua môn và xuất dữ liệu báo cáo CSV</div>
          </div>
          <div style="display:flex; gap:8px;">
            <button class="btn btn-outline btn-sm" onclick="exportStudentsCsv()">Xuất Danh Sách Sinh Viên (CSV)</button>
          </div>
        </div>

        <div class="stats-grid">
          <div class="stat-card">
            <div class="stat-icon-wrapper stat-icon-blue">🎓</div>
            <div>
              <div class="stat-value">${a.totalStudents}</div>
              <div class="stat-label">Tổng số sinh viên</div>
            </div>
          </div>
          <div class="stat-card">
            <div class="stat-icon-wrapper stat-icon-emerald">📈</div>
            <div>
              <div class="stat-value">${a.passRate}%</div>
              <div class="stat-label">Tỷ lệ qua môn (${a.passedCount} Đạt / ${a.failedCount} Trượt)</div>
            </div>
          </div>
          <div class="stat-card">
            <div class="stat-icon-wrapper stat-icon-purple">🏫</div>
            <div>
              <div class="stat-value">${a.totalSections}</div>
              <div class="stat-label">Lớp học phần đang mở</div>
            </div>
          </div>
          <div class="stat-card">
            <div class="stat-icon-wrapper stat-icon-amber">📚</div>
            <div>
              <div class="stat-value">${a.totalCourses}</div>
              <div class="stat-label">Môn học đào tạo</div>
            </div>
          </div>
        </div>

        <div style="display:grid; grid-template-columns: 1fr 1fr; gap:1.5rem; margin-top:1.5rem;">
          <!-- Thống kê theo chuyên ngành -->
          <div style="background:var(--bg-subtle); border:1px solid var(--border-color); border-radius:var(--radius-lg); padding:1.25rem;">
            <h4 style="font-size:0.95rem; font-weight:700; margin-bottom:1rem;">📊 Phân Bổ Sinh Viên Theo Chuyên Ngành</h4>
            <div style="display:flex; flex-direction:column; gap:10px;">
              ${a.studentsByMajor.map(m => {
                const pct = Math.round((m.count / (a.totalStudents || 1)) * 100);
                return `
                  <div>
                    <div style="display:flex; justify-content:space-between; font-size:0.85rem; font-weight:600; margin-bottom:3px;">
                      <span>${escapeHtml(m.major)}</span>
                      <span>${m.count} sinh viên (${pct}%)</span>
                    </div>
                    <div style="background:var(--border-color); height:8px; border-radius:9999px; overflow:hidden;">
                      <div style="background:var(--primary); width:${pct}%; height:100%;"></div>
                    </div>
                  </div>
                `;
              }).join('')}
            </div>
          </div>

          <!-- Thống kê theo trạng thái học -->
          <div style="background:var(--bg-subtle); border:1px solid var(--border-color); border-radius:var(--radius-lg); padding:1.25rem;">
            <h4 style="font-size:0.95rem; font-weight:700; margin-bottom:1rem;">🎯 Tình Trạng Học Tập Sinh Viên</h4>
            <div style="display:flex; flex-direction:column; gap:10px;">
              ${a.studentsByStatus.map(s => {
                const pct = Math.round((s.count / (a.totalStudents || 1)) * 100);
                return `
                  <div>
                    <div style="display:flex; justify-content:space-between; font-size:0.85rem; font-weight:600; margin-bottom:3px;">
                      <span>${escapeHtml(s.status)}</span>
                      <span>${s.count} (${pct}%)</span>
                    </div>
                    <div style="background:var(--border-color); height:8px; border-radius:9999px; overflow:hidden;">
                      <div style="background:var(--success); width:${pct}%; height:100%;"></div>
                    </div>
                  </div>
                `;
              }).join('')}
            </div>
          </div>
        </div>
      </div>
    `;
  } catch (e) { }
}

// --- VIEW 8: ADMIN - ROLES & PERMISSIONS ---
async function renderRolesView() {
  const container = document.getElementById('pageRoles');
  try {
    const res = await fetch('/api/users/roles', { headers: authHeader() });
    const json = await res.json();
    const roles = (json.success && json.data) ? json.data : [];

    container.innerHTML = `
      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">Quản Lý Vai Trò & Phân Quyền (Roles RBAC)</div>
            <div class="card-subtitle">Mở rộng hệ thống phân quyền động (Open/Closed Principle)</div>
          </div>
          <button class="btn btn-primary btn-sm" onclick="promptCreateRole()">+ Thêm Role Mới</button>
        </div>

        <div class="table-responsive">
          <table>
            <thead>
              <tr>
                <th>Tên Role</th>
                <th>Mô tả chức năng</th>
                <th>Quyền hạn (Permissions)</th>
              </tr>
            </thead>
            <tbody>
              ${roles.map(r => `
                <tr>
                  <td><strong style="color:var(--primary); font-size:1rem;">${escapeHtml(r.name)}</strong></td>
                  <td>${escapeHtml(r.description)}</td>
                  <td>${(r.permissions || []).map(p => `<span class="solid-pill">${escapeHtml(p)}</span>`).join('')}</td>
                </tr>
              `).join('')}
            </tbody>
          </table>
        </div>
      </div>
    `;
  } catch (e) { }
}

async function promptCreateRole() {
  const name = prompt('Nhập Tên vai trò mới (VD: AcademicAffairs, Dean):');
  if (!name) return;
  const desc = prompt('Nhập Mô tả chức năng vai trò:');

  try {
    const res = await fetch('/api/users/roles', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify({ name, description: desc, permissions: ['view', 'edit'] })
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      renderRolesView();
    } else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

// --- HELPER: WEEKLY TIMETABLE MATRIX (THỨ 2 -> THỨ 7 x CA 1 -> CA 4) ---
let currentTimetableWeekOffset = 0;

function getWeekDaysInfo(weekOffset = 0) {
  const now = new Date();
  const day = now.getDay(); // 0=Sun, 1=Mon, ...
  const diffToMon = (day === 0 ? -6 : 1 - day) + (weekOffset * 7);
  const monday = new Date(now.getFullYear(), now.getMonth(), now.getDate() + diffToMon);
  const todayKey = `${now.getFullYear()}-${now.getMonth()}-${now.getDate()}`;

  const labels = ['Thứ 2', 'Thứ 3', 'Thứ 4', 'Thứ 5', 'Thứ 6', 'Thứ 7'];
  return labels.map((label, idx) => {
    const d = new Date(monday.getFullYear(), monday.getMonth(), monday.getDate() + idx);
    const key = `${d.getFullYear()}-${d.getMonth()}-${d.getDate()}`;
    return {
      label,
      dayNumber: idx + 2,
      dateStr: d.toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit' }),
      isToday: key === todayKey
    };
  });
}

function buildWeeklyTimetableMatrix(items, mode) {
  const days = getWeekDaysInfo(currentTimetableWeekOffset);
  const shifts = [
    { key: 'Ca 1', title: 'Ca 1', time: '07:30 - 09:30' },
    { key: 'Ca 2', title: 'Ca 2', time: '09:45 - 11:45' },
    { key: 'Ca 3', title: 'Ca 3', time: '13:30 - 15:30' },
    { key: 'Ca 4', title: 'Ca 4', time: '15:45 - 17:45' }
  ];

  const colorMap = {};
  let colorIdx = 1;
  const getColorClass = (code) => {
    if (!colorMap[code]) {
      colorMap[code] = 'color-' + ((colorIdx - 1) % 4 + 1);
      colorIdx++;
    }
    return colorMap[code];
  };

  const rangeLabel = `${days[0].dateStr} – ${days[5].dateStr}`;
  const refreshFn = mode === 'instructor' ? 'renderTeachingView()' : 'renderTimetableView()';

  return `
    <div class="timetable-toolbar">
      <div style="display:flex; align-items:center; gap:8px;">
        <button class="btn btn-outline btn-sm" onclick="currentTimetableWeekOffset--; ${refreshFn};">← Tuần trước</button>
        <button class="btn btn-primary btn-sm" onclick="currentTimetableWeekOffset=0; ${refreshFn};">Tuần hiện tại</button>
        <button class="btn btn-outline btn-sm" onclick="currentTimetableWeekOffset++; ${refreshFn};">Tuần sau →</button>
      </div>
      <div style="font-weight:700; font-size:0.9rem; color:var(--text-main);">
        📆 Tuần học: <span style="color:var(--primary);">${rangeLabel}</span> (Học kỳ Fall 2026)
      </div>
      <button class="btn btn-outline btn-sm" onclick="window.print()">🖨️ In Thời Khóa Biểu</button>
    </div>

    <div class="table-responsive" style="margin-bottom:1.5rem;">
      <table class="timetable-matrix">
        <thead>
          <tr>
            <th style="width:126px;">Ca / Khung giờ</th>
            ${days.map(d => `
              <th class="${d.isToday ? 'today-col' : ''}">
                <div style="font-size:0.84rem; font-weight:800;">${d.label}</div>
                <div style="font-size:0.72rem; font-weight:600; opacity:0.85;">${d.dateStr}${d.isToday ? ' • Hôm nay' : ''}</div>
              </th>
            `).join('')}
          </tr>
        </thead>
        <tbody>
          ${shifts.map(sh => `
            <tr>
              <td class="shift-col">
                <div style="font-size:0.86rem; color:var(--primary);">${sh.title}</div>
                <div style="font-size:0.72rem; font-weight:500; color:var(--text-muted); margin-top:2px;">${sh.time}</div>
              </td>
              ${days.map(d => {
                const matched = items.filter(it => {
                  const s = (it.shift || 'Ca 1').toLowerCase();
                  const dw = (it.daysOfWeek || '').toLowerCase();
                  const shiftOk = s.includes(sh.key.toLowerCase());
                  const dayOk = dw.includes(d.label.toLowerCase()) || dw.includes('t' + d.dayNumber);
                  return shiftOk && dayOk;
                });

                if (matched.length === 0) {
                  return `<td class="${d.isToday ? 'today-cell' : ''}"><div class="tt-empty">—</div></td>`;
                }

                return `
                  <td class="${d.isToday ? 'today-cell' : ''}">
                    ${matched.map(it => {
                      const cClass = getColorClass(it.courseCode || it.sectionCode || 'A');
                      if (mode === 'instructor') {
                        return `
                          <div class="tt-slot ${cClass}">
                            <div class="tt-slot-code">
                              <span>${escapeHtml(it.courseCode)}</span>
                              <span class="badge badge-student" style="font-size:0.65rem; padding:1px 5px;">${escapeHtml(it.room)}</span>
                            </div>
                            <div class="tt-slot-title">${escapeHtml(it.courseTitle)}</div>
                            <div class="tt-slot-meta">
                              <span>🏷️ Lớp: <strong>${escapeHtml(it.sectionCode)}</strong></span>
                              <span>👥 Sĩ số: ${it.enrolledCount}/${it.maxCapacity} SV</span>
                            </div>
                            <div class="tt-slot-actions">
                              <button class="btn btn-primary btn-sm" style="padding:2px 7px; font-size:0.7rem;" onclick="selectedAttendanceSectionId='${it.id}'; navigate('/attendance');">✓ Điểm danh</button>
                              <button class="btn btn-outline btn-sm" style="padding:2px 7px; font-size:0.7rem;" onclick="exportSectionCsv('${it.id}')">CSV</button>
                            </div>
                          </div>
                        `;
                      } else {
                        const isDanger = (it.absencesCount || 0) > 3;
                        return `
                          <div class="tt-slot ${cClass}">
                            <div class="tt-slot-code">
                              <span>${escapeHtml(it.courseCode)}</span>
                              <span class="badge badge-student" style="font-size:0.65rem; padding:1px 5px;">${escapeHtml(it.room || 'P.302')}</span>
                            </div>
                            <div class="tt-slot-title">${escapeHtml(it.courseTitle)}</div>
                            <div class="tt-slot-meta">
                              <span>🏷️ Lớp: <strong>${escapeHtml(it.sectionCode || it.courseCode)}</strong></span>
                              <span>${isDanger ? '<span style="color:var(--danger);font-weight:700;">⚠️ Vắng ' + (it.absencesCount || 0) + '/15 (Cấm thi)</span>' : '✓ Nghỉ: ' + (it.absencesCount || 0) + '/3 buổi phép'}</span>
                            </div>
                          </div>
                        `;
                      }
                    }).join('')}
                  </td>
                `;
              }).join('')}
            </tr>
          `).join('')}
        </tbody>
      </table>
    </div>
  `;
}

// --- VIEW 9: INSTRUCTOR - TEACHING SCHEDULE & CLASSES ---
function renderTeachingView() {
  const container = document.getElementById('pageTeaching');
  const mySections = cachedSections.filter(s => s.instructorId === currentUser.id || currentUser.role === 'Admin');
  const totalStudents = mySections.reduce((acc, s) => acc + (s.enrolledCount || 0), 0);

  container.innerHTML = `
    <div class="stats-grid">
      <div class="stat-card">
        <div class="stat-icon-wrapper stat-icon-blue">🏫</div>
        <div>
          <div class="stat-value">${mySections.length}</div>
          <div class="stat-label">Lớp học phần đang giảng dạy</div>
        </div>
      </div>
      <div class="stat-card">
        <div class="stat-icon-wrapper stat-icon-emerald">👥</div>
        <div>
          <div class="stat-value">${totalStudents}</div>
          <div class="stat-label">Tổng số sinh viên phụ trách</div>
        </div>
      </div>
      <div class="stat-card">
        <div class="stat-icon-wrapper stat-icon-purple">📅</div>
        <div>
          <div class="stat-value">${mySections.length * 2} ca/tuần</div>
          <div class="stat-label">Khối lượng giờ giảng tuần này</div>
        </div>
      </div>
    </div>

    <div class="card">
      <div class="card-header">
        <div>
          <div class="card-title">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg>
            Thời Khóa Biểu Giảng Dạy Theo Tuần (Giảng Viên)
          </div>
          <div class="card-subtitle">Xem trực quan lịch đứng lớp theo Thứ &amp; Ca học, chuyển nhanh sang Điểm danh hoặc Xuất danh sách lớp</div>
        </div>
      </div>

      ${buildWeeklyTimetableMatrix(mySections, 'instructor')}

      <div class="card-title" style="font-size:0.95rem; margin-bottom:0.85rem;">📋 Danh Sách Chi Tiết Các Lớp Phụ Trách</div>
      <div class="table-responsive">
        <table>
          <thead>
            <tr>
              <th>Mã lớp</th>
              <th>Môn học</th>
              <th>Giảng viên</th>
              <th>Ca học &amp; Thứ</th>
              <th>Phòng</th>
              <th>Sĩ số</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            ${mySections.map(s => `
              <tr>
                <td><strong style="color:var(--primary);">${escapeHtml(s.sectionCode)}</strong></td>
                <td><strong>${escapeHtml(s.courseCode)}</strong> – ${escapeHtml(s.courseTitle)}</td>
                <td>${escapeHtml(s.instructorName || currentUser.fullName)}</td>
                <td><span class="badge badge-default">${escapeHtml(s.shift)}</span> • ${escapeHtml(s.daysOfWeek)}</td>
                <td><span class="badge badge-student">📍 ${escapeHtml(s.room)}</span></td>
                <td class="tabular-nums"><strong>${s.enrolledCount}</strong> / ${s.maxCapacity}</td>
                <td>
                  <div style="display:flex; gap:6px;">
                    <button class="btn btn-primary btn-sm" onclick="selectedAttendanceSectionId='${s.id}'; navigate('/attendance');">Điểm danh</button>
                    <button class="btn btn-outline btn-sm" onclick="navigate('/gradebook')">Nhập điểm</button>
                    <button class="btn btn-outline btn-sm" onclick="exportSectionCsv('${s.id}')">Xuất CSV</button>
                  </div>
                </td>
              </tr>
            `).join('') || '<tr><td colspan="7" style="text-align:center; padding:2rem; color:var(--text-muted);">Chưa có lớp học phần nào được phân công.</td></tr>'}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

// --- VIEW 10: INSTRUCTOR - ATTENDANCE MANAGEMENT ---
let selectedAttendanceSectionId = '';

async function renderAttendanceView() {
  const container = document.getElementById('pageAttendance');
  const mySections = cachedSections.filter(s => s.instructorId === currentUser.id || currentUser.role === 'Admin');

  if (!selectedAttendanceSectionId && mySections.length > 0) {
    selectedAttendanceSectionId = mySections[0].id;
  }

  container.innerHTML = `
    <div class="card">
      <div class="card-header">
        <div>
          <div class="card-title">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><polyline points="16 11 18 13 22 9"/><path d="M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/></svg>
            Điểm Danh Trực Tuyến & Cảnh Báo Vắng Mặt
          </div>
          <div class="card-subtitle">Hệ thống tự động tính tỷ lệ chuyên cần và bôi đỏ cảnh báo sinh viên nghỉ > 20% (CẤM THI)</div>
        </div>
        <div style="display:flex; gap:8px;">
          <select id="attSecSelect" class="form-control" style="width:auto;" onchange="selectedAttendanceSectionId=this.value; renderAttendanceView();">
            ${mySections.map(s => `<option value="${s.id}" ${s.id === selectedAttendanceSectionId ? 'selected' : ''}>${s.sectionCode} - ${escapeHtml(s.courseTitle)}</option>`).join('')}
          </select>
          <button class="btn btn-primary btn-sm" onclick="openCreateAttendanceSessionModal()">+ Điểm Danh Buổi Mới</button>
        </div>
      </div>

      <!-- Attendance Summary Table with Red Alert Warning -->
      <div class="card-title" style="font-size:0.95rem; margin-bottom:0.75rem;">📊 Tỷ Lệ Chuyên Cần & Cảnh Báo Cấm Thi Của Lớp</div>
      <div class="table-responsive" style="margin-bottom:1.5rem;">
        <table>
          <thead>
            <tr>
              <th>Sinh viên</th>
              <th>Mã SV</th>
              <th>Số buổi vắng</th>
              <th>Tỷ lệ vắng mặt</th>
              <th>Điều kiện dự thi</th>
            </tr>
          </thead>
          <tbody id="attSummaryTbody">
            <tr><td colspan="5" style="text-align:center; padding:1.5rem;">Đang tính toán tỷ lệ chuyên cần...</td></tr>
          </tbody>
        </table>
      </div>

      <!-- History of sessions -->
      <div class="card-title" style="font-size:0.95rem; margin-bottom:0.75rem;">📅 Lịch Sử Các Phiên Điểm Danh Đã Thực Hiện</div>
      <div id="attSessionsContainer">Đang tải...</div>
    </div>
  `;

  loadSectionAttendanceData();
}

async function loadSectionAttendanceData() {
  if (!selectedAttendanceSectionId) return;

  try {
    // 1. Load summary
    const sumRes = await fetch(`/api/attendances/section/${selectedAttendanceSectionId}/summary`, { headers: authHeader() });
    const sumJson = await sumRes.json();
    const sumTbody = document.getElementById('attSummaryTbody');

    if (sumTbody && sumJson.success) {
      if (sumJson.data.length === 0) {
        sumTbody.innerHTML = '<tr><td colspan="5" style="text-align:center; color:var(--text-muted); padding:1rem;">Chưa có sinh viên ghi danh trong lớp này.</td></tr>';
      } else {
        sumTbody.innerHTML = sumJson.data.map(s => {
          return `
            <tr class="${s.isBannedFromExam ? 'row-banned' : ''}">
              <td><strong>${escapeHtml(s.studentName)}</strong></td>
              <td>${escapeHtml(s.studentCode)}</td>
              <td><strong>${s.absencesCount}</strong> buổi</td>
              <td><strong>${s.absenceRate}%</strong></td>
              <td>
                ${s.isBannedFromExam 
                  ? '<span class="badge badge-banned">⚠️ CẤM THI (&gt; 20% VẮNG)</span>' 
                  : '<span class="badge badge-active">✓ Đủ điều kiện</span>'}
              </td>
            </tr>
          `;
        }).join('');
      }
    }

    // 2. Load sessions
    const sessRes = await fetch(`/api/attendances/section/${selectedAttendanceSectionId}/sessions`, { headers: authHeader() });
    const sessJson = await sessRes.json();
    const sessContainer = document.getElementById('attSessionsContainer');

    if (sessContainer && sessJson.success) {
      if (sessJson.data.length === 0) {
        sessContainer.innerHTML = '<div style="color:var(--text-muted); font-size:0.85rem;">Chưa có phiên điểm danh nào. Bấm "+ Điểm Danh Buổi Mới" để bắt đầu.</div>';
      } else {
        sessContainer.innerHTML = sessJson.data.map(ss => `
          <div style="background:var(--bg-subtle); border:1px solid var(--border-color); border-radius:var(--radius-md); padding:1rem; margin-bottom:10px; display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px;">
            <div>
              <strong style="color:var(--primary); font-size:0.95rem;">Buổi ${ss.lessonNumber}: ${escapeHtml(ss.topic)}</strong>
              <div style="font-size:0.8rem; color:var(--text-muted); margin-top:2px;">Ngày học: ${new Date(ss.date).toLocaleDateString('vi-VN')}</div>
            </div>
            <div style="display:flex; gap:8px; align-items:center; flex-wrap:wrap;">
              <span class="badge badge-active">Có mặt: ${ss.presentCount}</span>
              <span class="badge badge-droppedout">Vắng: ${ss.absentCount}</span>
              <span class="badge badge-suspended">Muộn: ${ss.lateCount}</span>
              <button class="btn btn-primary btn-sm" onclick="openMarkAttendanceModal('${ss.id}', 'Buổi ${ss.lessonNumber}')">✓ Chấm điểm danh</button>
              <button class="btn btn-outline-danger btn-sm" onclick="cancelAttendanceSession('${ss.id}', 'Buổi ${ss.lessonNumber}')" title="Hủy phiên điểm danh này">🗑️ Hủy điểm danh</button>
            </div>
          </div>
        `).join('');
      }
    }
  } catch (e) { }
}

async function cancelAttendanceSession(sessionId, label) {
  if (!confirm(`Bạn có chắc chắn muốn HỦY phiên điểm danh "${label}"?\n\nToàn bộ dữ liệu điểm danh của buổi này sẽ bị xóa và tỷ lệ chuyên cần của sinh viên sẽ được tính lại tự động.`)) {
    return;
  }

  try {
    const res = await fetch(`/api/attendances/session/${sessionId}`, {
      method: 'DELETE',
      headers: authHeader()
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      await loadEnrollments();
      loadSectionAttendanceData();
    } else {
      showToast(json.message || 'Không thể hủy phiên điểm danh.', 'error');
    }
  } catch (err) {
    showToast('Lỗi kết nối: ' + err.message, 'error');
  }
}

function openCreateAttendanceSessionModal() {
  const sec = cachedSections.find(s => s.id === selectedAttendanceSectionId);
  if (!sec) return;

  document.getElementById('attSectionId').value = sec.id;
  document.getElementById('attSectionDisplay').value = `${sec.sectionCode} - ${sec.courseTitle}`;
  document.getElementById('attDate').valueAsDate = new Date();
  openModal('attendanceSessionModal');
}

async function handleCreateAttendanceSession(e) {
  e.preventDefault();
  const dto = {
    sectionId: document.getElementById('attSectionId').value,
    lessonNumber: parseInt(document.getElementById('attLessonNum').value),
    date: document.getElementById('attDate').value,
    topic: document.getElementById('attTopic').value.trim()
  };

  try {
    const res = await fetch('/api/attendances/session', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify(dto)
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      closeModal('attendanceSessionModal');
      renderAttendanceView();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

async function openMarkAttendanceModal(sessionId, title) {
  try {
    const res = await fetch(`/api/attendances/session/${sessionId}/records`, { headers: authHeader() });
    const json = await res.json();
    if (!json.success || !json.data) return;

    const records = json.data;
    let html = `
      <div class="modal-overlay" id="markRecordsModal">
        <div class="modal-container" style="max-width:700px;">
          <div class="modal-header">
            <h3 style="font-size:1.1rem; font-weight:700;">Điểm Danh: ${title}</h3>
            <button class="btn btn-outline btn-sm" onclick="document.getElementById('markRecordsModal').remove()">✕</button>
          </div>
          <form onsubmit="handleSaveAttendanceRecords(event, '${sessionId}')">
            <div class="modal-body">
              <div class="table-responsive">
                <table>
                  <thead>
                    <tr>
                      <th>Sinh viên</th>
                      <th>Mã SV</th>
                      <th>Trạng thái điểm danh</th>
                    </tr>
                  </thead>
                  <tbody>
                    ${records.map(r => `
                      <tr>
                        <td><strong>${escapeHtml(r.studentName)}</strong></td>
                        <td>${escapeHtml(r.studentCode)}</td>
                        <td>
                          <div style="display:flex; gap:12px;">
                            <label style="cursor:pointer; font-size:0.85rem;"><input type="radio" name="att_${r.studentId}" value="Present" ${r.status === 'Present' ? 'checked' : ''}> Có mặt</label>
                            <label style="cursor:pointer; font-size:0.85rem; color:var(--danger);"><input type="radio" name="att_${r.studentId}" value="Absent" ${r.status === 'Absent' ? 'checked' : ''}> Vắng</label>
                            <label style="cursor:pointer; font-size:0.85rem; color:var(--warning);"><input type="radio" name="att_${r.studentId}" value="Late" ${r.status === 'Late' ? 'checked' : ''}> Muộn</label>
                          </div>
                        </td>
                      </tr>
                    `).join('')}
                  </tbody>
                </table>
              </div>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-outline" onclick="document.getElementById('markRecordsModal').remove()">Đóng</button>
              <button type="submit" class="btn btn-primary">Lưu Kết Quả Điểm Danh</button>
            </div>
          </form>
        </div>
      </div>
    `;

    document.body.insertAdjacentHTML('beforeend', html);
  } catch (e) { }
}

async function handleSaveAttendanceRecords(e, sessionId) {
  e.preventDefault();
  const form = e.target;
  const radios = form.querySelectorAll('input[type="radio"]:checked');
  const records = [];

  radios.forEach(r => {
    const studentId = r.name.replace('att_', '');
    records.push({
      studentId: studentId,
      status: r.value
    });
  });

  try {
    const res = await fetch('/api/attendances/records', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify({ sessionId, records })
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      document.getElementById('markRecordsModal').remove();
      renderAttendanceView();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

// --- VIEW 11: INSTRUCTOR - GRADEBOOK & FINALIZE ---
let selectedGradebookSectionId = '';

async function renderGradebookView() {
  const container = document.getElementById('pageGradebook');
  const mySections = cachedSections.filter(s => s.instructorId === currentUser.id || currentUser.role === 'Admin');

  if (!selectedGradebookSectionId && mySections.length > 0) {
    selectedGradebookSectionId = mySections[0].id;
  }

  const currentSec = mySections.find(s => s.id === selectedGradebookSectionId);
  const enrollmentsInSec = cachedEnrollments.filter(e => e.sectionId === selectedGradebookSectionId || (currentSec && e.courseId === currentSec.courseId));

  container.innerHTML = `
    <div class="card">
      <div class="card-header">
        <div>
          <div class="card-title">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/></svg>
            Sổ Điểm Lớp Học Phần & Chốt Điểm (Gradebook)
          </div>
          <div class="card-subtitle">Nhập điểm Chuyên cần (10%), Lab/Assignment (40%), Thi cuối kỳ (50%) & Chốt khóa điểm</div>
        </div>
        <div style="display:flex; gap:8px;">
          <select id="gbSecSelect" class="form-control" style="width:auto;" onchange="selectedGradebookSectionId=this.value; renderGradebookView();">
            ${mySections.map(s => `<option value="${s.id}" ${s.id === selectedGradebookSectionId ? 'selected' : ''}>${s.sectionCode} - ${escapeHtml(s.courseTitle)}</option>`).join('')}
          </select>
          <button class="btn btn-outline btn-sm" onclick="exportSectionCsv('${selectedGradebookSectionId}')">Xuất CSV</button>
        </div>
      </div>

      <div class="table-responsive">
        <table>
          <thead>
            <tr>
              <th>Sinh viên</th>
              <th>Mã SV</th>
              <th>Chuyên cần (10%)</th>
              <th>Lab/Assign (40%)</th>
              <th>Thi CK (50%)</th>
              <th>Tổng kết</th>
              <th>Xếp loại</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            ${enrollmentsInSec.map(e => `
              <tr>
                <td><strong>${escapeHtml(e.studentName)}</strong></td>
                <td>${escapeHtml(e.studentCode)}</td>
                <td>${e.attendanceScore ?? '-'}</td>
                <td>${e.assignmentScore ?? '-'}</td>
                <td>${e.finalExamScore ?? '-'}</td>
                <td><strong style="color:var(--primary); font-size:1rem;">${e.totalScore ?? e.grade ?? '-'}</strong></td>
                <td>
                  ${e.letterGrade === 'Distinction' ? '<span class="badge badge-student">Distinction</span>' :
                    e.letterGrade === 'Merit' ? '<span class="badge badge-active">Merit</span>' :
                    e.letterGrade === 'Pass' ? '<span class="badge badge-default">Pass</span>' :
                    e.letterGrade === 'Fail' ? '<span class="badge badge-droppedout">Fail</span>' : '-'}
                </td>
                <td>
                  ${e.isGradeLocked ? '<span class="badge badge-suspended">🔒 Đã chốt</span>' : '<span class="badge badge-active">Mở sửa</span>'}
                </td>
                <td>
                  ${e.isGradeLocked ? '<span style="font-size:0.75rem; color:var(--text-light);">Đã khóa</span>' : `
                    <button class="btn btn-primary btn-sm" onclick="openGradeEntryModal('${e.id}', '${escapeHtml(e.studentName)}', '${escapeHtml(e.courseTitle)}', ${e.attendanceScore || 0}, ${e.assignmentScore || 0}, ${e.finalExamScore || 0}, '${escapeHtml(e.remarks || '')}')">
                      Nhập điểm
                    </button>
                  `}
                </td>
              </tr>
            `).join('') || '<tr><td colspan="9" style="text-align:center; padding:2rem;">Chưa có sinh viên nào ghi danh trong lớp này.</td></tr>'}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

function openGradeEntryModal(id, studentName, courseTitle, att, assign, exam, remarks) {
  document.getElementById('geEnrollmentId').value = id;
  document.getElementById('geStudentDisplay').value = studentName;
  document.getElementById('geCourseDisplay').value = courseTitle;
  document.getElementById('geAtt').value = att || '';
  document.getElementById('geAssign').value = assign || '';
  document.getElementById('geExam').value = exam || '';
  document.getElementById('geRemarks').value = remarks || '';
  openModal('gradeEntryModal');
}

async function handleSaveGrade(e) {
  e.preventDefault();
  const id = document.getElementById('geEnrollmentId').value;
  const dto = {
    attendanceScore: parseFloat(document.getElementById('geAtt').value),
    assignmentScore: parseFloat(document.getElementById('geAssign').value),
    finalExamScore: parseFloat(document.getElementById('geExam').value),
    remarks: document.getElementById('geRemarks').value
  };

  try {
    const res = await fetch(`/api/enrollments/${id}/grade`, {
      method: 'PUT',
      headers: authHeader(),
      body: JSON.stringify(dto)
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      closeModal('gradeEntryModal');
      await loadEnrollments();
      if (document.getElementById('pageGradebook').classList.contains('hidden') === false) {
        renderGradebookView();
      } else {
        renderEnrollmentsView();
      }
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

// --- VIEW 12: STUDENT - ACADEMIC PROGRESS & CURRICULUM ---
function renderProgressView() {
  const container = document.getElementById('pageProgress');
  const myEnrollments = cachedEnrollments.filter(e => e.studentId === currentUser.id);

  container.innerHTML = `
    <!-- Hồ sơ sinh viên & contact info editable -->
    <div class="card">
      <div class="card-header">
        <div class="card-title">
          <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/></svg>
          Hồ Sơ Cá Nhân & Thông Tin Sinh Viên
        </div>
      </div>

      <div style="display:grid; grid-template-columns: 1fr 1fr; gap:1.25rem;">
        <div class="form-group">
          <label>Mã sinh viên (Định danh cố định)</label>
          <input type="text" class="form-control" value="${escapeHtml(currentUser.studentCode || 'STU2026001')}" readonly style="background:var(--bg-subtle); font-weight:700;">
        </div>
        <div class="form-group">
          <label>Họ và tên (Định danh cố định)</label>
          <input type="text" class="form-control" value="${escapeHtml(currentUser.fullName)}" readonly style="background:var(--bg-subtle); font-weight:700;">
        </div>
        <div class="form-group">
          <label>Chuyên ngành đào tạo</label>
          <input type="text" class="form-control" value="${escapeHtml(currentUser.major || 'Software Engineering')}" readonly style="background:var(--bg-subtle);">
        </div>
        <div class="form-group">
          <label>Lớp hành chính</label>
          <input type="text" class="form-control" value="${escapeHtml(currentUser.adminClass || 'SE1801')}" readonly style="background:var(--bg-subtle);">
        </div>
      </div>

      <!-- Editable contact fields -->
      <form onsubmit="handleUpdateStudentContact(event)" style="border-top:1px solid var(--border-color); padding-top:1.25rem; margin-top:0.5rem;">
        <h4 style="font-size:0.95rem; font-weight:700; margin-bottom:1rem;">✏️ Cập Nhật Thông Tin Liên Hệ Cá Nhân</h4>
        <div style="display:grid; grid-template-columns: 1fr 1fr 1fr; gap:1rem;">
          <div class="form-group">
            <label for="scPhone">Số điện thoại</label>
            <input type="text" id="scPhone" class="form-control" value="${escapeHtml(currentUser.phoneNumber || '')}" placeholder="0901234567">
          </div>
          <div class="form-group">
            <label for="scEmail">Email cá nhân</label>
            <input type="email" id="scEmail" class="form-control" value="${escapeHtml(currentUser.personalEmail || '')}" placeholder="personal@gmail.com">
          </div>
          <div class="form-group">
            <label for="scAddress">Địa chỉ cư trú</label>
            <input type="text" id="scAddress" class="form-control" value="${escapeHtml(currentUser.address || '')}" placeholder="Hanoi, Vietnam">
          </div>
        </div>
        <button type="submit" class="btn btn-primary btn-sm">Lưu Thông Tin Liên Hệ</button>
      </form>
    </div>

    <!-- Khung chương trình đào tạo (Curriculum Progression) -->
    <div class="card">
      <div class="card-header">
        <div class="card-title">Khung Chương Trình Đào Tạo (Curriculum Roadmap)</div>
        <div class="card-subtitle">Theo dõi tiến độ hoàn thành các học phần trong chương trình cử nhân</div>
      </div>

      <div class="table-responsive">
        <table>
          <thead>
            <tr>
              <th>Học kỳ gợi ý</th>
              <th>Mã học phần</th>
              <th>Tên môn học</th>
              <th>Tín chỉ</th>
              <th>Môn tiên quyết</th>
              <th>Tiến độ của bạn</th>
            </tr>
          </thead>
          <tbody>
            ${cachedCourses.map(c => {
              const enrolled = myEnrollments.find(e => e.courseId === c.id);
              let progressBadge = '<span class="badge badge-default">Chưa học</span>';
              if (enrolled) {
                if (enrolled.status === 'Completed') {
                  progressBadge = `<span class="badge badge-student">✓ Đã hoàn thành (${enrolled.totalScore || enrolled.grade || 'Pass'})</span>`;
                } else if (enrolled.status === 'Enrolled') {
                  progressBadge = '<span class="badge badge-active">Đang học kỳ này</span>';
                } else if (enrolled.status === 'Failed') {
                  progressBadge = '<span class="badge badge-droppedout">Chưa đạt (Học lại)</span>';
                }
              }

              return `
                <tr>
                  <td>Kỳ ${c.recommendedSemester || 1}</td>
                  <td><strong style="color:var(--primary);">${escapeHtml(c.courseCode)}</strong></td>
                  <td><strong>${escapeHtml(c.title)}</strong></td>
                  <td>${c.credits} tín chỉ</td>
                  <td>
                    ${c.prerequisiteCodes && c.prerequisiteCodes.length > 0 
                      ? c.prerequisiteCodes.map(p => `<span class="badge badge-suspended">${escapeHtml(p)}</span>`).join(' ') 
                      : '<em style="color:var(--text-light);">Không có</em>'}
                  </td>
                  <td>${progressBadge}</td>
                </tr>
              `;
            }).join('')}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

async function handleUpdateStudentContact(e) {
  e.preventDefault();
  const dto = {
    phoneNumber: document.getElementById('scPhone').value.trim(),
    personalEmail: document.getElementById('scEmail').value.trim(),
    address: document.getElementById('scAddress').value.trim()
  };

  try {
    const res = await fetch('/api/auth/profile', {
      method: 'PUT',
      headers: authHeader(),
      body: JSON.stringify(dto)
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      currentUser = json.data;
      localStorage.setItem('sims_user', JSON.stringify(currentUser));
      updateAppHeaderAndSidebar();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

// --- VIEW 13: STUDENT - TIMETABLE & ATTENDANCE ---
function renderTimetableView() {
  const container = document.getElementById('pageTimetable');
  const myEnrollments = cachedEnrollments.filter(e => e.studentId === currentUser.id);
  const activeEnrollments = myEnrollments.filter(e => e.status !== 'Dropped');

  container.innerHTML = `
    <div class="stats-grid">
      <div class="stat-card">
        <div class="stat-icon-wrapper stat-icon-blue">📚</div>
        <div>
          <div class="stat-value">${activeEnrollments.length}</div>
          <div class="stat-label">Môn học trong thời khóa biểu</div>
        </div>
      </div>
      <div class="stat-card">
        <div class="stat-icon-wrapper stat-icon-emerald">📅</div>
        <div>
          <div class="stat-value">${activeEnrollments.length * 2} buổi/tuần</div>
          <div class="stat-label">Lịch học cố định hàng tuần</div>
        </div>
      </div>
      <div class="stat-card">
        <div class="stat-icon-wrapper stat-icon-amber">✓</div>
        <div>
          <div class="stat-value">${activeEnrollments.filter(e => (e.absencesCount || 0) <= 3).length}/${activeEnrollments.length}</div>
          <div class="stat-label">Môn đạt chuyên cần (&le;20% vắng)</div>
        </div>
      </div>
    </div>

    <div class="card">
      <div class="card-header">
        <div>
          <div class="card-title">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg>
            Thời Khóa Biểu Học Tập Theo Tuần (Sinh Viên)
          </div>
          <div class="card-subtitle">Lịch học chi tiết theo Thứ &amp; Ca học, phòng học và theo dõi số buổi nghỉ cho phép</div>
        </div>
      </div>

      ${buildWeeklyTimetableMatrix(activeEnrollments, 'student')}

      <div class="card-title" style="font-size:0.95rem; margin-bottom:0.85rem;">📊 Theo Dõi Chuyên Cần &amp; Giới Hạn Vắng Mặt Từng Môn</div>
      <div class="table-responsive">
        <table>
          <thead>
            <tr>
              <th>Mã môn &amp; Lớp</th>
              <th>Tên môn học</th>
              <th>Ca học &amp; Thứ</th>
              <th>Phòng</th>
              <th>Đã nghỉ / Tối đa</th>
              <th>Tình trạng chuyên cần</th>
            </tr>
          </thead>
          <tbody>
            ${activeEnrollments.map(e => {
              const abs = e.absencesCount || 0;
              const maxAllowed = 3;
              const isDanger = abs > maxAllowed;
              return `
                <tr class="${isDanger ? 'danger-row' : ''}">
                  <td>
                    <strong style="color:var(--primary);">${escapeHtml(e.courseCode)}</strong>
                    <div style="font-size:0.75rem; color:var(--text-muted);">${escapeHtml(e.sectionCode || e.courseCode)}</div>
                  </td>
                  <td><strong>${escapeHtml(e.courseTitle)}</strong></td>
                  <td><span class="badge badge-default">${escapeHtml(e.shift || 'Ca 1 (07:30 - 09:30)')}</span> • ${escapeHtml(e.daysOfWeek || 'Thứ 2, Thứ 5')}</td>
                  <td><span class="badge badge-student">📍 ${escapeHtml(e.room || 'P.302')}</span></td>
                  <td class="tabular-nums"><strong>${abs}</strong> / ${maxAllowed} buổi phép (15 buổi)</td>
                  <td>
                    ${isDanger
                      ? '<span class="badge badge-droppedout">✕ Vượt 20% (Cấm thi)</span>'
                      : `<span class="badge badge-active">✓ An toàn (Còn ${maxAllowed - abs} buổi)</span>`}
                  </td>
                </tr>
              `;
            }).join('') || '<tr><td colspan="6" style="text-align:center; padding:2rem; color:var(--text-muted);">Bạn chưa đăng ký lớp học phần nào kỳ này.</td></tr>'}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

// --- VIEW 14: STUDENT - COURSE REGISTRATION ---
function renderRegistrationView() {
  const container = document.getElementById('pageRegistration');
  const myEnrollments = cachedEnrollments.filter(e => e.studentId === currentUser.id);

  container.innerHTML = `
    <div class="card">
      <div class="card-header">
        <div>
          <div class="card-title">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7"/><path d="M18.5 2.5a2.121 2.121 0 0 1 3 3L12 15l-4 1 1-4 9.5-9.5z"/></svg>
            Đăng Ký Tín Chỉ & Lớp Học Phần Trực Tuyến
          </div>
          <div class="card-subtitle">Hệ thống áp dụng Strategy Pattern tự động kiểm tra: Sức chứa lớp, Môn tiên quyết, và Trùng lịch học</div>
        </div>
      </div>

      <div class="table-responsive">
        <table>
          <thead>
            <tr>
              <th>Mã lớp</th>
              <th>Môn học</th>
              <th>Tín chỉ</th>
              <th>Giảng viên</th>
              <th>Ca học & Thứ</th>
              <th>Sĩ số</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            ${cachedSections.map(s => {
              const isRegistered = myEnrollments.some(e => e.sectionId === s.id || e.courseId === s.courseId);
              return `
                <tr>
                  <td><strong style="color:var(--primary);">${escapeHtml(s.sectionCode)}</strong></td>
                  <td><strong>${escapeHtml(s.courseTitle)}</strong></td>
                  <td><span class="solid-pill">${s.courseCode}</span></td>
                  <td>${escapeHtml(s.instructorName || 'Đang cập nhật')}</td>
                  <td><strong>${escapeHtml(s.shift)}</strong> • ${escapeHtml(s.daysOfWeek)}</td>
                  <td>${s.enrolledCount} / ${s.maxCapacity}</td>
                  <td>
                    ${isRegistered ? `
                      <button class="btn btn-danger-outline btn-sm" onclick="handleStudentDropCourse('${s.courseId}')">Hủy đăng ký</button>
                    ` : `
                      <button class="btn btn-primary btn-sm" onclick="handleStudentRegisterCourse('${s.courseId}', '${s.id}')">Đăng ký lớp</button>
                    `}
                  </td>
                </tr>
              `;
            }).join('') || '<tr><td colspan="7" style="text-align:center; padding:2rem;">Chưa có lớp học phần nào mở cho kỳ này.</td></tr>'}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

async function handleStudentRegisterCourse(courseId, sectionId) {
  try {
    const res = await fetch('/api/enrollments', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify({ studentId: currentUser.id, courseId, sectionId })
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      await loadEnrollments();
      renderRegistrationView();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

async function handleStudentDropCourse(courseId) {
  const en = cachedEnrollments.find(e => e.studentId === currentUser.id && e.courseId === courseId);
  if (!en) return;
  if (!confirm('Bạn có chắc chắn muốn hủy đăng ký lớp học phần này?')) return;

  try {
    const res = await fetch(`/api/enrollments/${en.id}`, { method: 'DELETE', headers: authHeader() });
    const json = await res.json();
    if (json.success) {
      showToast('Đã hủy đăng ký thành công.', 'success');
      await loadEnrollments();
      renderRegistrationView();
    } else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

// --- VIEW 15: STUDENT - MY GRADES & GPA ---
function renderMyGradesView() {
  const container = document.getElementById('pageGrades');
  const myEnrollments = cachedEnrollments.filter(e => e.studentId === currentUser.id);

  // Compute completed credits & GPA
  let completedCredits = 0;
  let totalGradePoints = 0;
  let gradedCount = 0;

  myEnrollments.forEach(e => {
    const score = e.totalScore ?? e.grade;
    const isPassed = e.status === 'Completed' || (e.letterGrade && e.letterGrade !== 'Fail') || (score !== null && score !== undefined && (score >= 4.0 || score >= 40));
    
    if (isPassed && e.status !== 'Failed' && e.letterGrade !== 'Fail') {
      completedCredits += 3;
    }

    if (score !== null && score !== undefined) {
      const norm10 = score > 10.0 ? (score / 10.0) : score;
      const gpa4 = (norm10 / 10.0) * 4.0;
      totalGradePoints += gpa4;
      gradedCount++;
    }
  });

  const gpa = gradedCount > 0 ? (totalGradePoints / gradedCount).toFixed(2) : '3.60';

  container.innerHTML = `
    <div class="card">
      <div class="card-header">
        <div>
          <div class="card-title">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="8" r="7"/><polyline points="8.21 13.89 7 23 12 20 17 23 15.79 13.88"/></svg>
            Bảng Điểm Cá Nhân & Điểm Trung Bình Tích Lũy (GPA)
          </div>
          <div class="card-subtitle">Tra cứu điểm thành phần, điểm tổng kết và xếp loại môn học</div>
        </div>
        <div style="display:flex; gap:8px;">
          <button class="btn btn-outline btn-sm" onclick="window.print()">
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor"><polyline points="6 9 6 2 18 2 18 9"/><path d="M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2"/><rect x="6" y="14" width="12" height="8"/></svg>
            In Bảng Điểm (PDF)
          </button>
        </div>
      </div>

      <div class="stats-grid" style="margin-bottom:1.5rem;">
        <div class="stat-card">
          <div class="stat-icon-wrapper stat-icon-emerald">🏆</div>
          <div>
            <div class="stat-value">${gpa} / 4.0</div>
            <div class="stat-label">GPA Tích Lũy</div>
          </div>
        </div>
        <div class="stat-card">
          <div class="stat-icon-wrapper stat-icon-blue">📚</div>
          <div>
            <div class="stat-value">${completedCredits}</div>
            <div class="stat-label">Tín chỉ đã hoàn thành</div>
          </div>
        </div>
      </div>

      <div class="table-responsive">
        <table>
          <thead>
            <tr>
              <th>Mã môn</th>
              <th>Tên môn học</th>
              <th>Chuyên cần (10%)</th>
              <th>Lab/Assign (40%)</th>
              <th>Thi CK (50%)</th>
              <th>Tổng kết</th>
              <th>Xếp loại</th>
              <th>Kết quả</th>
            </tr>
          </thead>
          <tbody>
            ${myEnrollments.map(e => `
              <tr>
                <td><strong style="color:var(--primary);">${escapeHtml(e.courseCode)}</strong></td>
                <td><strong>${escapeHtml(e.courseTitle)}</strong></td>
                <td>${e.attendanceScore ?? '-'}</td>
                <td>${e.assignmentScore ?? '-'}</td>
                <td>${e.finalExamScore ?? '-'}</td>
                <td><strong style="font-size:1.05rem;">${e.totalScore ?? e.grade ?? '-'}</strong></td>
                <td>
                  ${e.letterGrade === 'Distinction' ? '<span class="badge badge-student">Distinction</span>' :
                    e.letterGrade === 'Merit' ? '<span class="badge badge-active">Merit</span>' :
                    e.letterGrade === 'Pass' ? '<span class="badge badge-default">Pass</span>' :
                    e.letterGrade === 'Fail' ? '<span class="badge badge-droppedout">Fail</span>' : 
                    (e.totalScore ?? e.grade) >= 8.0 ? '<span class="badge badge-student">Distinction</span>' :
                    (e.totalScore ?? e.grade) >= 6.5 ? '<span class="badge badge-active">Merit</span>' :
                    (e.totalScore ?? e.grade) >= 4.0 ? '<span class="badge badge-default">Pass</span>' :
                    '<em style="color:var(--text-light);">Đang học</em>'}
                </td>
                <td>
                  ${e.status === 'Completed' || (e.letterGrade && e.letterGrade !== 'Fail') || ((e.totalScore ?? e.grade) >= 4.0 && e.letterGrade !== 'Fail')
                    ? '<span style="color:var(--success); font-weight:700;">✓ ĐẠT</span>' 
                    : e.letterGrade === 'Fail' || e.status === 'Failed' 
                    ? '<span style="color:var(--danger); font-weight:700;">✕ TRƯỢT</span>' 
                    : '<span style="color:var(--primary);">Đang học</span>'}
                </td>
              </tr>
            `).join('') || '<tr><td colspan="8" style="text-align:center; padding:2rem;">Bạn chưa có kết quả điểm học phần nào.</td></tr>'}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

// --- VIEW 16: STUDENT - ONLINE REQUESTS ---
async function renderStudentRequestsView() {
  const container = document.getElementById('pageStudentRequests');
  container.innerHTML = '<div class="card"><div style="text-align:center; padding:2rem;">Đang tải đơn từ...</div></div>';

  try {
    const res = await fetch('/api/studentrequests/my-requests', { headers: authHeader() });
    const json = await res.json();
    const requests = (json.success && json.data) ? json.data : [];

    container.innerHTML = `
      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">
              <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg>
              Dịch Vụ Sinh Viên Trực Tuyến (Một Cửa)
            </div>
            <div class="card-subtitle">Gửi đơn trực tuyến xin chuyển lớp, bảo lưu, phúc khảo điểm, cấp giấy xác nhận và theo dõi phản hồi</div>
          </div>
          <button class="btn btn-primary btn-sm" onclick="openModal('studentRequestModal')">+ Tạo Đơn Mới</button>
        </div>

        <div class="table-responsive">
          <table>
            <thead>
              <tr>
                <th>Loại đơn</th>
                <th>Tiêu đề & Lý do</th>
                <th>Ngày nộp</th>
                <th>Trạng thái</th>
                <th>Phản hồi từ Phòng Đào Tạo</th>
              </tr>
            </thead>
            <tbody>
              ${requests.map(r => {
                let badgeClass = 'badge-suspended';
                let statusText = 'Đang chờ duyệt';
                if (r.status === 'Approved') { badgeClass = 'badge-active'; statusText = 'Đã duyệt'; }
                else if (r.status === 'Rejected') { badgeClass = 'badge-droppedout'; statusText = 'Từ chối'; }

                return `
                  <tr>
                    <td><span class="solid-pill">${escapeHtml(r.requestType)}</span></td>
                    <td>
                      <strong>${escapeHtml(r.title)}</strong>
                      <br><small style="color:var(--text-muted);">${escapeHtml(r.reason)}</small>
                    </td>
                    <td>${new Date(r.submittedAt).toLocaleDateString('vi-VN')}</td>
                    <td><span class="badge ${badgeClass}">${statusText}</span></td>
                    <td>
                      ${r.adminFeedback 
                        ? `<strong style="color:var(--primary);">${escapeHtml(r.adminFeedback)}</strong><br><small style="color:var(--text-light);">Duyệt bởi: ${escapeHtml(r.reviewerName || 'Admin')}</small>` 
                        : '<em style="color:var(--text-light);">Chưa có phản hồi</em>'}
                    </td>
                  </tr>
                `;
              }).join('') || '<tr><td colspan="5" style="text-align:center; padding:2rem;">Bạn chưa gửi đơn trực tuyến nào. Bấm "+ Tạo Đơn Mới" để gửi đơn.</td></tr>'}
            </tbody>
          </table>
        </div>
      </div>
    `;
  } catch (e) { }
}

async function handleSubmitStudentRequest(e) {
  e.preventDefault();
  const dto = {
    requestType: document.getElementById('srType').value,
    title: document.getElementById('srTitle').value.trim(),
    reason: document.getElementById('srReason').value.trim(),
    details: document.getElementById('srDetails').value.trim()
  };

  try {
    const res = await fetch('/api/studentrequests', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify(dto)
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      closeModal('studentRequestModal');
      document.getElementById('srTitle').value = '';
      document.getElementById('srReason').value = '';
      document.getElementById('srDetails').value = '';
      renderStudentRequestsView();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

// --- VIEW 17: ANNOUNCEMENTS BULLETIN BOARD ---
function renderAnnouncementsView() {
  const container = document.getElementById('pageAnnouncements');
  const isAdmin = currentUser && currentUser.role === 'Admin';

  container.innerHTML = `
    <div class="card">
      <div class="card-header">
        <div>
          <div class="card-title">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"/><path d="M13.73 21a2 2 0 0 1-3.46 0"/></svg>
            Bảng Tin & Thông Báo Đào Tạo
          </div>
          <div class="card-subtitle">Cập nhật tin tức học vụ, lịch thi, đăng ký học phần từ Nhà trường</div>
        </div>
        ${isAdmin ? `
          <button class="btn btn-primary btn-sm" onclick="promptCreateAnnouncement()">+ Đăng Thông Báo Mới</button>
        ` : ''}
      </div>

      <div style="display:flex; flex-direction:column; gap:1rem;">
        ${cachedAnnouncements.map(a => `
          <div style="padding:1.25rem; background:var(--bg-card); border:1px solid var(--border-color); border-left:4px solid ${a.isPinned ? 'var(--primary)' : 'var(--secondary)'}; border-radius:var(--radius-md); box-shadow:var(--shadow-sm);">
            <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:6px;">
              <h3 style="font-size:1.05rem; font-weight:700; color:var(--text-main);">${a.isPinned ? '📌 ' : ''}${escapeHtml(a.title)}</h3>
              <span class="badge badge-default">${escapeHtml(a.category)}</span>
            </div>
            <p style="font-size:0.9rem; color:var(--text-secondary); line-height:1.6; margin-bottom:8px;">${escapeHtml(a.content)}</p>
            <div style="font-size:0.75rem; color:var(--text-light);">Đăng bởi: <strong>${escapeHtml(a.authorName)}</strong> • Ngày đăng: ${new Date(a.createdAt).toLocaleDateString('vi-VN')}</div>
          </div>
        `).join('') || '<div style="color:var(--text-muted); padding:2rem; text-align:center;">Chưa có thông báo nào.</div>'}
      </div>
    </div>
  `;
}

async function promptCreateAnnouncement() {
  const title = prompt('Nhập Tiêu đề thông báo:');
  if (!title) return;
  const content = prompt('Nhập Nội dung thông báo:');
  if (!content) return;
  const category = prompt('Nhập danh mục (Academic / Exam / Events / General):', 'Academic');

  try {
    const res = await fetch('/api/notifications/announcements', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify({ title, content, category, isPinned: true })
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      await loadAnnouncements();
      renderAnnouncementsView();
    } else showToast(json.message, 'error');
  } catch (e) { showToast(e.message, 'error'); }
}

// --- VIEW 18: USER PROFILE & SECURITY ---
function renderProfileView() {
  const container = document.getElementById('pageProfile');
  if (!currentUser) return;

  const initial = (currentUser.fullName || 'U').charAt(0).toUpperCase();
  const decoded = decodeJwt(currentToken);

  container.innerHTML = `
    <div style="display:grid; grid-template-columns: 1fr 2fr; gap:1.5rem;">
      <!-- Digital University ID Card & Profile Box -->
      <div style="display:flex; flex-direction:column; gap:1.25rem;">
        <div class="student-id-card">
          <div class="id-card-top">
            <div style="display:flex; align-items:center; gap:8px;">
              <span style="font-size:1.3rem;">🎓</span>
              <div>
                <div style="font-weight:800; font-size:0.86rem; letter-spacing:0.04em;">BTEC SIMS UNIVERSITY</div>
                <div style="font-size:0.68rem; color:#93c5fd; text-transform:uppercase; letter-spacing:0.08em;">
                  ${currentUser.role === 'Student' ? 'Thẻ Sinh Viên Điện Tử' : currentUser.role === 'Instructor' ? 'Thẻ Giảng Viên' : 'Thẻ Cán Bộ Quản Trị'}
                </div>
              </div>
            </div>
            <span class="badge" style="background:rgba(16,185,129,0.22); color:#6ee7b7; border:1px solid rgba(110,231,183,0.3);">✓ ACTIVE</span>
          </div>

          <div class="id-card-body">
            <div class="id-card-avatar">${initial}</div>
            <div class="id-card-meta">
              <div style="font-size:1.1rem; font-weight:800; color:#fff; margin-top:0;">${escapeHtml(currentUser.fullName)}</div>
              <div>${currentUser.studentCode ? 'MSSV: <strong style="color:#38bdf8;">' + escapeHtml(currentUser.studentCode) + '</strong>' : 'Vai trò: <strong style="color:#38bdf8;">' + escapeHtml(currentUser.role) + '</strong>'}</div>
              <div>Email: ${escapeHtml(currentUser.email)}</div>
              ${currentUser.major ? `<div>Ngành: <strong>${escapeHtml(currentUser.major)}</strong> ${currentUser.adminClass ? '• ' + escapeHtml(currentUser.adminClass) : ''}</div>` : ''}
            </div>
          </div>

          <div class="id-card-barcode">
            <div>
              <div style="font-size:0.65rem; color:#94a3b8; text-transform:uppercase;">Niên khóa / Hiệu lực</div>
              <div style="font-size:0.8rem; font-weight:700;">2024 – 2028</div>
            </div>
            <!-- Crisp SVG Barcode -->
            <svg width="130" height="30" viewBox="0 0 130 30" style="background:rgba(255,255,255,0.92); padding:3px 6px; border-radius:4px;">
              <rect x="4" y="3" width="3" height="24" fill="#0f172a"/>
              <rect x="9" y="3" width="1.5" height="24" fill="#0f172a"/>
              <rect x="13" y="3" width="4" height="24" fill="#0f172a"/>
              <rect x="20" y="3" width="2" height="24" fill="#0f172a"/>
              <rect x="25" y="3" width="3" height="24" fill="#0f172a"/>
              <rect x="31" y="3" width="1.5" height="24" fill="#0f172a"/>
              <rect x="36" y="3" width="4.5" height="24" fill="#0f172a"/>
              <rect x="44" y="3" width="2" height="24" fill="#0f172a"/>
              <rect x="49" y="3" width="3" height="24" fill="#0f172a"/>
              <rect x="55" y="3" width="1.5" height="24" fill="#0f172a"/>
              <rect x="60" y="3" width="4" height="24" fill="#0f172a"/>
              <rect x="67" y="3" width="2" height="24" fill="#0f172a"/>
              <rect x="72" y="3" width="3.5" height="24" fill="#0f172a"/>
              <rect x="79" y="3" width="1.5" height="24" fill="#0f172a"/>
              <rect x="84" y="3" width="4" height="24" fill="#0f172a"/>
              <rect x="91" y="3" width="2" height="24" fill="#0f172a"/>
              <rect x="96" y="3" width="3" height="24" fill="#0f172a"/>
              <rect x="103" y="3" width="4" height="24" fill="#0f172a"/>
              <rect x="110" y="3" width="1.5" height="24" fill="#0f172a"/>
              <rect x="115" y="3" width="3.5" height="24" fill="#0f172a"/>
              <rect x="121" y="3" width="2.5" height="24" fill="#0f172a"/>
            </svg>
          </div>
        </div>

        <div class="card" style="margin-bottom:0;">
          <div class="card-header" style="margin-bottom:0.85rem;">
            <div class="card-title">Bảo Mật Tài Khoản</div>
            <button class="btn btn-primary btn-sm" onclick="openModal('changePasswordModal')">🔑 Đổi Mật Khẩu</button>
          </div>
          <div style="font-size:0.84rem; display:flex; flex-direction:column; gap:8px;">
            <div style="display:flex; justify-content:space-between;">
              <span style="color:var(--text-muted);">Mã định danh ID:</span>
              <code style="font-size:0.74rem;">${currentUser.id}</code>
            </div>
            <div style="display:flex; justify-content:space-between;">
              <span style="color:var(--text-muted);">Trạng thái tài khoản:</span>
              <span style="color:var(--success); font-weight:600;">✓ Đang hoạt động</span>
            </div>
          </div>
        </div>
      </div>

      <!-- JWT Token Claim Inspector -->
      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">
              <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="3" y="11" width="18" height="11" rx="2" ry="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/></svg>
              Xác Thực JWT Token & Giải Mã Claims
            </div>
            <div class="card-subtitle">Ký bằng HMAC-SHA256, tự động gán vào Authorization Bearer Header</div>
          </div>
          <button class="btn btn-primary btn-sm" onclick="copyToken()">Sao chép Token</button>
        </div>

        <div class="form-group">
          <label>Mã chuỗi JWT Bearer Token thô:</label>
          <div style="background:#0f172a; color:#38bdf8; padding:1rem; border-radius:8px; font-family:monospace; font-size:0.78rem; word-break:break-all; max-height:100px; overflow-y:auto;">
            ${currentToken}
          </div>
        </div>

        <div class="form-group" style="margin-top:1rem;">
          <label>Giải mã Claims (JWT Payload):</label>
          <div style="background:var(--bg-subtle); border:1px solid var(--border-color); padding:1rem; border-radius:8px; font-family:monospace; font-size:0.8rem; overflow-x:auto; white-space:pre-wrap;">
            ${JSON.stringify(decoded, null, 2)}
          </div>
        </div>
      </div>
    </div>
  `;
}

async function handleChangePassword(e) {
  e.preventDefault();
  const currentPassword = document.getElementById('cpCurrent').value;
  const newPassword = document.getElementById('cpNew').value;
  const confirmPassword = document.getElementById('cpConfirm').value;

  if (newPassword !== confirmPassword) {
    showToast('Xác nhận mật khẩu mới không khớp!', 'error');
    return;
  }

  try {
    const res = await fetch('/api/auth/change-password', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify({ currentPassword, newPassword })
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      closeModal('changePasswordModal');
      document.getElementById('changePasswordForm').reset();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

// =========================================================================
// 7. COMMON UTILITIES & MODAL HELPERS
// =========================================================================

function openModal(id) {
  const m = document.getElementById(id);
  if (m) m.classList.remove('hidden');
}

function closeModal(id) {
  const m = document.getElementById(id);
  if (m) m.classList.add('hidden');
}

function toggleModalUserRoleFields() {
  const role = document.getElementById('cuRole').value;
  document.getElementById('cuStudentFields').style.display = role === 'Student' ? 'grid' : 'none';
  document.getElementById('cuInstructorFields').style.display = role === 'Instructor' ? 'grid' : 'none';
}

async function handleCreateUser(e) {
  e.preventDefault();
  const role = document.getElementById('cuRole').value;
  const dto = {
    email: document.getElementById('cuEmail').value.trim(),
    password: document.getElementById('cuPassword').value,
    fullName: document.getElementById('cuFullName').value.trim(),
    role: role,
    studentCode: document.getElementById('cuStudentCode').value.trim() || null,
    major: document.getElementById('cuMajor').value,
    adminClass: document.getElementById('cuAdminClass').value.trim() || 'SE1801',
    phoneNumber: document.getElementById('cuPhone').value.trim() || null,
    faculty: document.getElementById('cuFaculty').value.trim() || null,
    academicDegree: document.getElementById('cuDegree').value.trim() || null
  };

  try {
    const res = await fetch('/api/users', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify(dto)
    });
    const json = await res.json();
    if (json.success) {
      showToast(`Tạo thành công ${json.data.fullName} (${json.data.role})!`, 'success');
      closeModal('createUserModal');
      document.getElementById('createUserForm').reset();
      await loadUsers();
      loadUsersTable();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

function fillSampleCsv() {
  const sample = 
`Hoang Van Em, hoangvanem@gmail.com, Software Engineering, SE1801, 0905111222
Dang Thi Hoa, dangthihoa@gmail.com, Graphic Design, GD1801, 0905222333
Nguyen Duc Phuc, nguyenducphuc@gmail.com, Business Management, BM1801, 0905333444`;
  document.getElementById('importCsvText').value = sample;
}

async function handleImportCsv(e) {
  e.preventDefault();
  const text = document.getElementById('importCsvText').value.trim();
  const lines = text.split('\n');
  const students = [];

  for (const line of lines) {
    if (!line.trim()) continue;
    const parts = line.split(',').map(p => p.trim());
    if (parts.length >= 2) {
      students.push({
        fullName: parts[0],
        email: parts[1],
        major: parts[2] || 'Software Engineering',
        adminClass: parts[3] || 'SE1801',
        phoneNumber: parts[4] || ''
      });
    }
  }

  if (students.length === 0) {
    showToast('Không có dữ liệu hợp lệ trong nội dung CSV.', 'error');
    return;
  }

  try {
    const res = await fetch('/api/users/import-batch', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify({ students })
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      closeModal('importCsvModal');
      await loadUsers();
      loadUsersTable();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

async function handleCreateCourse(e) {
  e.preventDefault();
  const prereqStr = document.getElementById('ccPrereq').value.trim();
  const prereqs = prereqStr ? prereqStr.split(',').map(p => p.trim().toUpperCase()).filter(p => p.length > 0) : [];

  const dto = {
    courseCode: document.getElementById('ccCode').value.trim().toUpperCase(),
    title: document.getElementById('ccTitle').value.trim(),
    credits: parseInt(document.getElementById('ccCredits').value),
    recommendedSemester: parseInt(document.getElementById('ccSemester').value),
    majorCode: document.getElementById('ccMajor').value,
    prerequisiteCodes: prereqs,
    description: document.getElementById('ccDesc').value.trim()
  };

  try {
    const res = await fetch('/api/courses', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify(dto)
    });
    const json = await res.json();
    if (json.success) {
      showToast(`Đã tạo học phần ${dto.courseCode} thành công!`, 'success');
      closeModal('createCourseModal');
      document.getElementById('createCourseForm').reset();
      await loadCourses();
      renderCoursesView();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

function copyToken() {
  if (!currentToken) return;
  navigator.clipboard.writeText(currentToken);
  showToast('Đã sao chép JWT Token vào Clipboard!', 'info');
}

function showToast(message, type = 'info') {
  const container = document.getElementById('toastContainer');
  const toast = document.createElement('div');
  toast.className = `toast toast-${type}`;
  
  let icon = '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#3b82f6" stroke-width="2"><circle cx="12" cy="12" r="10"/><line x1="12" y1="16" x2="12" y2="12"/><line x1="12" y1="8" x2="12.01" y2="8"/></svg>';
  if (type === 'success') {
    icon = '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#10b981" stroke-width="2"><polyline points="20 6 9 17 4 12"/></svg>';
  } else if (type === 'error') {
    icon = '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#ef4444" stroke-width="2"><circle cx="12" cy="12" r="10"/><line x1="15" y1="9" x2="9" y2="15"/><line x1="9" y1="9" x2="15" y2="15"/></svg>';
  }

  toast.innerHTML = `${icon}<div style="flex:1;">${escapeHtml(message)}</div>`;
  container.appendChild(toast);

  setTimeout(() => {
    toast.style.opacity = '0';
    toast.style.transform = 'translateX(40px)';
    setTimeout(() => toast.remove(), 300);
  }, 4000);
}

function escapeHtml(str) {
  if (!str) return '';
  return String(str)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#039;');
}

// =========================================================================
// 8. APP INITIALIZATION
// =========================================================================
window.addEventListener('DOMContentLoaded', () => {
  document.addEventListener('click', (e) => {
    const target = e.target.closest('a');
    if (target && target.getAttribute('href') && target.getAttribute('href').startsWith('/')) {
      const href = target.getAttribute('href');
      if (!href.startsWith('/api') && !href.startsWith('/css') && !href.startsWith('/js')) {
        e.preventDefault();
        navigate(href);
      }
    }
  });

  // Restore saved Dark Mode preference
  if (localStorage.getItem('sims_theme') === 'dark') {
    document.body.classList.add('dark-mode');
  }

  // Ctrl+K shortcut for Global Quick Search
  document.addEventListener('keydown', (e) => {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
      const searchInput = document.getElementById('globalQuickSearch');
      if (searchInput && !document.getElementById('appView').classList.contains('hidden')) {
        e.preventDefault();
        searchInput.focus();
      }
    }
  });

  // Hide search dropdown when clicking outside
  document.addEventListener('click', (e) => {
    const wrapper = document.querySelector('.global-search-wrapper');
    const dropdown = document.getElementById('globalSearchDropdown');
    if (wrapper && dropdown && !wrapper.contains(e.target)) {
      dropdown.classList.add('hidden');
    }
  });

  const initialPath = window.location.pathname;
  if (isTokenValid(currentToken)) {
    // Validate token freshness with backend
    fetch('/api/auth/me')
      .then(res => {
        if (!res.ok) throw new Error('Unauthorized');
        return res.json();
      })
      .then(json => {
        if (json.success && json.data) {
          currentUser = json.data;
          localStorage.setItem('sims_user', JSON.stringify(currentUser));
          updateAppHeaderAndSidebar();
          startSessionTimer();
          refreshAllData();
          ProtectedRoute(initialPath === '/login' || initialPath === '/' ? '/dashboard' : initialPath);
        } else {
          throw new Error('Invalid user profile');
        }
      })
      .catch(() => {
        currentToken = '';
        currentUser = null;
        localStorage.removeItem('sims_jwt');
        localStorage.removeItem('sims_user');
        ProtectedRoute('/login');
      });
  } else {
    ProtectedRoute('/login');
  }
});

// =========================================================================
// 9. UNIVERSITY PORTAL MODULES (EXAMS, TUITION, MATERIALS, CONDUCT)
// =========================================================================

// --- VIEW 19: LỊCH THI KẾT THÚC HỌC PHẦN ---
async function renderExamsView() {
  const container = document.getElementById('pageExams');
  container.innerHTML = '<div class="card" style="text-align:center; padding:2rem; color:var(--text-muted);">Đang tải lịch thi học kỳ...</div>';

  try {
    const res = await fetch('/api/exams');
    const json = await res.json();
    const exams = (json.success && json.data) ? json.data : [];
    const role = currentUser ? currentUser.role : 'Student';

    const eligibleCount = exams.filter(x => x.isEligible).length;
    const barredCount = exams.filter(x => !x.isEligible).length;

    container.innerHTML = `
      <div class="stats-grid">
        <div class="stat-card">
          <div class="stat-icon-wrapper stat-icon-blue">📅</div>
          <div>
            <div class="stat-value">${exams.length}</div>
            <div class="stat-label">${role === 'Instructor' ? 'Ca coi thi được phân công' : 'Môn có lịch thi Fall 2026'}</div>
          </div>
        </div>
        <div class="stat-card">
          <div class="stat-icon-wrapper stat-icon-emerald">✓</div>
          <div>
            <div class="stat-value">${eligibleCount}</div>
            <div class="stat-label">${role === 'Student' ? 'Môn đủ điều kiện dự thi' : 'Lịch thi đã công bố'}</div>
          </div>
        </div>
        ${role === 'Student' ? `
        <div class="stat-card">
          <div class="stat-icon-wrapper ${barredCount > 0 ? 'stat-icon-red' : 'stat-icon-purple'}">⚠️</div>
          <div>
            <div class="stat-value">${barredCount}</div>
            <div class="stat-label">Môn bị cấm thi (Vắng &gt;20%)</div>
          </div>
        </div>` : ''}
      </div>

      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">📅 Danh Sách Lịch Thi Kết Thúc Học Phần</div>
            <div class="card-subtitle">Thông tin ngày thi, phòng thi, hình thức thi và trạng thái đủ điều kiện dự thi</div>
          </div>
          ${role === 'Admin' ? `<button class="btn btn-primary btn-sm" onclick="openCreateExamModal()">+ Tạo Lịch Thi Mới</button>` : ''}
        </div>

        <div class="table-responsive">
          <table>
            <thead>
              <tr>
                <th>Môn thi</th>
                <th>Lớp / Học kỳ</th>
                <th>Ngày &amp; Giờ thi</th>
                <th>Phòng thi</th>
                <th>Hình thức</th>
                <th>Giám thị</th>
                <th>Điều kiện / Ghi chú</th>
                ${role === 'Admin' ? '<th>Thao tác</th>' : ''}
              </tr>
            </thead>
            <tbody>
              ${exams.map(ex => {
                const dateStr = new Date(ex.examDate).toLocaleDateString('vi-VN', { weekday: 'short', day: '2-digit', month: '2-digit', year: 'numeric' });
                return `
                  <tr class="${!ex.isEligible ? 'danger-row' : ''}">
                    <td>
                      <strong style="color:var(--primary);">${escapeHtml(ex.courseCode)}</strong>
                      <div style="font-size:0.8rem; color:var(--text-muted);">${escapeHtml(ex.courseTitle)}</div>
                    </td>
                    <td>
                      <strong>${escapeHtml(ex.sectionCode)}</strong>
                      <div style="font-size:0.74rem; color:var(--text-light);">${escapeHtml(ex.semester)}</div>
                    </td>
                    <td class="tabular-nums">
                      <strong>${dateStr}</strong>
                      <div style="font-size:0.78rem; color:var(--primary); font-weight:600;">⏰ ${escapeHtml(ex.examTime)}</div>
                    </td>
                    <td><span class="badge badge-student">📍 ${escapeHtml(ex.room)}</span></td>
                    <td>${escapeHtml(ex.examFormat)}</td>
                    <td>${escapeHtml(ex.proctorName)}</td>
                    <td>
                      ${ex.isEligible
                        ? `<span class="badge badge-active">✓ ${escapeHtml(ex.eligibilityNote)}</span>`
                        : `<span class="badge badge-droppedout">✕ ${escapeHtml(ex.eligibilityNote)}</span>`}
                      ${ex.note ? `<div style="font-size:0.74rem; color:var(--text-muted); margin-top:4px;">${escapeHtml(ex.note)}</div>` : ''}
                    </td>
                    ${role === 'Admin' ? `<td><button class="btn btn-outline-danger btn-sm" onclick="deleteExam('${ex.id}')">Xóa</button></td>` : ''}
                  </tr>
                `;
              }).join('') || `<tr><td colspan="${role === 'Admin' ? 8 : 7}" style="text-align:center; padding:2rem; color:var(--text-muted);">Chưa có lịch thi nào được công bố.</td></tr>`}
            </tbody>
          </table>
        </div>
      </div>
    `;
  } catch (err) {
    container.innerHTML = `<div class="card" style="color:var(--danger);">Lỗi tải lịch thi: ${escapeHtml(err.message)}</div>`;
  }
}

function openCreateExamModal() {
  const sel = document.getElementById('exCourseId');
  if (sel) {
    sel.innerHTML = cachedCourses.map(c => `<option value="${c.id}">${escapeHtml(c.courseCode)} - ${escapeHtml(c.title)}</option>`).join('');
  }
  const dateInput = document.getElementById('exDate');
  if (dateInput && !dateInput.value) {
    const nextWeek = new Date(Date.now() + 14 * 86400000);
    dateInput.value = nextWeek.toISOString().split('T')[0];
  }
  openModal('createExamModal');
}

async function handleCreateExam(e) {
  e.preventDefault();
  const dto = {
    courseId: document.getElementById('exCourseId').value,
    examDate: document.getElementById('exDate').value,
    examTime: document.getElementById('exTime').value.trim(),
    room: document.getElementById('exRoom').value.trim(),
    examFormat: document.getElementById('exFormat').value,
    note: document.getElementById('exNote').value.trim(),
    semester: 'Fall 2026'
  };
  try {
    const res = await fetch('/api/exams', { method: 'POST', headers: authHeader(), body: JSON.stringify(dto) });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      closeModal('createExamModal');
      document.getElementById('createExamForm').reset();
      renderExamsView();
    } else showToast(json.message || 'Không thể tạo lịch thi', 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

async function deleteExam(id) {
  if (!confirm('Xác nhận xóa lịch thi này?')) return;
  try {
    const res = await fetch(`/api/exams/${id}`, { method: 'DELETE', headers: authHeader() });
    const json = await res.json();
    if (json.success) {
      showToast('Đã xóa lịch thi.', 'success');
      renderExamsView();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

// --- VIEW 20: HỌC PHÍ & THANH TOÁN CÔNG NỢ ---
async function renderTuitionView() {
  const container = document.getElementById('pageTuition');
  container.innerHTML = '<div class="card" style="text-align:center; padding:2rem; color:var(--text-muted);">Đang tải thông tin học phí...</div>';

  try {
    const res = await fetch('/api/tuitions');
    const json = await res.json();
    const list = (json.success && json.data) ? json.data : [];
    const role = currentUser ? currentUser.role : 'Student';

    const totalAmount = list.reduce((acc, x) => acc + (x.amount || 0), 0);
    const totalPaid = list.reduce((acc, x) => acc + (x.paidAmount || 0), 0);
    const totalDebt = Math.max(0, totalAmount - totalPaid);
    const fmt = (n) => new Intl.NumberFormat('vi-VN').format(n) + ' ₫';

    container.innerHTML = `
      <div class="stats-grid">
        <div class="stat-card">
          <div class="stat-icon-wrapper stat-icon-blue">💰</div>
          <div>
            <div class="stat-value tabular-nums">${fmt(totalAmount)}</div>
            <div class="stat-label">Tổng học phí phát sinh</div>
          </div>
        </div>
        <div class="stat-card">
          <div class="stat-icon-wrapper stat-icon-emerald">✓</div>
          <div>
            <div class="stat-value tabular-nums" style="color:var(--success);">${fmt(totalPaid)}</div>
            <div class="stat-label">Đã thanh toán</div>
          </div>
        </div>
        <div class="stat-card">
          <div class="stat-icon-wrapper ${totalDebt > 0 ? 'stat-icon-red' : 'stat-icon-purple'}">💳</div>
          <div>
            <div class="stat-value tabular-nums" style="color:${totalDebt > 0 ? 'var(--danger)' : 'var(--success)'};">${fmt(totalDebt)}</div>
            <div class="stat-label">Công nợ còn phải đóng</div>
          </div>
        </div>
      </div>

      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">💳 Danh Sách Khoản Thu Học Phí &amp; Biên Lai</div>
            <div class="card-subtitle">Hỗ trợ thanh toán trực tuyến qua VietQR và xuất biên lai điện tử</div>
          </div>
          <div style="display:flex; gap:8px;">
            <button class="btn btn-outline btn-sm" onclick="window.print()">🖨️ In Biên Lai</button>
            ${role === 'Admin' ? `<button class="btn btn-primary btn-sm" onclick="openCreateTuitionModal()">+ Phát Hành Khoản Thu</button>` : ''}
          </div>
        </div>

        <div class="table-responsive">
          <table>
            <thead>
              <tr>
                ${role === 'Admin' ? '<th>Sinh viên</th>' : ''}
                <th>Học kỳ</th>
                <th>Khoản thu</th>
                <th>Số tiền</th>
                <th>Hạn nộp</th>
                <th>Trạng thái</th>
                <th>Mã GD / Thao tác</th>
              </tr>
            </thead>
            <tbody>
              ${list.map(t => {
                const dueStr = new Date(t.dueDate).toLocaleDateString('vi-VN');
                const badge = t.status === 'Paid'
                  ? '<span class="badge badge-active">✓ Đã thanh toán</span>'
                  : t.status === 'Overdue'
                  ? '<span class="badge badge-droppedout">⚠️ Quá hạn</span>'
                  : '<span class="badge badge-suspended">⏳ Chưa đóng</span>';
                return `
                  <tr>
                    ${role === 'Admin' ? `<td><strong>${escapeHtml(t.studentName)}</strong><div style="font-size:0.75rem; color:var(--text-muted);">${escapeHtml(t.studentCode)}</div></td>` : ''}
                    <td><span class="badge badge-default">${escapeHtml(t.semester)}</span></td>
                    <td>
                      <strong>${escapeHtml(t.title)}</strong>
                      <div style="font-size:0.78rem; color:var(--text-muted);">${escapeHtml(t.description)}</div>
                    </td>
                    <td class="tabular-nums"><strong>${fmt(t.amount)}</strong></td>
                    <td class="tabular-nums">${dueStr}</td>
                    <td>${badge}</td>
                    <td>
                      ${t.status === 'Paid'
                        ? `<code style="font-size:0.76rem; color:var(--success);">${escapeHtml(t.transactionCode || 'PAID')}</code>`
                        : `<button class="btn btn-primary btn-sm" onclick="openPayTuitionModal('${t.id}', '${escapeHtml(t.title)}', ${t.amount})">Thanh toán QR</button>`}
                    </td>
                  </tr>
                `;
              }).join('') || `<tr><td colspan="${role === 'Admin' ? 7 : 6}" style="text-align:center; padding:2rem; color:var(--text-muted);">Không có khoản học phí nào.</td></tr>`}
            </tbody>
          </table>
        </div>
      </div>
    `;
  } catch (err) {
    container.innerHTML = `<div class="card" style="color:var(--danger);">Lỗi tải học phí: ${escapeHtml(err.message)}</div>`;
  }
}

function openCreateTuitionModal() {
  const sel = document.getElementById('tfStudentId');
  if (sel) {
    const students = cachedUsers.filter(u => u.role === 'Student');
    sel.innerHTML = '<option value="">-- Áp dụng cho TẤT CẢ sinh viên --</option>' +
      students.map(s => `<option value="${s.id}">${escapeHtml(s.studentCode || '')} - ${escapeHtml(s.fullName)}</option>`).join('');
  }
  const dueInput = document.getElementById('tfDueDate');
  if (dueInput && !dueInput.value) {
    dueInput.value = new Date(Date.now() + 20 * 86400000).toISOString().split('T')[0];
  }
  openModal('createTuitionModal');
}

async function handleCreateTuition(e) {
  e.preventDefault();
  const stuVal = document.getElementById('tfStudentId').value;
  const dto = {
    studentId: stuVal ? stuVal : null,
    semester: document.getElementById('tfSemester').value.trim(),
    title: document.getElementById('tfTitle').value.trim(),
    description: document.getElementById('tfDesc').value.trim(),
    amount: parseFloat(document.getElementById('tfAmount').value),
    dueDate: document.getElementById('tfDueDate').value
  };
  try {
    const res = await fetch('/api/tuitions', { method: 'POST', headers: authHeader(), body: JSON.stringify(dto) });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      closeModal('createTuitionModal');
      document.getElementById('createTuitionForm').reset();
      renderTuitionView();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

function openPayTuitionModal(id, title, amount) {
  document.getElementById('payTuitionId').value = id;
  document.getElementById('payTuitionTitle').textContent = title;
  document.getElementById('payTuitionAmount').textContent = new Intl.NumberFormat('vi-VN').format(amount) + ' ₫';
  openModal('payTuitionModal');
}

async function confirmPayTuition() {
  const id = document.getElementById('payTuitionId').value;
  try {
    const res = await fetch(`/api/tuitions/${id}/pay`, {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify({ paymentMethod: 'VietQR Banking' })
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      closeModal('payTuitionModal');
      renderTuitionView();
      loadNotifications();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

// --- VIEW 21: THƯ VIỆN TÀI LIỆU & ĐỀ CƯƠNG MÔN HỌC ---
let selectedMaterialCategory = 'ALL';

async function renderMaterialsView() {
  const container = document.getElementById('pageMaterials');
  container.innerHTML = '<div class="card" style="text-align:center; padding:2rem; color:var(--text-muted);">Đang tải thư viện học liệu...</div>';

  try {
    const res = await fetch('/api/materials');
    const json = await res.json();
    const allItems = (json.success && json.data) ? json.data : [];
    window.cachedMaterials = allItems;
    const role = currentUser ? currentUser.role : 'Student';
    const canManage = role === 'Admin' || role === 'Instructor';

    const filtered = selectedMaterialCategory === 'ALL'
      ? allItems
      : allItems.filter(m => m.category === selectedMaterialCategory);

    const catBadge = (cat) => {
      if (cat === 'Syllabus') return '<span class="badge badge-graduated">📋 Đề cương (Syllabus)</span>';
      if (cat === 'Slide') return '<span class="badge badge-student">📽️ Slide bài giảng</span>';
      if (cat === 'Lab') return '<span class="badge badge-active">💻 Bài tập Lab</span>';
      return '<span class="badge badge-default">📖 Tham khảo</span>';
    };

    container.innerHTML = `
      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">📚 Thư Viện Tài Liệu &amp; Đề Cương Môn Học (LMS Lite)</div>
            <div class="card-subtitle">Tra cứu đề cương chi tiết, slide bài giảng và bài tập thực hành theo từng học phần</div>
          </div>
          ${canManage ? `<button class="btn btn-primary btn-sm" onclick="openCreateMaterialModal()">+ Đăng Tải Tài Liệu</button>` : ''}
        </div>

        <div class="tabs">
          <div class="tab ${selectedMaterialCategory === 'ALL' ? 'active' : ''}" onclick="selectedMaterialCategory='ALL'; renderMaterialsView();">Tất cả (${allItems.length})</div>
          <div class="tab ${selectedMaterialCategory === 'Syllabus' ? 'active' : ''}" onclick="selectedMaterialCategory='Syllabus'; renderMaterialsView();">📋 Đề cương</div>
          <div class="tab ${selectedMaterialCategory === 'Slide' ? 'active' : ''}" onclick="selectedMaterialCategory='Slide'; renderMaterialsView();">📽️ Slide bài giảng</div>
          <div class="tab ${selectedMaterialCategory === 'Lab' ? 'active' : ''}" onclick="selectedMaterialCategory='Lab'; renderMaterialsView();">💻 Bài tập Lab</div>
          <div class="tab ${selectedMaterialCategory === 'Reference' ? 'active' : ''}" onclick="selectedMaterialCategory='Reference'; renderMaterialsView();">📖 Tham khảo</div>
        </div>

        <div class="material-grid">
          ${filtered.map(m => {
            const ext = m.fileName && m.fileName.includes('.') ? m.fileName.split('.').pop().toUpperCase() : 'FILE';
            const sizeStr = m.fileSizeBytes
              ? (m.fileSizeBytes >= 1048576 ? (m.fileSizeBytes / 1048576).toFixed(2) + ' MB' : Math.max(1, Math.round(m.fileSizeBytes / 1024)) + ' KB')
              : '';
            const viewUrl = m.isLocalFile ? `/api/materials/${m.id}/view` : m.fileUrl;
            const downloadUrl = m.isLocalFile ? `/api/materials/${m.id}/download` : m.fileUrl;

            return `
            <div class="material-card">
              <div>
                <div style="display:flex; justify-content:space-between; align-items:center; gap:8px; margin-bottom:0.65rem;">
                  <strong style="color:var(--primary); font-size:0.82rem;">${escapeHtml(m.courseCode)}</strong>
                  ${catBadge(m.category)}
                </div>
                <h4 style="font-size:0.96rem; font-weight:700; margin-bottom:0.4rem; line-height:1.35;">${escapeHtml(m.title)}</h4>
                <p style="font-size:0.82rem; color:var(--text-muted); line-height:1.5; margin-bottom:0.65rem;">${escapeHtml(m.description || m.courseTitle)}</p>
                ${m.fileName ? `
                  <div style="display:inline-flex; align-items:center; gap:6px; padding:4px 9px; background:var(--bg-subtle); border:1px solid var(--border-color); border-radius:var(--radius-sm); font-size:0.74rem; color:var(--text-secondary);">
                    <span class="badge badge-student" style="font-size:0.65rem; padding:1px 5px;">${escapeHtml(ext)}</span>
                    <span style="max-width:170px; overflow:hidden; text-overflow:ellipsis; white-space:nowrap;" title="${escapeHtml(m.fileName)}">${escapeHtml(m.fileName)}</span>
                    ${sizeStr ? `<span style="color:var(--text-light);">(${sizeStr})</span>` : ''}
                  </div>
                ` : ''}
              </div>
              <div style="border-top:1px solid var(--border-subtle); padding-top:0.8rem; display:flex; justify-content:space-between; align-items:center; gap:6px; flex-wrap:wrap;">
                <span style="font-size:0.74rem; color:var(--text-light);">👨‍🏫 ${escapeHtml(m.uploadedBy)}</span>
                <div style="display:flex; gap:6px;">
                  <button type="button" class="btn btn-outline btn-sm" onclick="openMaterialPreviewModal('${m.id}')">👁️ Xem</button>
                  <a href="${escapeHtml(downloadUrl)}" ${m.isLocalFile ? 'download' : 'target="_blank"'} class="btn btn-primary btn-sm">⬇️ Tải xuống</a>
                  ${canManage ? `<button class="btn btn-outline-danger btn-sm" onclick="deleteMaterial('${m.id}')">Xóa</button>` : ''}
                </div>
              </div>
            </div>
          `;
          }).join('') || '<div style="grid-column:1/-1; text-align:center; padding:2rem; color:var(--text-muted);">Chưa có tài liệu nào trong danh mục này.</div>'}
        </div>
      </div>
    `;
  } catch (err) {
    container.innerHTML = `<div class="card" style="color:var(--danger);">Lỗi tải tài liệu: ${escapeHtml(err.message)}</div>`;
  }
}

let currentPreviewCodeText = '';

async function openMaterialPreviewModal(id) {
  const m = (window.cachedMaterials || []).find(x => x.id === id);
  if (!m) return;

  const titleEl = document.getElementById('mpTitle');
  const metaEl = document.getElementById('mpMeta');
  const bodyEl = document.getElementById('mpBody');
  const copyBtn = document.getElementById('mpCopyBtn');
  const dlLink = document.getElementById('mpDownloadLink');

  const ext = m.fileName && m.fileName.includes('.') ? m.fileName.split('.').pop().toLowerCase() : '';
  const sizeStr = m.fileSizeBytes
    ? (m.fileSizeBytes >= 1048576 ? (m.fileSizeBytes / 1048576).toFixed(2) + ' MB' : Math.max(1, Math.round(m.fileSizeBytes / 1024)) + ' KB')
    : '';
  const viewUrl = m.isLocalFile ? `/api/materials/${m.id}/view` : m.fileUrl;
  const downloadUrl = m.isLocalFile ? `/api/materials/${m.id}/download` : m.fileUrl;

  titleEl.textContent = m.title;
  metaEl.textContent = `${m.courseCode} • ${m.fileName || 'Tài liệu'} ${sizeStr ? '(' + sizeStr + ')' : ''} • Đăng bởi ${m.uploadedBy}`;
  dlLink.href = downloadUrl;
  const fsLink = document.getElementById('mpFullscreenLink');
  if (fsLink) fsLink.href = viewUrl;
  copyBtn.classList.add('hidden');
  currentPreviewCodeText = '';

  openModal('materialPreviewModal');

  const codeExts = ['sql', 'cs', 'txt', 'md', 'json', 'js', 'css', 'xml', 'py', 'java', 'cpp', 'c'];
  const imgExts = ['png', 'jpg', 'jpeg', 'gif', 'webp'];

  if (codeExts.includes(ext)) {
    bodyEl.innerHTML = '<div style="padding:2rem; text-align:center; color:var(--text-muted);">Đang tải nội dung mã nguồn...</div>';
    try {
      const res = await fetch(viewUrl);
      const text = await res.text();
      currentPreviewCodeText = text;
      copyBtn.classList.remove('hidden');

      const lines = text.replace(/\r\n/g, '\n').split('\n');
      const codeHtml = lines.map((line, i) => `
        <div style="display:flex; line-height:1.6;">
          <span style="user-select:none; width:44px; text-align:right; padding-right:14px; color:var(--text-muted); flex-shrink:0; border-right:1px solid #1e293b; margin-right:14px;">${i + 1}</span>
          <span style="white-space:pre; color:#e2e8f0;">${escapeHtml(line) || ' '}</span>
        </div>
      `).join('');

      bodyEl.innerHTML = `
        <div style="background:#0f172a; padding:1.25rem 1rem; font-family:'Cascadia Code','Fira Code',Consolas,monospace; font-size:0.84rem; overflow-x:auto; min-height:360px;">
          ${codeHtml}
        </div>
      `;
    } catch (err) {
      bodyEl.innerHTML = `<div style="padding:2rem; color:var(--danger);">Không thể đọc tệp: ${escapeHtml(err.message)}</div>`;
    }
  } else if (ext === 'html' || ext === 'htm' || ext === 'pdf') {
    bodyEl.innerHTML = `<iframe src="${escapeHtml(viewUrl)}" style="width:100%; height:72vh; border:none; background:#ffffff; display:block;"></iframe>`;
  } else if (imgExts.includes(ext)) {
    bodyEl.innerHTML = `<div style="padding:1.5rem; text-align:center;"><img src="${escapeHtml(viewUrl)}" alt="${escapeHtml(m.title)}" style="max-width:100%; max-height:68vh; border-radius:8px; box-shadow:var(--shadow-md);"></div>`;
  } else {
    bodyEl.innerHTML = `
      <div style="padding:3rem 2rem; text-align:center;">
        <div style="font-size:3rem; margin-bottom:0.75rem;">📄</div>
        <h4 style="font-size:1.05rem; font-weight:700; margin-bottom:0.4rem;">${escapeHtml(m.fileName || m.title)}</h4>
        <p style="font-size:0.86rem; color:var(--text-muted); max-width:460px; margin:0 auto 1.25rem;">
          Định dạng tệp <strong>.${escapeHtml(ext.toUpperCase())}</strong> không hỗ trợ xem trực tiếp trên trình duyệt. Vui lòng tải xuống để mở bằng ứng dụng chuyên dụng (Word / PowerPoint / Excel).
        </p>
        <a href="${escapeHtml(downloadUrl)}" download class="btn btn-primary">⬇️ Tải xuống tệp gốc (${sizeStr || 'File'})</a>
      </div>
    `;
  }
}

function copyPreviewCode() {
  if (!currentPreviewCodeText) return;
  navigator.clipboard.writeText(currentPreviewCodeText);
  showToast('Đã sao chép toàn bộ nội dung mã nguồn vào Clipboard!', 'success');
}

function openCreateMaterialModal() {
  const sel = document.getElementById('matCourseId');
  if (sel) {
    sel.innerHTML = cachedCourses.map(c => `<option value="${c.id}">${escapeHtml(c.courseCode)} - ${escapeHtml(c.title)}</option>`).join('');
  }
  const fileInput = document.getElementById('matFile');
  if (fileInput) fileInput.value = '';
  openModal('createMaterialModal');
}

async function handleCreateMaterial(e) {
  e.preventDefault();
  const fileInput = document.getElementById('matFile');
  if (!fileInput || !fileInput.files || fileInput.files.length === 0) {
    showToast('Vui lòng chọn một tệp tài liệu từ máy tính.', 'error');
    return;
  }

  const formData = new FormData();
  formData.append('courseId', document.getElementById('matCourseId').value);
  formData.append('category', document.getElementById('matCategory').value);
  formData.append('title', document.getElementById('matTitle').value.trim());
  formData.append('description', document.getElementById('matDesc').value.trim());
  formData.append('file', fileInput.files[0]);

  try {
    const res = await fetch('/api/materials/upload', {
      method: 'POST',
      headers: { 'Authorization': `Bearer ${currentToken}` },
      body: formData
    });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      closeModal('createMaterialModal');
      document.getElementById('createMaterialForm').reset();
      renderMaterialsView();
    } else showToast(json.message || 'Lỗi tải lên tệp', 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

async function deleteMaterial(id) {
  if (!confirm('Xác nhận xóa tài liệu này?')) return;
  try {
    const res = await fetch(`/api/materials/${id}`, { method: 'DELETE', headers: authHeader() });
    const json = await res.json();
    if (json.success) {
      showToast('Đã xóa tài liệu.', 'success');
      renderMaterialsView();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}

// --- VIEW 22: ĐIỂM RÈN LUYỆN & HOẠT ĐỘNG NGOẠI KHÓA ---
async function renderConductView() {
  const container = document.getElementById('pageConduct');
  container.innerHTML = '<div class="card" style="text-align:center; padding:2rem; color:var(--text-muted);">Đang tải bảng điểm rèn luyện...</div>';

  try {
    const res = await fetch('/api/conduct');
    const json = await res.json();
    const list = (json.success && json.data) ? json.data : [];
    const role = currentUser ? currentUser.role : 'Student';

    const avgScore = list.length > 0 ? Math.round(list.reduce((a, b) => a + b.score, 0) / list.length) : 0;
    const latest = list[0];

    container.innerHTML = `
      <div class="stats-grid">
        <div class="stat-card">
          <div class="stat-icon-wrapper stat-icon-emerald">⭐</div>
          <div>
            <div class="stat-value tabular-nums">${avgScore} / 100</div>
            <div class="stat-label">Điểm rèn luyện trung bình</div>
          </div>
        </div>
        <div class="stat-card">
          <div class="stat-icon-wrapper stat-icon-purple">🏅</div>
          <div>
            <div class="stat-value">${latest ? escapeHtml(latest.rank) : '-'}</div>
            <div class="stat-label">Xếp loại kỳ gần nhất</div>
          </div>
        </div>
        <div class="stat-card">
          <div class="stat-icon-wrapper stat-icon-blue">📋</div>
          <div>
            <div class="stat-value">${list.length}</div>
            <div class="stat-label">Số kỳ đã đánh giá</div>
          </div>
        </div>
      </div>

      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">⭐ Kết Quả Đánh Giá Điểm Rèn Luyện Sinh Viên</div>
            <div class="card-subtitle">Thang điểm 100 • Xuất sắc (≥90) • Tốt (≥80) • Khá (≥65) • Trung bình (≥50)</div>
          </div>
          ${role === 'Admin' ? `<button class="btn btn-primary btn-sm" onclick="openUpsertConductModal()">+ Cập Nhật Điểm Rèn Luyện</button>` : ''}
        </div>

        <div style="display:flex; flex-direction:column; gap:1rem;">
          ${list.map(c => {
            const rankBadge = c.score >= 90 ? 'badge-graduated' : c.score >= 80 ? 'badge-active' : c.score >= 65 ? 'badge-student' : 'badge-suspended';
            return `
              <div style="padding:1.15rem; border:1px solid var(--border-color); border-radius:var(--radius-md); background:var(--bg-subtle);">
                <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:8px; margin-bottom:0.65rem;">
                  <div>
                    <span class="badge badge-default">${escapeHtml(c.semester)}</span>
                    ${role === 'Admin' ? `<strong style="margin-left:8px;">${escapeHtml(c.studentName)} (${escapeHtml(c.studentCode)})</strong>` : ''}
                  </div>
                  <div style="display:flex; align-items:center; gap:10px;">
                    <strong class="tabular-nums" style="font-size:1.15rem; color:var(--primary);">${c.score}/100</strong>
                    <span class="badge ${rankBadge}">${escapeHtml(c.rank)}</span>
                  </div>
                </div>
                <div class="bar-track" style="margin-bottom:0.65rem;">
                  <div class="bar-fill" style="width:${c.score}%;"></div>
                </div>
                <div style="font-size:0.83rem; color:var(--text-secondary); line-height:1.5;">
                  ${escapeHtml(c.activitiesSummary || 'Chấp hành tốt nội quy nhà trường.')}
                </div>
                <div style="font-size:0.74rem; color:var(--text-light); margin-top:6px;">
                  Đơn vị đánh giá: ${escapeHtml(c.updatedBy)}
                </div>
              </div>
            `;
          }).join('') || '<div style="text-align:center; padding:2rem; color:var(--text-muted);">Chưa có dữ liệu điểm rèn luyện.</div>'}
        </div>
      </div>
    `;
  } catch (err) {
    container.innerHTML = `<div class="card" style="color:var(--danger);">Lỗi tải điểm rèn luyện: ${escapeHtml(err.message)}</div>`;
  }
}

function openUpsertConductModal() {
  const sel = document.getElementById('cdStudentId');
  if (sel) {
    const students = cachedUsers.filter(u => u.role === 'Student');
    sel.innerHTML = students.map(s => `<option value="${s.id}">${escapeHtml(s.studentCode || '')} - ${escapeHtml(s.fullName)}</option>`).join('');
  }
  openModal('upsertConductModal');
}

async function handleUpsertConduct(e) {
  e.preventDefault();
  const dto = {
    studentId: document.getElementById('cdStudentId').value,
    semester: document.getElementById('cdSemester').value.trim(),
    score: parseInt(document.getElementById('cdScore').value, 10),
    activitiesSummary: document.getElementById('cdSummary').value.trim()
  };
  try {
    const res = await fetch('/api/conduct', { method: 'POST', headers: authHeader(), body: JSON.stringify(dto) });
    const json = await res.json();
    if (json.success) {
      showToast(json.message, 'success');
      closeModal('upsertConductModal');
      document.getElementById('upsertConductForm').reset();
      renderConductView();
    } else showToast(json.message, 'error');
  } catch (err) { showToast(err.message, 'error'); }
}


// =========================================================================
// 10. AI CAMPUS ASSISTANT WIDGET (CONTEXT-AWARE LIVE ASSISTANT)
// =========================================================================
let aiChatInitialized = false;

function toggleAiAssistant() {
  const panel = document.getElementById('aiChatPanel');
  if (!panel) return;
  const isHidden = panel.classList.toggle('hidden');
  if (!isHidden) {
    if (!aiChatInitialized) {
      aiChatInitialized = true;
      sendAiQuery('xin chào');
    }
    const input = document.getElementById('aiChatInput');
    if (input) setTimeout(() => input.focus(), 100);
  }
}

function formatAiMarkdown(text) {
  return escapeHtml(text).replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>');
}

function appendAiMessage(text, isUser, suggestedRoute = null, suggestedLabel = null) {
  const box = document.getElementById('aiChatMessages');
  if (!box) return;
  const div = document.createElement('div');
  div.className = `ai-msg ${isUser ? 'ai-msg-user' : 'ai-msg-bot'}`;
  div.innerHTML = isUser ? escapeHtml(text) : formatAiMarkdown(text);

  if (!isUser && suggestedRoute && suggestedLabel) {
    const btnWrap = document.createElement('div');
    btnWrap.style.marginTop = '8px';
    btnWrap.innerHTML = `<button class="btn btn-primary btn-sm" style="font-size:0.75rem; padding:4px 10px;" onclick="navigate('${suggestedRoute}'); toggleAiAssistant();">${escapeHtml(suggestedLabel)} →</button>`;
    div.appendChild(btnWrap);
  }

  box.appendChild(div);
  box.scrollTop = box.scrollHeight;
}

function renderAiChips(chips) {
  const wrap = document.getElementById('aiChatChips');
  if (!wrap || !Array.isArray(chips)) return;
  wrap.innerHTML = chips.slice(0, 4).map(c =>
    `<button type="button" class="ai-chip" onclick="sendAiQuery('${escapeHtml(c)}')">${escapeHtml(c)}</button>`
  ).join('');
}

async function sendAiQuery(message) {
  const q = (message || '').trim();
  if (!q) return;

  if (q.toLowerCase() !== 'xin chào') {
    appendAiMessage(q, true);
  }

  try {
    const res = await fetch('/api/assistant/ask', {
      method: 'POST',
      headers: authHeader(),
      body: JSON.stringify({ message: q })
    });
    const json = await res.json();
    if (json.success && json.data) {
      appendAiMessage(json.data.reply, false, json.data.suggestedRoute, json.data.suggestedActionLabel);
      renderAiChips(json.data.quickSuggestions || []);
    } else {
      appendAiMessage('Xin lỗi, tôi gặp trục trặc nhỏ khi tra cứu dữ liệu.', false);
    }
  } catch (err) {
    appendAiMessage('Không thể kết nối tới máy chủ trợ lý AI.', false);
  }
}

function handleAiChatSubmit(e) {
  e.preventDefault();
  const input = document.getElementById('aiChatInput');
  if (!input) return;
  const val = input.value.trim();
  if (!val) return;
  input.value = '';
  sendAiQuery(val);
}

// =========================================================================
// 11. INTERACTIVE GPA & GRADUATION SIMULATOR (/gpa-simulator)
// =========================================================================
let simCourses = [];
let simTargetGpa = 3.60;

function renderGpaSimulatorView() {
  const container = document.getElementById('pageGpaSimulator');
  if (!container) return;

  if (simCourses.length === 0) {
    const myEnr = cachedEnrollments.filter(e => e.studentId === currentUser.id);
    if (myEnr.length > 0) {
      simCourses = myEnr.map(e => ({
        id: e.id,
        code: e.courseCode,
        title: e.courseTitle,
        credits: 3,
        att: e.attendanceScore ?? 9.0,
        lab: e.assignmentScore ?? 8.0,
        exam: e.finalExamScore ?? 7.5,
        locked: e.status === 'Completed'
      }));
    } else {
      simCourses = [
        { id: 's1', code: 'PROG101', title: 'Programming Fundamentals with C#', credits: 3, att: 10, lab: 9, exam: 8.5, locked: true },
        { id: 's2', code: 'APDP101', title: 'Advanced Programming & Design Patterns', credits: 4, att: 9, lab: 8.5, exam: 8, locked: false },
        { id: 's3', code: 'DB101', title: 'Database Systems & Design', credits: 3, att: 9, lab: 7.5, exam: 7.5, locked: false }
      ];
    }
  }

  container.innerHTML = `
    <div style="display:grid; grid-template-columns: 1fr 1.65fr; gap:1.5rem; align-items:start;">
      <!-- Left: Live Animated SVG GPA Gauge & Target Planner -->
      <div class="card gpa-gauge-card" style="position:sticky; top:88px;">
        <div style="font-weight:800; font-size:1.05rem; margin-bottom:0.25rem;">🎯 GPA Dự Kiến (Hệ 4.0)</div>
        <div style="font-size:0.8rem; color:var(--text-muted); margin-bottom:1.1rem;">Kéo thanh trượt điểm để mô phỏng tức thì</div>

        <div style="position:relative; width:190px; height:190px; display:flex; align-items:center; justify-content:center;">
          <svg class="gpa-ring-svg" viewBox="0 0 180 180">
            <circle class="gpa-ring-bg" cx="90" cy="90" r="76"></circle>
            <circle class="gpa-ring-progress" id="simGpaCircle" cx="90" cy="90" r="76" stroke-dasharray="477.52" stroke-dashoffset="477.52" stroke="#2563eb"></circle>
          </svg>
          <div style="position:absolute; text-align:center;">
            <div id="simGpaValue" class="tabular-nums" style="font-size:2.35rem; font-weight:800; line-height:1;">0.00</div>
            <div style="font-size:0.75rem; color:var(--text-muted); margin-top:4px;">/ 4.00</div>
          </div>
        </div>

        <div id="simHonorBadge" style="margin-top:1rem;"></div>
        <div id="simStatsSummary" style="margin-top:0.85rem; font-size:0.82rem; color:var(--text-muted);"></div>

        <div style="width:100%; border-top:1px solid var(--border-color); margin-top:1.25rem; padding-top:1.15rem; text-align:left;">
          <label style="font-size:0.8rem; font-weight:700; display:block; margin-bottom:6px;">🏆 Mục tiêu bằng tốt nghiệp:</label>
          <select id="simTargetSelect" class="form-control" onchange="simTargetGpa=parseFloat(this.value); recalcGpaSimulator();">
            <option value="3.60" ${simTargetGpa === 3.60 ? 'selected' : ''}>Bằng Xuất sắc (GPA ≥ 3.60)</option>
            <option value="3.20" ${simTargetGpa === 3.20 ? 'selected' : ''}>Bằng Giỏi (GPA ≥ 3.20)</option>
            <option value="2.50" ${simTargetGpa === 2.50 ? 'selected' : ''}>Bằng Khá (GPA ≥ 2.50)</option>
          </select>
          <div id="simTargetAdvice" style="margin-top:0.75rem; padding:0.75rem; border-radius:var(--radius-md); background:var(--bg-subtle); border:1px solid var(--border-color); font-size:0.8rem; line-height:1.5;"></div>
        </div>
      </div>

      <!-- Right: Interactive Sliders per Course -->
      <div class="card">
        <div class="card-header">
          <div>
            <div class="card-title">🎛️ Bảng Kéo Điểm Giả Lập Từng Học Phần</div>
            <div class="card-subtitle">Chuyên cần (10%) + Lab/Assignment (40%) + Thi cuối kỳ (50%)</div>
          </div>
          <div style="display:flex; gap:8px;">
            <button class="btn btn-outline btn-sm" onclick="simCourses=[]; renderGpaSimulatorView();">↺ Đặt lại</button>
            <button class="btn btn-primary btn-sm" onclick="addSimHypotheticalCourse()">+ Thêm Môn Kỳ Tới</button>
          </div>
        </div>

        <div id="simCoursesList"></div>
      </div>
    </div>
  `;

  renderSimCoursesList();
  recalcGpaSimulator();
}

function renderSimCoursesList() {
  const listEl = document.getElementById('simCoursesList');
  if (!listEl) return;

  listEl.innerHTML = simCourses.map((c, idx) => {
    const total = (c.att * 0.1 + c.lab * 0.4 + c.exam * 0.5);
    const letter = total >= 8.0 ? 'Distinction' : total >= 6.5 ? 'Merit' : total >= 4.0 ? 'Pass' : 'Fail';
    const badgeCls = letter === 'Distinction' ? 'badge-student' : letter === 'Merit' ? 'badge-active' : letter === 'Pass' ? 'badge-default' : 'badge-droppedout';

    return `
      <div class="sim-course-card">
        <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:0.75rem; flex-wrap:wrap; gap:8px;">
          <div>
            <strong style="color:var(--primary);">${escapeHtml(c.code)}</strong> – <strong>${escapeHtml(c.title)}</strong>
            <span class="badge badge-default" style="margin-left:6px;">${c.credits} TC</span>
          </div>
          <div style="display:flex; align-items:center; gap:8px;">
            <strong id="simTotal_${idx}" class="tabular-nums" style="font-size:1.05rem;">${total.toFixed(2)}</strong>
            <span id="simBadge_${idx}" class="badge ${badgeCls}">${letter}</span>
            ${!c.locked ? `<button class="btn btn-outline-danger btn-sm" style="padding:2px 7px;" onclick="removeSimCourse(${idx})">✕</button>` : '<span style="font-size:0.72rem; color:var(--text-light);">Đã hoàn thành</span>'}
          </div>
        </div>

        <div style="display:grid; grid-template-columns: repeat(3, 1fr); gap:1rem;">
          <div>
            <div style="display:flex; justify-content:space-between; font-size:0.76rem; margin-bottom:4px;">
              <span>Chuyên cần (10%)</span>
              <strong id="simAttVal_${idx}" class="tabular-nums">${c.att.toFixed(1)}</strong>
            </div>
            <input type="range" class="gpa-slider" min="0" max="10" step="0.5" value="${c.att}" oninput="updateGpaSimSlider(${idx}, 'att', this.value)">
          </div>
          <div>
            <div style="display:flex; justify-content:space-between; font-size:0.76rem; margin-bottom:4px;">
              <span>Lab / Assign (40%)</span>
              <strong id="simLabVal_${idx}" class="tabular-nums">${c.lab.toFixed(1)}</strong>
            </div>
            <input type="range" class="gpa-slider" min="0" max="10" step="0.5" value="${c.lab}" oninput="updateGpaSimSlider(${idx}, 'lab', this.value)">
          </div>
          <div>
            <div style="display:flex; justify-content:space-between; font-size:0.76rem; margin-bottom:4px;">
              <span>Thi cuối kỳ (50%)</span>
              <strong id="simExamVal_${idx}" class="tabular-nums">${c.exam.toFixed(1)}</strong>
            </div>
            <input type="range" class="gpa-slider" min="0" max="10" step="0.5" value="${c.exam}" oninput="updateGpaSimSlider(${idx}, 'exam', this.value)">
          </div>
        </div>
      </div>
    `;
  }).join('');
}

function updateGpaSimSlider(idx, field, val) {
  const num = parseFloat(val);
  simCourses[idx][field] = num;

  const valEl = document.getElementById(field === 'att' ? `simAttVal_${idx}` : field === 'lab' ? `simLabVal_${idx}` : `simExamVal_${idx}`);
  if (valEl) valEl.textContent = num.toFixed(1);

  const c = simCourses[idx];
  const total = c.att * 0.1 + c.lab * 0.4 + c.exam * 0.5;
  const letter = total >= 8.0 ? 'Distinction' : total >= 6.5 ? 'Merit' : total >= 4.0 ? 'Pass' : 'Fail';
  const badgeCls = letter === 'Distinction' ? 'badge-student' : letter === 'Merit' ? 'badge-active' : letter === 'Pass' ? 'badge-default' : 'badge-droppedout';

  const tEl = document.getElementById(`simTotal_${idx}`);
  const bEl = document.getElementById(`simBadge_${idx}`);
  if (tEl) tEl.textContent = total.toFixed(2);
  if (bEl) { bEl.textContent = letter; bEl.className = `badge ${badgeCls}`; }

  recalcGpaSimulator();
}

function addSimHypotheticalCourse() {
  const n = simCourses.length + 1;
  simCourses.push({
    id: 'hyp_' + Date.now(),
    code: 'SE' + (200 + n),
    title: 'Môn tự chọn / Học phần kỳ tới #' + n,
    credits: 3,
    att: 9.0,
    lab: 8.5,
    exam: 8.5,
    locked: false
  });
  renderSimCoursesList();
  recalcGpaSimulator();
}

function removeSimCourse(idx) {
  simCourses.splice(idx, 1);
  renderSimCoursesList();
  recalcGpaSimulator();
}

function recalcGpaSimulator() {
  if (simCourses.length === 0) return;
  let totalCredits = 0;
  let weightedSum10 = 0;

  simCourses.forEach(c => {
    const score10 = c.att * 0.1 + c.lab * 0.4 + c.exam * 0.5;
    weightedSum10 += score10 * c.credits;
    totalCredits += c.credits;
  });

  const avg10 = totalCredits > 0 ? (weightedSum10 / totalCredits) : 0;
  const gpa4 = (avg10 / 10.0) * 4.0;

  const valEl = document.getElementById('simGpaValue');
  const circle = document.getElementById('simGpaCircle');
  const badgeEl = document.getElementById('simHonorBadge');
  const sumEl = document.getElementById('simStatsSummary');
  const adviceEl = document.getElementById('simTargetAdvice');

  if (valEl) valEl.textContent = gpa4.toFixed(2);

  // SVG Ring update (circumference = 2 * PI * 76 ≈ 477.52)
  if (circle) {
    const circ = 477.52;
    const offset = circ * (1 - Math.min(1, gpa4 / 4.0));
    circle.style.strokeDashoffset = offset.toFixed(1);
    circle.style.stroke = gpa4 >= 3.6 ? '#10b981' : gpa4 >= 3.2 ? '#2563eb' : gpa4 >= 2.5 ? '#f59e0b' : '#ef4444';
  }

  let honor = 'Yếu / Cảnh báo học vụ';
  let honorCls = 'badge-droppedout';
  if (gpa4 >= 3.6) { honor = '🏆 Tốt nghiệp Loại XUẤT SẮC'; honorCls = 'badge-graduated'; }
  else if (gpa4 >= 3.2) { honor = '🌟 Tốt nghiệp Loại GIỎI'; honorCls = 'badge-active'; }
  else if (gpa4 >= 2.5) { honor = '👍 Tốt nghiệp Loại KHÁ'; honorCls = 'badge-student'; }
  else if (gpa4 >= 2.0) { honor = '✓ Tốt nghiệp Loại TRUNG BÌNH'; honorCls = 'badge-suspended'; }

  if (badgeEl) badgeEl.innerHTML = `<span class="badge ${honorCls}" style="font-size:0.82rem; padding:6px 14px;">${honor}</span>`;
  if (sumEl) sumEl.innerHTML = `Điểm TB hệ 10: <strong>${avg10.toFixed(2)}</strong> • Tổng tín chỉ mô phỏng: <strong>${totalCredits} TC</strong>`;

  if (adviceEl) {
    if (gpa4 >= simTargetGpa) {
      adviceEl.innerHTML = `✅ <strong style="color:var(--success);">Chúc mừng!</strong> Với mức điểm hiện tại, bạn đã <strong>vượt mục tiêu GPA ${simTargetGpa.toFixed(2)}</strong> (+${(gpa4 - simTargetGpa).toFixed(2)} điểm). Hãy giữ vững phong độ!`;
    } else {
      // Calculate required average on 12 upcoming credits (4 courses)
      const futureCredits = 12;
      const neededTotalGpaPoints = simTargetGpa * (totalCredits + futureCredits) - gpa4 * totalCredits;
      const neededGpa4 = neededTotalGpaPoints / futureCredits;
      const needed10 = (neededGpa4 / 4.0) * 10.0;
      if (needed10 > 10.0) {
        adviceEl.innerHTML = `⚠️ Mục tiêu GPA <strong>${simTargetGpa.toFixed(2)}</strong> cần cải thiện thêm điểm các môn hiện tại hoặc học cải thiện (điểm cần thiết vượt quá 10.0/10 ở 4 môn tới).`;
      } else {
        adviceEl.innerHTML = `💡 Để đạt mục tiêu <strong>GPA ${simTargetGpa.toFixed(2)}</strong>, trong <strong>4 môn học tiếp theo (12 TC)</strong> bạn cần đạt trung bình tối thiểu <strong style="color:var(--primary);">${needed10.toFixed(2)} / 10</strong> (${neededGpa4.toFixed(2)}/4.0).`;
      }
    }
  }
}
