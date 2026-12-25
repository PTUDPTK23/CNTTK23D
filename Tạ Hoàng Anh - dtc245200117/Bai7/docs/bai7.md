# Bài 7 - Event-driven và pub/sub

Sinh viên Tạ Hoàng Anh, MSSV `dtc245200117`.

## Bước 0 - RabbitMQ và thông tin sinh viên

Theo slide trang 22 và hướng dẫn sinh viên mục 1.3, đặt hostname của RabbitMQ là `rmq-dtc245200117` và MSSV trong cả hai thư viện hợp đồng là `dtc245200117`.

Đã chuẩn bị hai tệp thông tin sinh viên cho PubSubDemo và EventDrivenNotificationSystem. Chưa tạo project ở bước này. Các giá trị dự kiến là `Last4 = 0117`, `Tag = [dtc245200117]`, tiền tố sự kiện `EVT-0117-` và mã bài nộp đầu tiên `11701` khi triển khai phần EduSubmit.

Máy đã kiểm tra có .NET `10.0.402`, Docker Server `29.8.2` và image `rabbitmq:3-management`. Container Bài 6 đã tắt được đổi tên thành `edusubmit-rabbitmq-bai6` để giữ dữ liệu cũ và dành tên `edusubmit-rabbitmq` cho Bài 7.

Chạy trong PowerShell tại thư mục Bai7 để có lệnh khởi động trong ảnh B1.

```powershell
docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200117 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

Chờ `Server startup complete` rồi mở trang quản trị tại `http://localhost:15672`, đăng nhập tài khoản demo `guest` và mật khẩu `guest`.

Ảnh `anh/B1.png` cần thấy PowerShell với lệnh docker run, trang Overview với node `rabbit@rmq-dtc245200117`, đường dẫn chứa MSSV và thanh tác vụ có đồng hồ. Giữ chữ đọc được và dung lượng ảnh tối đa 1 MB.

Kết quả Bước 0 đã quan sát: RabbitMQ 3.13.7 chạy với node `rabbit@rmq-dtc245200117`. Kiểm tra `rabbitmq-diagnostics -q ping` trả `Ping succeeded`, trang quản trị trả HTTP 200. Ảnh B1 cho thấy trang Overview, lệnh khởi động, đường dẫn chứa MSSV và đồng hồ máy. Ảnh PNG có dung lượng 390.055 byte, dưới 1 MB.

![B1 - PowerShell khởi động RabbitMQ và trang Overview mang MSSV](../anh/B1.png)
