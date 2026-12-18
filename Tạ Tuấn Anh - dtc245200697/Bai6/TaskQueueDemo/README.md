# TaskQueueDemo – Bài 6

## Bước 1: Bật RabbitMQ

Chạy trong PowerShell và để cửa sổ này mở trong lúc thực hành:

```powershell
docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

- AMQP: `localhost:5672`
- Trang quản trị: <http://localhost:15672> (tài khoản mặc định `guest` / `guest`)
- Kiểm tra container ở cửa sổ khác: `docker ps --filter name=edusubmit-rabbitmq`

Ảnh RabbitMQ `rabbitmq:3-management` đã được tải ở bước chuẩn bị trang 28.

## Bước 2: Tạo solution

Solution gồm `Messaging.Contracts`, `MessageSender` và `TaskProcessor` trong `src/`.
Build từ thư mục `TaskQueueDemo`:

```powershell
dotnet build TaskQueueDemo.slnx
```

## Bước 3: Hợp đồng thông điệp

`QueueNames.TaskQueue` và record `TaskMessage` nằm trong `Messaging.Contracts` để hai
project dùng cùng tên queue và cùng cấu trúc JSON.

## Bước 4: Gửi thông điệp

```powershell
dotnet run --project src/MessageSender -- 5
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged durable
```

Khi chưa bật worker, `demo.task.queue` có `messages_ready=5` và
`messages_unacknowledged=0`. Sender khai báo queue durable, gửi JSON UTF-8 qua default
exchange với routing key là tên queue; message được đánh dấu persistent.

## Bước 5: Worker Service

`TaskProcessor` dùng `BackgroundService`. Host tạo một connection singleton với tự
phục hồi kết nối; mỗi worker tạo channel riêng.

## Bước 6: Consumer

`QueueWorker` đăng ký `AsyncEventingBasicConsumer` với `autoAck: false`. RabbitMQ đẩy
message tới callback; worker giải mã JSON rồi chấm giả lập trong 2 giây.

## Bước 7: ACK, NACK và prefetch

- Thành công: `BasicAckAsync` sau khi xử lý.
- Lỗi tạm: `BasicNackAsync(requeue: true)`; message `tam-thoi` được giao lại một lần.
- JSON hỏng: `BasicNackAsync(requeue: false)`; message `hong` bị loại.
- `Worker:PrefetchCount` mặc định là 1 để mỗi worker chỉ cầm một message chưa ACK.

## Bước 8: Cấu hình và vòng đời

Địa chỉ broker, tên worker, thời gian xử lý và prefetch đọc từ `appsettings.json`.
Có thể ghi đè bằng biến môi trường hoặc tham số dòng lệnh:

```powershell
$env:RabbitMQ__HostName = "localhost"
$env:Worker__Name = "W2"
dotnet run --project src/TaskProcessor -- --Worker:Name=W2
```

Khi dừng tiến trình bằng `Ctrl+C`, Host hủy token và đóng channel; message chưa ACK
được RabbitMQ đưa lại vào queue.
