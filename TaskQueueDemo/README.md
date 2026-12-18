# Nhật Ký Thực Hành Bài 6: TaskQueueDemo (RabbitMQ & .NET)

## Bước 1: Khởi chạy RabbitMQ Broker bằng Docker
- Chạy container `edusubmit-rabbitmq` (`rabbitmq:3-management`) mở cổng `5672` và `15672`.
- Đăng nhập thành công vào trang quản trị `http://localhost:15672` (tài khoản `guest` / `guest`).
- **Minh chứng:**
 ![alt text](image.png)
 ![alt text](image-1.png)
## Bước 2: Tạo Solution và các Project (.NET)
- Khởi tạo solution `TaskQueueDemo.slnx` gồm 3 project: `Messaging.Contracts`, `MessageSender`, `TaskProcessor`.
- Cài đặt gói `RabbitMQ.Client` (v7.2.2) và liên kết tham chiếu giữa các project, build thành công 0 lỗi.
- **Minh chứng:**
 ![alt text](image-2.png)

## Bước 3: Định nghĩa hợp đồng thông điệp dùng chung (`Messaging.Contracts`)
- Tạo `TaskMessage.cs` định nghĩa tên hàng đợi `demo.task.queue` và cấu trúc bản ghi `TaskMessage`.
- **Minh chứng:**
  ![alt text](image-3.png)

## Bước 4: Xây dựng Producer (`MessageSender`) gửi việc lên hàng đợi
- Viết code kết nối tới RabbitMQ, khai báo hàng đợi bền vững (`durable: true`) và gửi 5 thông điệp công việc (`Persistent = true`).
- Kiểm tra trên RabbitMQ Management tab **Queues**: hàng đợi `demo.task.queue` hiển thị `Ready = 5`, `Total = 5`.
- **Minh chứng:**
 ![alt text](image-4.png)
 ![alt text](image-5.png)
## Bước 5: Cấu hình Worker Service (`TaskProcessor/Program.cs`)
- Đăng ký `IConnection` dạng Singleton có bật tự động khôi phục kết nối (`AutomaticRecoveryEnabled = true`) và khởi chạy dịch vụ nền `QueueWorker`.
- **Minh chứng:**
  ![alt text](image-6.png)
## Bước 6 & 7: Xử lý thông điệp, Ack/Nack và Prefetch (`QueueWorker.cs`)
- Thiết lập `BasicQosAsync(prefetchCount: 1)` để chia việc công bằng giữa các worker.
- Chạy song song 2 worker (`W1` và `W2`) xử lý 5 công việc, thử nghiệm trả lại hàng đợi khi lỗi tạm (`BasicNackAsync` với `requeue: true`) và loại bỏ thông điệp JSON hỏng (`requeue: false`).
- Kiểm tra lại tab **Queues**: hàng đợi xử lý sạch về `Ready = 0`, `Unacked = 0`.
- **Minh chứng:**
  ![alt text](image-7.png)
  ![alt text](image-8.png)
  ![alt text](image-9.png)
  ![alt text](image-10.png)
## Bước 8: Tách cấu hình ra `appsettings.json`
- Đưa thông số `RabbitMQ:HostName`, `Worker:Name`, `DelaySeconds`, `PrefetchCount` vào `src/TaskProcessor/appsettings.json` để tránh mã cứng địa chỉ.
- **Minh chứng:**
  ![alt text](image-11.png)