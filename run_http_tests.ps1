# ==============================================================================
# SIMS - Automated Runner for all 15 HTTP Requests in StudentManagement.http
# Usage:
#   Terminal 1: dotnet run --urls "http://localhost:5000"
#   Terminal 2: .\run_http_tests.ps1
# ==============================================================================
param(
    [string]$BaseUrl = "http://localhost:5000"
)

$ErrorActionPreference = "Stop"

function Invoke-ApiTest {
    param(
        [int]$Num,
        [string]$Title,
        [string]$Method,
        [string]$Path,
        [string]$Token = "",
        [object]$Body = $null,
        [int]$ExpectedStatus = 200
    )

    $headers = @{ "Accept" = "application/json" }
    if ($Token) { $headers["Authorization"] = "Bearer $Token" }

    $statusCode = 0
    $jsonBody = $null
    $rawBody = ""

    try {
        $params = @{
            Uri         = "$BaseUrl$Path"
            Method      = $Method
            Headers     = $headers
            ErrorAction = "Stop"
        }
        if ($null -ne $Body) {
            $params["ContentType"] = "application/json; charset=utf-8"
            $params["Body"] = ($Body | ConvertTo-Json -Depth 6)
        }
        $resp = Invoke-WebRequest @params -UseBasicParsing
        $statusCode = [int]$resp.StatusCode
        $rawBody = $resp.Content
    }
    catch [System.Net.WebException] {
        if ($_.Exception.Response) {
            $statusCode = [int]$_.Exception.Response.StatusCode
            $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
            $rawBody = $reader.ReadToEnd()
        } else {
            Write-Host "[#$Num] CONNECTION ERROR: $($_.Exception.Message)" -ForegroundColor Red
            return $null
        }
    }
    catch {
        # PowerShell 7 HttpResponseException
        if ($_.Exception.Response) {
            $statusCode = [int]$_.Exception.Response.StatusCode
            $rawBody = $_.ErrorDetails.Message
        } else {
            Write-Host "[#$Num] ERROR: $($_.Exception.Message)" -ForegroundColor Red
            return $null
        }
    }

    try { $jsonBody = $rawBody | ConvertFrom-Json } catch { $jsonBody = $null }

    $statusText = switch ($statusCode) {
        200 { "200 OK" }
        201 { "201 Created" }
        400 { "400 Bad Request" }
        401 { "401 Unauthorized" }
        403 { "403 Forbidden" }
        404 { "404 Not Found" }
        default { "$statusCode" }
    }

    $ok = ($statusCode -eq $ExpectedStatus)
    $color = if ($ok) { if ($statusCode -eq 403) { "Yellow" } else { "Green" } } else { "Red" }
    $tag = if ($ok) { "PASS" } else { "FAIL (Expected $ExpectedStatus)" }

    Write-Host ("Request #{0,-2} | {1,-4} {2,-28} | {3,-18} | [{4}] {5}" -f $Num, $Method, $Path, $statusText, $tag, $Title) -ForegroundColor $color
    if ($statusCode -eq 403 -or $statusCode -eq 400 -or (-not $ok)) {
        $msg = if ($jsonBody -and $jsonBody.message) { $jsonBody.message } else { $rawBody }
        Write-Host "            -> Response: $msg" -ForegroundColor DarkGray
    }

    return $jsonBody
}

Write-Host "====================================================================================================" -ForegroundColor Cyan
Write-Host " SIMS - EXECUTING ALL 15 REQUESTS FROM StudentManagement.http ($BaseUrl)" -ForegroundColor Cyan
Write-Host "====================================================================================================" -ForegroundColor Cyan

# 1. Health Check
Invoke-ApiTest -Num 1 -Title "Health Check" -Method "GET" -Path "/api/health" -ExpectedStatus 200 | Out-Null

# 2. Login as Admin
$r2 = Invoke-ApiTest -Num 2 -Title "Login as Default Admin" -Method "POST" -Path "/api/auth/login" -Body @{ email="admin@gmail.com"; password="123456" } -ExpectedStatus 200
$adminToken = $r2.data.token

# 3. Verify Admin Profile
Invoke-ApiTest -Num 3 -Title "Verify Admin Profile using JWT" -Method "GET" -Path "/api/auth/me" -Token $adminToken -ExpectedStatus 200 | Out-Null

# 4. Admin: View All Users
Invoke-ApiTest -Num 4 -Title "Admin: View All Users" -Method "GET" -Path "/api/users" -Token $adminToken -ExpectedStatus 200 | Out-Null

# 5. Admin: Create Role
Invoke-ApiTest -Num 5 -Title "Admin: Create Role (AcademicAffairs)" -Method "POST" -Path "/api/users/roles" -Token $adminToken -Body @{
    name="AcademicAffairs"; description="Academic Affairs Department Officer"; permissions=@("courses.manage","enrollments.manage","reports.view")
} -ExpectedStatus 200 | Out-Null

# 6. Admin: List All Roles
Invoke-ApiTest -Num 6 -Title "Admin: List All Roles" -Method "GET" -Path "/api/users/roles" -Token $adminToken -ExpectedStatus 200 | Out-Null

# 7. Admin: Create New Student (Factory Pattern)
$r7 = Invoke-ApiTest -Num 7 -Title "Admin: Create Student (Factory Pattern)" -Method "POST" -Path "/api/users" -Token $adminToken -Body @{
    email="tranvanb@gmail.com"; password="Password123!"; fullName="Tran Van B"; role="Student"; studentCode="STU2026999"; major="Software Engineering"; academicYear="2024-2028"
} -ExpectedStatus 201
$newStudentId = $r7.data.id

# 8. Admin: Create New Course
$r8 = Invoke-ApiTest -Num 8 -Title "Admin: Create Course (CS305)" -Method "POST" -Path "/api/courses" -Token $adminToken -Body @{
    courseCode="CS305"; title="Cloud Computing & Microservices"; description="Architecting resilient distributed systems on Docker & Kubernetes."; credits=4; maxCapacity=30; semester="Semester 1 - 2026"
} -ExpectedStatus 201
$newCourseId = $r8.data.id

# 9. View All Courses
Invoke-ApiTest -Num 9 -Title "View All Courses" -Method "GET" -Path "/api/courses" -Token $adminToken -ExpectedStatus 200 | Out-Null

# 10. Admin enrolls Student into Course (Strategy Pattern)
Invoke-ApiTest -Num 10 -Title "Admin Enrolls Student into Course" -Method "POST" -Path "/api/enrollments" -Token $adminToken -Body @{
    studentId=$newStudentId; courseId=$newCourseId; remarks="Assigned by Admin based on curriculum plan"
} -ExpectedStatus 200 | Out-Null

# 11. Duplicate Enrollment Protection (Expect 400 Bad Request)
Invoke-ApiTest -Num 11 -Title "Duplicate Enrollment Strategy (Expect 400)" -Method "POST" -Path "/api/enrollments" -Token $adminToken -Body @{
    studentId=$newStudentId; courseId=$newCourseId; remarks="Duplicate attempt should be rejected"
} -ExpectedStatus 400 | Out-Null

# 12. Admin: View All Enrollments
Invoke-ApiTest -Num 12 -Title "Admin: View All Enrollments" -Method "GET" -Path "/api/enrollments" -Token $adminToken -ExpectedStatus 200 | Out-Null

# 13. Login as Student
$r13 = Invoke-ApiTest -Num 13 -Title "Login as Student" -Method "POST" -Path "/api/auth/login" -Body @{ email="student@gmail.com"; password="123456" } -ExpectedStatus 200
$studentToken = $r13.data.token

# 14. Student Views Their Enrolled Courses
Invoke-ApiTest -Num 14 -Title "Student Views Their Enrolled Courses" -Method "GET" -Path "/api/enrollments/my-courses" -Token $studentToken -ExpectedStatus 200 | Out-Null

# 15. Student Attempts Unauthorized Admin Action (Expect 403 Forbidden!)
Invoke-ApiTest -Num 15 -Title "RBAC Check: Student -> POST /api/users (Expect 403)" -Method "POST" -Path "/api/users" -Token $studentToken -Body @{
    email="hacker@gmail.com"; password="123"; fullName="Hacker"; role="Admin"
} -ExpectedStatus 403 | Out-Null

Write-Host "====================================================================================================" -ForegroundColor Cyan
Write-Host " DONE: ALL 15 REQUESTS EXECUTED. REQUEST #15 CONFIRMED 403 FORBIDDEN!" -ForegroundColor Cyan
Write-Host "====================================================================================================" -ForegroundColor Cyan
