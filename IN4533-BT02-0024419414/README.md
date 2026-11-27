# IN4533-BT02-0024419414 — EduHub Mini (PostgreSQL & REST API)

- **Họ và tên:** Lê Thị Kim Xoàn
- **MSSV:** 0024419414
- **Học phần:** Lập trình Back End (IN4533) — HK1, Năm học 2026 – 2027

## 1. Cài đặt và kết nối PostgreSQL

- **Cách cài đặt:** Cài đặt trực tiếp trên máy tính Windows thông qua bộ cài tải từ trình duyệt, sử dụng công cụ đồ họa **pgAdmin 4**.
- **Cách kết nối:**
  1. Mở ứng dụng **pgAdmin 4** và mở rộng nhánh **Servers** ở cột **Object Explorer**.
  2. Chọn server cục bộ (`MyLocalServer`), nhập mật khẩu tài khoản PostgreSQL (nếu được yêu cầu) để mở kết nối.
  3. Mở rộng mục **Databases** và kết nối tới cơ sở dữ liệu `EduHub_Mini`.

[Kết nối PostgreSQL thành công](docs/images/01-connection-sql.png)

## 2. Cách chạy cơ sở dữ liệu

Chạy lần lượt các tệp trong thư mục `sql/` trên cơ sở dữ liệu `EduHub_Mini`:
1. `sql/01-schema.sql`
2. `sql/02-seed.sql`
3. `sql/03-queries.sql`

## 3. Chạy API (câu 3.2)

API được viết bằng ASP.NET Core Minimal API (.NET 8), dùng thư viện Npgsql để kết nối PostgreSQL. Cần chạy `01-schema.sql` và `02-seed.sql` trên database `EduHub_Mini` trước.

Mở PowerShell tại thư mục dự án, đặt connection string (thay `YOUR_PASSWORD` bằng mật khẩu PostgreSQL của bạn; không đưa mật khẩu thật vào Git):

```powershell
$env:ConnectionStrings__EduHub = "Host=localhost;Port=5432;Database=EduHub_Mini;Username=postgres;Password=YOUR_PASSWORD"
```

Chạy API trên cổng `5000`:

```powershell
dotnet run --project src/EduHub.Api.csproj --urls http://localhost:5000
```

Các endpoint đã triển khai:

- `GET /api/v1/courses/{courseId}/registrations` — xem đăng ký của khoá học.
- `POST /api/v1/courses/{courseId}/registrations` — tạo đăng ký.
- `PATCH /api/v1/registrations/{registrationId}/status` — xác nhận hoặc huỷ đăng ký.

Các quy tắc nghiệp vụ bổ sung:
- Không vượt quá `capacity` của khoá học khi có đăng ký đang hoạt động.
- Không tạo đăng ký trùng do ràng buộc `UNIQUE(member_id, course_id)`.
- Chỉ cho phép chuyển `pending -> confirmed`, `pending -> cancelled` hoặc `confirmed -> cancelled`.
- Lỗi REST được trả theo RFC 9457 dưới dạng `application/problem+json`.

Lệnh kiểm thử và mã trạng thái dự kiến được ghi trong [docs/requests.md](docs/requests.md).