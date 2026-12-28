# Bài Kiểm Tra Thực Hành .NET gRPC & RabbitMQ
**Mã đề:** 05 - Hệ thống Chuẩn bị suất ăn (MealPrep)

## Thông tin sinh viên
- **Họ và tên:** Lãnh Thị Huệ
- **Mã sinh viên:** DTC245200103
- **Ngày hoàn thành:** 28/12/2026

## Công nghệ sử dụng
- **.NET 10** (Console App & ASP.NET Core gRPC)
- **gRPC** (`http://localhost:5000`, giao thức HTTP/2)
- **RabbitMQ** (`localhost:5672`, gói `RabbitMQ.Client` 7.1.2)
- **Git** quản lý phiên bản theo từng yêu cầu

## Cấu trúc dự án
- `Test02Starter/Protos/meals.proto`: Định nghĩa service gRPC và message.
- `Test02Starter/Server/Services/MealPrepGrpcService.cs`: Xử lý gRPC, validate, tạo JSON và publish vào RabbitMQ.
- `Test02Starter/Server/Program.cs`: Cấu hình Kestrel HTTP/2 cổng 5000 và ánh xạ service.
- `Test02Starter/Client/Program.cs`: Ứng dụng Console gọi gRPC (kèm deadline 3 giây).
- `Test02Starter/Worker/Program.cs`: Consumer lắng nghe queue `kitchen.orders` (`autoAck: false`).
- `Test02Starter/images/`: Thư mục chứa ảnh minh chứng các yêu cầu.
- `Test02Starter/README.md`: Tài liệu hướng dẫn và thông tin sinh viên.

## Hướng dẫn chạy hệ thống

### 1. Yêu cầu tiên quyết
- Đã cài đặt **.NET 10 SDK**.
- Dịch vụ **RabbitMQ** đang chạy trực tiếp trên Windows tại địa chỉ `localhost:5672`.

### 2. Khởi chạy từng thành phần
Mở **3 cửa sổ Terminal** tại thư mục `Test02Starter` (thư mục chứa `Server`, `Client`, `Worker`) và chạy lần lượt:

1. **Terminal 1 – Chạy Server (gRPC):** `dotnet run --project Server`
2. **Terminal 2 – Chạy Worker (RabbitMQ Consumer):** `dotnet run --project Worker`
3. **Terminal 3 – Chạy Client (Đặt suất ăn):** `dotnet run --project Client`

Nhập tên đoàn và số suất ăn theo hướng dẫn trên màn hình để kiểm tra luồng gửi gRPC -> publish RabbitMQ -> Worker tiêu thụ và xử lý phiếu.

## Danh sách các yêu cầu đã hoàn thành (10/10)
1. **Yêu cầu 1:** Định nghĩa hợp đồng dịch vụ trong `Protos/meals.proto`.
2. **Yêu cầu 2:** Cấu hình `Server` sinh lớp cơ sở gRPC và ánh xạ `MealPrepGrpcService`.
3. **Yêu cầu 3:** Xây dựng `Client` console gọi `OrderMeals` thành công.
4. **Yêu cầu 4:** Kiểm tra dữ liệu đầu vào (`TeamName` không trống, `MealCount >= 1`), trả lỗi `StatusCode.InvalidArgument`.
5. **Yêu cầu 5:** Sinh mã phiếu mới (`MEAL-XXXXXXXX`) và serialize thông điệp sang JSON tại `Server`.
6. **Yêu cầu 6:** Khai báo hàng đợi bền vững `kitchen.orders` và gửi thông điệp qua default exchange.
7. **Yêu cầu 7:** Xây dựng `Worker` độc lập kết nối RabbitMQ và lắng nghe hàng đợi `kitchen.orders`.
8. **Yêu cầu 8:** `Worker` giải mã JSON và hiển thị đầy đủ mã phiếu, tên đoàn, số suất ăn.
9. **Yêu cầu 9:** Thiết lập deadline **3 giây** tại `Client`, bắt và phân biệt rõ `DeadlineExceeded` với `InvalidArgument`.
10. **Yêu cầu 10:** Tắt `auto-ack` (`autoAck: false`) tại `Worker`, gọi `BasicAckAsync` khi xử lý thành công và `BasicNackAsync(..., requeue: false)` khi gặp lỗi JSON.

## Ảnh minh chứng
- **Yêu cầu 1:**  
  ![Yêu cầu 1](images/req1.png)
- **Yêu cầu 2:**  
  ![Yêu cầu 2](images/req2.png)
- **Yêu cầu 3:**  
  ![Yêu cầu 3](images/req3.png)
- **Yêu cầu 4:**  
  ![Yêu cầu 4](images/req4.png)
- **Yêu cầu 5:**  
  ![Yêu cầu 5](images/req5.png)
- **Yêu cầu 6:**  
  ![Yêu cầu 6](images/req6.png)
- **Yêu cầu 7:**  
  ![Yêu cầu 7](images/req7.png)
- **Yêu cầu 8:**  
  ![Yêu cầu 8](images/req8.png)
- **Yêu cầu 9:**  
  ![Yêu cầu 9](images/req9.png)
- **Yêu cầu 10:**  
  ![Yêu cầu 10](images/req10.png)

## Ghi chú kiểm tra minh chứng
- Đã kiểm tra và commit Git đầy đủ cho từng yêu cầu từ Yêu cầu 1 đến Yêu cầu 10.
- Có thể xem lại lịch sử commit bằng lệnh: `git log --oneline`.