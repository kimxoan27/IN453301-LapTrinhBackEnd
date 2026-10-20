# CHƯƠNG 2 --- BÀI TẬP 1
# TÌNH HUỐNG: HAI NGƯỜI GIÀNH CHỖ CUỐI (TRANG 34)

# ĐẶT VẤN ĐỀ

    Trong các hệ thống phần mềm thực tế (ví dụ: Hệ thống đặt vé, đăng ký tín chỉ học tập), khi có nhiều giao dịch (Transactions) thực thi đồng thời trên cùng một tập dữ liệu nhạy cảm (dòng dữ liệu biểu diễn chỗ ngồi cuối cùng), hiện tượng Race Condition (Tranh đua dữ liệu) sẽ xảy ra nếu không được quản lý chặt chẽ.


# LÝ DO CẦN THUỘC TÍNH CÔ LẬP (Isolation)

    Tính Cô lập (Isolation) trong nguyên lý ACID của Cơ sở dữ liệu là cơ chế bảo vệ cốt lõi vì các lý do kỹ thuật sau:

    Tránh lỗi Lost Update 
    **Kịch bản sự cố**

    1. Người dùng A đọc dữ liệu: Trạng thái chỗ ngồi = 'Còn trống'.
    2. Người dùng B đọc dữ liệu cùng lúc: Trạng thái chỗ ngồi = 'Còn trống.
    3. Người dùng A đặt chỗ thành công. Cập nhật thành 'Đã đặt'.
    4. Người dùng B cũng tiến hành đặt chỗ ngay sau đó. Cập nhật đè lên trạng thái của A.

    Hậu quả: 1 chỗ ngồi được bán thành công cho 2 người (Overselling).

    Đảm bảo tính nhất quán (Consistency)
    * Mức cô lập đảm bảo các giao dịch chạy song song cho ra kết quả tương đương như khi chúng được thực thi tuần tự (Serializability).
    * Hệ thống từ chối hoặc bắt giao dịch đến sau phải chờ cho đến khi giao dịch trước kết thúc hẳn.


# GIẢI PHÁP ĐỀ XUẤT - KHÓA LẠC QUAN (Optimistic Locking)

    Cách hoạt động: Để người dùng thao tác, lúc lưu vào database mới kiểm tra lại xem có xung đột không.
    Cách thực hiện: Hệ thống gắn thêm 1 cộ gọi là version hoặc thời gian cập nhật
    * Lúc đọc dữ liệu, version=1
    * Lúc bạn bấm đặt vé, hệ thống kiểm tra xem trên DB version có còn là 1 không.
    Nếu vẫn là 1, cho phép lưu và nâng version lên thành 2
    * Nếu trước đó có người thao tác rồi, hệ thống sẽ từ chối lưu và thông báo"
    "Dữ liệu đã thay đổi, vui lòng thao tác lại."
