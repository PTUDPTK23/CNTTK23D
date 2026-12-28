# Bài 6: Xử lý bất đồng bộ với hàng đợi và Worker Service — TaskQueueDemo

## Bước 1: Bật RabbitMQ bằng Docker
Chạy RabbitMQ broker bằng lệnh:
```powershell
docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
## Bước 2: Tạo Solution và các project
Tạo solution `TaskQueueDemo.slnx` gồm 3 project (`Messaging.Contracts`, `MessageSender`, `TaskProcessor`), thêm reference và cài gói `RabbitMQ.Client` 7.2.2. Build thành công 0 lỗi.

![Build thành công TaskQueueDemo](images/b2.png)
## Bước 3: Tạo hợp đồng dùng chung (`TaskMessage.cs`)
Tạo file `src/Messaging.Contracts/TaskMessage.cs` chứa hằng số tên hàng đợi (`demo.task.queue`) và record `TaskMessage` dùng chung cho cả bên gửi và bên nhận.

![Hợp đồng dùng chung TaskMessage.cs](images/b3.png)
## Bước 4: Code bên gửi (`MessageSender`) và kiểm thử hàng đợi
Viết `src/MessageSender/Program.cs` kết nối RabbitMQ, khai báo hàng đợi bền vững `demo.task.queue` (`durable: true`), gửi 5 thông điệp JSON kèm `Persistent = true`. Kiểm tra trên trang quản trị thấy `Ready: 5`, `Unacked: 0`.

![Hàng đợi có 5 tin sẵn sàng](images/b4.png)

## Bước 5: Code bên nhận (`TaskProcessor` — Worker Service)
Cấu hình `appsettings.json`, viết `QueueWorker.cs` nhận tin từ `demo.task.queue` với `PrefetchCount = 1`, xử lý giả lập 2 giây rồi gửi `BasicAckAsync` (hoặc `BasicNackAsync` nếu lỗi). Đăng ký `IConnection` và `QueueWorker` trong `Program.cs`. Chạy worker thấy 5 công việc được xử lý hết, hàng đợi về `Ready: 0, Unacked: 0`.

![Worker xử lý xong 5 công việc](images/b5.png)
## Bước 6: Chạy song song nhiều Worker (`W1`, `W2`)
Khởi chạy đồng thời 2 tiến trình `TaskProcessor` đặt tên `W1` và `W2`, sau đó dùng `MessageSender` đẩy 10 công việc vào hàng đợi. Nhờ `PrefetchCount = 1` và `autoAck = false`, RabbitMQ phân phối đều công việc luân phiên cho cả hai worker cùng xử lý.

![Hai worker W1 và W2 chia tải công việc](images/b6.png)
## Bước 7: Kiểm thử giao lại công việc khi Worker dừng đột ngột
Gửi 6 công việc khi cả `W1` và `W2` đang chạy, sau đó nhấn `Ctrl + C` tắt `W1` ngay lúc đang xử lý. Do chưa nhận được `ack`, RabbitMQ tự động giao lại thông điệp đó cho `W2` kèm cờ `Redelivered` (`(GIAO LAI)`).

![Worker W2 nhận lại công việc (GIAO LAI)](images/b7.png)
## Bước 8: Kiểm thử xử lý thông điệp hỏng (`BasicNackAsync`)
Gửi thử một chuỗi không phải JSON hợp lệ (`day khong phai json`) qua mục **Publish message** trên giao diện quản trị RabbitMQ. Worker phát hiện lỗi giải tuần tự hóa, ghi log cảnh báo và gọi `BasicNackAsync` với `requeue: false` để từ chối thông điệp hỏng, tránh vòng lặp vô tận.

![Worker từ chối thông điệp hỏng](images/b8.png)
