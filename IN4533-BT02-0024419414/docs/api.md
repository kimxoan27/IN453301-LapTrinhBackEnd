# Thiết kế REST API - Registrations

## Base URI

```text
/api/v1
```

## Bảng thiết kế API

| STT | Chức năng | Method | Endpoint | Request body | Thành công | Lỗi có thể gặp |
|---:|---|---|---|---|---|---|
| 1 | Xem đăng ký của một khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | Không có | `200 OK` | `400 Bad Request`: `courseId` không hợp lệ; `404 Not Found`: không tìm thấy khoá học |
| 2 | Tạo đăng ký cho khoá học | `POST` | `/api/v1/courses/{courseId}/registrations` | `{"memberId": 1}` | `201 Created` | `400 Bad Request`: dữ liệu thiếu/không hợp lệ; `404 Not Found`: không tìm thấy thành viên hoặc khoá học; `409 Conflict`: đã đăng ký khoá học |
| 3 | Xác nhận đăng ký | `PATCH` | `/api/v1/registrations/{registrationId}/status` | `{"status": "confirmed"}` | `200 OK` | `400 Bad Request`: trạng thái không hợp lệ; `404 Not Found`: không tìm thấy phiếu; `409 Conflict`: không thể xác nhận ở trạng thái hiện tại |
| 4 | Huỷ đăng ký | `PATCH` | `/api/v1/registrations/{registrationId}/status` | `{"status": "cancelled"}` | `200 OK` | `400 Bad Request`: trạng thái không hợp lệ; `404 Not Found`: không tìm thấy phiếu; `409 Conflict`: không thể huỷ ở trạng thái hiện tại |

### Ghi chú

- `{courseId}` là ID của khoá học; `{registrationId}` là ID của phiếu đăng ký.
- Khi tạo đăng ký, client gửi ID thành viên trong body, ví dụ: `{"memberId": 1}`.
- Xác nhận và huỷ đăng ký dùng cùng endpoint; client gửi trạng thái mới là `confirmed` hoặc `cancelled`.
- Khoá học không nhận thêm đăng ký `pending` hoặc `confirmed` khi đã đạt `capacity`.
- Chỉ cho phép `pending -> confirmed`, `pending -> cancelled`, `confirmed -> cancelled`; trạng thái `cancelled` không chuyển tiếp.
- Khi áp dụng RFC 9457, lỗi được trả về theo định dạng `application/problem+json`.