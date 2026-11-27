# Câu 2.2 - JSON request và response mẫu

Chức năng: tạo đăng ký khoá học.

## Request

```http
POST /api/v1/courses/2/registrations
Content-Type: application/json
```

```json
{
  "memberId": 3
}
```

## Response thành công

Khi thành viên chưa đăng ký khoá học này, API tạo phiếu đăng ký mới và trả về `201 Created`.
Giá trị `id` trong ví dụ chỉ để minh hoạ; khi chạy thật, server sinh ID mới.

```http
HTTP/1.1 201 Created
Content-Type: application/json
Location: /api/v1/registrations/9
```

```json
{
  "id": 9,
  "memberId": 3,
  "courseId": 2,
  "status": "pending"
}
```

Giả sử API được chạy sau khi đã nạp `02-seed.sql` mà chưa có đăng ký nào khác;
`id` thực tế có thể khác nếu cơ sở dữ liệu đã thay đổi.

## Response lỗi: đăng ký trùng

Nếu gửi lại cùng request sau khi đăng ký đã được tạo, API trả về `409 Conflict`. Nội dung lỗi dùng định dạng Problem Details theo RFC 9457.

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json
```

```json
{
  "type": "https://api.eduhub.example/problems/duplicate-registration",
  "title": "Registration already exists",
  "status": 409,
  "detail": "Member 3 is already registered for course 2.",
  "instance": "/api/v1/courses/2/registrations"
}
```

## Câu 3.1 - Lệnh curl kiểm thử API

Các lệnh dưới đây dùng PowerShell trên Windows, vì vậy gọi `curl.exe` để tránh bí danh `curl` của PowerShell.
Chạy trước `sql/01-schema.sql` và `sql/02-seed.sql`, sau đó khởi động API ở cổng `5000`.
Thay `localhost:5000` bằng địa chỉ và cổng API thực tế nếu khác. Tuỳ chọn `-i` hiển thị mã trạng thái HTTP trong kết quả.

API hiện triển khai đầy đủ `GET`, `POST` và `PATCH` cho luồng xác nhận/huỷ đăng ký.

### 1. Xem danh sách đăng ký của khoá học

```powershell
curl.exe -i "http://localhost:5000/api/v1/courses/2/registrations"
```

**Mã trạng thái dự kiến:** `200 OK`

### 2. Tạo đăng ký

```powershell
curl.exe -i -X POST "http://localhost:5000/api/v1/courses/2/registrations" `
  -H "Content-Type: application/json" `
  --data-raw '{"memberId":3}'
```

**Mã trạng thái dự kiến:** `201 Created`

Sau khi nạp dữ liệu mẫu lần đầu, lệnh này tạo phiếu với `id: 9` nếu không có đăng ký nào khác cho cặp
thành viên/khoá học này. Ghi lại `id` thực tế trong response để dùng cho hai lệnh `PATCH` tiếp theo.
Gửi lại đúng request trên để kiểm thử đăng ký trùng:

```powershell
curl.exe -i -X POST "http://localhost:5000/api/v1/courses/2/registrations" `
  -H "Content-Type: application/json" `
  --data-raw '{"memberId":3}'
```

**Mã trạng thái dự kiến:** `409 Conflict`

### 3. Xác nhận đăng ký

```powershell
curl.exe -i -X PATCH "http://localhost:5000/api/v1/registrations/9/status" `
  -H "Content-Type: application/json" `
  --data-raw '{"status":"confirmed"}'
```

**Mã trạng thái dự kiến:** `200 OK`

Thay `9` bằng `id` thực tế nhận được từ lệnh tạo đăng ký.

### 4. Huỷ đăng ký

```powershell
curl.exe -i -X PATCH "http://localhost:5000/api/v1/registrations/9/status" `
  -H "Content-Type: application/json" `
  --data-raw '{"status":"cancelled"}'
```

**Mã trạng thái dự kiến:** `200 OK`

Thay `9` bằng `id` thực tế của phiếu đăng ký cần huỷ.

### Quy tắc chuyển trạng thái

Chỉ áp dụng các chuyển trạng thái hợp lệ sau:

- `pending` → `confirmed`
- `pending` → `cancelled`
- `confirmed` → `cancelled`

Nếu gửi trạng thái không hợp lệ hoặc chuyển trạng thái không hợp lệ, API trả `400 Bad Request`
hoặc `409 Conflict` theo RFC 9457.