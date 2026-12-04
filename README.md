# Game Back-End Exam API (GAM106) – Đề thi thử 1

ASP.NET Core Web API (.NET 10) + Entity Framework Core 10 + MySQL 8.0, JWT Bearer Authentication, Swagger UI có nút **Authorize**.

## 1. Công nghệ sử dụng

| Thành phần | Lựa chọn |
|---|---|
| Runtime | .NET 10 (SDK 10.0.403) |
| Database | MySQL 8.0.46 (`localhost:3306`, user `root`, database `GameBackEndExam`) |
| ORM | EF Core 10 + Migrations (`MySql.EntityFrameworkCore` 10.0.12) |
| Auth | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.15) |
| Hash mật khẩu | BCrypt.Net-Next |
| API docs | Swashbuckle.AspNetCore 6.9.0 (Swagger UI) |

> Provider MySQL của Oracle (`UseMySQL`) trả `DateTime` cho cột `DATE`; `AppDbContext` dùng value converter `DateOnly ↔ DateTime` để giữ `DateOnly` ở tầng entity và API vẫn trả `"yyyy-MM-dd"`.

## 2. Cấu trúc thư mục

```
GameBackEndExam/
├─ Controllers/           AuthController, TeacherController, StudentController
├─ Data/                  AppDbContext (Fluent API + ràng buộc) + DbSeeder
├─ Dtos/                  Request/Response DTO (không chứa PasswordHash)
├─ Middleware/            ExceptionHandlingMiddleware (JSON lỗi 500)
├─ Migrations/            InitialMySql
├─ Models/                Teacher, Class, Student
├─ Services/              JwtTokenService, TokenBlacklistService
├─ Program.cs             DI, JWT, Swagger, startup migrate + seed
├─ appsettings.json       Connection string, JWT config
├─ .gitignore
└─ README.md
```

## 3. Chạy dự án

### Yêu cầu
- .NET SDK 10
- MySQL 8.0 đang chạy ở `localhost:3306`, user `root` / password `<YOUR_MYSQL_PASSWORD>`

Tạo database (chạy một lần):

```sql
CREATE DATABASE IF NOT EXISTS GameBackEndExam
  CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
```

### Cấu hình DB

`appsettings.json` chỉ chứa placeholder, **không** chứa mật khẩu thật:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Port=3306;Database=GameBackEndExam;User=root;Password=YOUR_MYSQL_PASSWORD;CharSet=utf8mb4;"
}
```

Điền cấu hình thật ở local bằng **một trong hai cách** (file/mục này không bao giờ commit):

Cách 1 – `appsettings.Development.json` (đã nằm trong `.gitignore`):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=3306;Database=GameBackEndExam;User=root;Password=<YOUR_MYSQL_PASSWORD>;CharSet=utf8mb4;"
  },
  "Jwt": { "Key": "<YOUR_JWT_SECRET_KEY>" }
}
```

Cách 2 – `dotnet user-secrets`:

```powershell
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=GameBackEndExam;User=root;Password=<YOUR_MYSQL_PASSWORD>;CharSet=utf8mb4;"
dotnet user-secrets set "Jwt:Key" "<YOUR_JWT_SECRET_KEY>"
```

Chuỗi kết nối CLI tương đương (nhập mật khẩu khi được hỏi):

```powershell
mysql -h 127.0.0.1 -P 3306 -u root -p --default-character-set=utf8mb4 GameBackEndExam
```

### Chạy

```powershell
cd C:\backend\GameBackEndExam
dotnet restore
dotnet run
```

- API: `http://localhost:5013`
- Swagger UI: `http://localhost:5013/swagger`

Khi khởi động, ứng dụng **tự động** `db.Database.MigrateAsync()` và seed dữ liệu nếu 3 bảng đang rỗng.

### Migration thủ công (tuỳ chọn)

```powershell
dotnet tool install --global dotnet-ef   # nếu chưa có
dotnet ef migrations add InitialMySql -o Migrations
dotnet ef database update
```

Reset DB về trạng thái sạch:

```powershell
mysql -h 127.0.0.1 -P 3306 -u root -p -e "DROP DATABASE IF EXISTS GameBackEndExam; CREATE DATABASE GameBackEndExam CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"
dotnet run   # tự tạo lại schema + seed
```

Kiểm tra nhanh dữ liệu seed:

```sql
USE GameBackEndExam;
SELECT COUNT(*) FROM Teachers;   -- 2
SELECT COUNT(*) FROM Classes;    -- 3
SELECT COUNT(*) FROM Students;   -- 10
SELECT COUNT(*) FROM (SELECT PasswordHash FROM Teachers UNION ALL SELECT PasswordHash FROM Students) x
WHERE PasswordHash NOT LIKE '$2%';   -- 0 (không có mật khẩu plaintext)
```

## 4. Tài khoản mẫu (mật khẩu chung: `Abc@123`)

| Vai trò | Username (MSGV/MSSV) | Họ tên | Lớp |
|---|---|---|---|
| Teacher | `GV001` | Nguyễn Văn An | phụ trách IT01, IT02 |
| Teacher | `GV002` | Trần Thị Bình | phụ trách IT03 |
| Student | `SV001` … `SV004` | … | IT01 |
| Student | `SV005` … `SV007` | … | IT02 |
| Student | `SV008` … `SV010` | … | IT03 |

Mật khẩu lưu dạng BCrypt hash (`$2a$...`), không có plain text trong DB.

## 5. Test trên Swagger

1. Mở `http://localhost:5013/swagger`.
2. Gọi `POST /api/auth/login`:

```json
{ "Username": "GV001", "Password": "Abc@123" }
```

3. Copy `Token` trong response.
4. Bấm nút **Authorize** (ổ khóa) → dán token (không cần chữ `Bearer`) → **Authorize** → **Close**.
5. Gọi các API còn lại; Swagger tự gắn header `Authorization: Bearer <token>`.

> Swagger bật ở **mọi môi trường** (Development lẫn Production).

## 6. Danh sách API

### Auth (dùng chung)
| Method | Route | Quyền | Mô tả |
|---|---|---|---|
| POST | `/api/auth/login` | Anonymous | Đăng nhập bằng MSGV hoặc MSSV, trả JWT (claim: UserId, Code, Role) |
| GET | `/api/auth/profile` (alias `/api/users/me`) | Đã đăng nhập | Thông tin cá nhân, không trả `PasswordHash` |
| PUT | `/api/auth/change-password` | Đã đăng nhập | Kiểm tra `CurrentPassword` rồi lưu hash mới |
| POST | `/api/auth/logout` | Đã đăng nhập | Thu hồi token hiện tại qua blacklist (MemoryCache) |

### Teacher (`Role = Teacher`)
| Method | Route | Mô tả |
|---|---|---|
| GET | `/api/teacher/classes` | Lớp của chính giảng viên |
| POST | `/api/teacher/classes` | Tạo lớp, tự gán TeacherId; trùng ClassCode → 409 |
| PUT | `/api/teacher/classes/{classId}` | Sửa ClassName; lớp người khác → 403 |
| DELETE | `/api/teacher/classes/{classId}` | Chỉ xóa khi lớp rỗng, còn sinh viên → 400 |
| GET | `/api/teacher/classes/{classId}/students?search=...` | Danh sách SV + tìm gần đúng MSSV/FullName |
| POST | `/api/teacher/classes/{classId}/students` | Thêm SV, mật khẩu `Abc@123`; trùng MSSV → 409 |
| PUT | `/api/teacher/students/{studentId}` | Sửa FullName/DateOfBirth/Email, bỏ qua MSSV |
| PUT | `/api/teacher/students/{studentId}/transfer` | Chuyển sang lớp khác **của chính GV** |
| DELETE | `/api/teacher/students/{studentId}` | Xóa SV thuộc lớp mình |
| PUT | `/api/teacher/students/{studentId}/reset-password` | Reset về `Abc@123` (hash) |

### Student (`Role = Student`)
| Method | Route | Mô tả |
|---|---|---|
| GET | `/api/student/my-class` | Lớp hiện tại + MSGV/FullName/Email của GV |
| GET | `/api/student/classmates` | Bạn cùng lớp, **chỉ** `MSSV` + `FullName` |

## 7. Mã lỗi & hành vi bảo mật

| Tình huống | Kết quả |
|---|---|
| Không gửi / token sai / token đã logout | `401` JSON `{ "message": "..." }` |
| Student gọi API Teacher (hoặc ngược lại) | `403` |
| Thao tác lớp/SV của giảng viên khác | `403` |
| Id không tồn tại | `404` |
| Trùng ClassCode / MSSV | `409` |
| Xóa lớp còn sinh viên | `400` |
| `PasswordHash` trong JSON | Không bao giờ (mọi response dùng DTO) |

- JWT có `jti`; logout đưa `jti` vào `IMemoryCache` tới khi token hết hạn → token cũ bị từ chối.
- `MapInboundClaims = false`, phân quyền qua `[Authorize(Roles = "Teacher"/"Student")]`.
- Mật khẩu: BCrypt; không log, không trả về client.
- Xóa Teacher/Class bị chặn bởi FK `DeleteBehavior.Restrict`.

## 8. Ví dụ request

Thêm sinh viên:

```http
POST /api/teacher/classes/1/students
Authorization: Bearer <token>
Content-Type: application/json

{ "MSSV": "SV011", "FullName": "Nguyễn Văn Mới", "DateOfBirth": "2004-11-30", "Email": "sv011@example.edu.vn" }
```

Chuyển lớp:

```http
PUT /api/teacher/students/11/transfer
Authorization: Bearer <token>
Content-Type: application/json

{ "TargetClassId": 2 }
```

## 9. Ghi chú triển khai

- `Jwt:Key` trong `appsettings.json` chỉ là placeholder; mật khẩu DB và JWT key thật đặt ở `appsettings.Development.json` (đã gitignore) hoặc user-secrets / biến môi trường.
- Không cần Unit Test theo yêu cầu đề bài; đã kiểm thử thủ công toàn bộ endpoint trên Swagger + kịch bản tự động (47 case: 401/403/404/409/400, phân quyền, blacklist token, che PasswordHash).
