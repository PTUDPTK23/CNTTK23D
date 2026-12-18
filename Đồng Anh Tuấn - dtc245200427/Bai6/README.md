# Bài 6 · Hàng đợi RabbitMQ và Worker

Thực hành slide 29–41. Solution nằm trong thư mục `TaskQueueDemo`, gồm ba project .NET 10. Chạy các lệnh .NET dưới đây từ thư mục đó.

## Bước 1 · Khởi động RabbitMQ (slide 29)

```powershell
docker run -d --name edusubmit-rabbitmq --rm -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
```

Mở [RabbitMQ Management](http://localhost:15672) và đăng nhập bằng `guest / guest`. Cổng 5672 dùng cho AMQP, cổng 15672 dùng cho trang quản trị. Hai cổng chỉ mở trên máy này.

![Bước 1. Docker chạy hello-world và RabbitMQ Management trả HTTP 200](images/01-rabbitmq.png)

## Bước 2 · Tạo solution và biên dịch (slide 30)

`Messaging.Contracts` chia sẻ hợp đồng thông điệp. `MessageSender` gửi việc và `TaskProcessor` nhận việc. Hai project dùng RabbitMQ.Client 7.2.2.

```powershell
dotnet build TaskQueueDemo.slnx
```

![Bước 2. Solution gồm ba project và build thành công](images/02-build.png)

## Bước 3 · Hợp đồng thông điệp (slide 31)

`TaskMessage` gồm `TaskId`, `TaskName`, `Priority`, `CreatedAt`. Cả hai chương trình cùng dùng `QueueNames.TaskQueue` để truy cập `demo.task.queue`.

![Bước 3. Hợp đồng TaskMessage và thư viện đã biên dịch](images/03-contract.png)

## Bước 4 · Gửi 5 việc (slide 32–35)

Sender mở connection và channel, khai báo queue durable, gửi JSON qua default exchange với `Persistent = true` và `MessageId = TaskId`. Chạy trước khi khởi động worker.

```powershell
dotnet run --project src/MessageSender -- 5
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged durable
```

![Bước 4. Đã gửi 5 việc, Ready = 5 và Unacked = 0](images/04-sender.png)

![Bước 4. Tab Queues của RabbitMQ Management hiển thị 5 việc đang chờ](images/04-queues.png)

## Bước 5 · Khởi động Worker Service (slide 36)

Host đăng ký `QueueWorker` và quản lý vòng đời của connection dùng chung trong mỗi tiến trình worker. Chạy hai lệnh ở hai cửa sổ PowerShell.

```powershell
dotnet run --project src/TaskProcessor
dotnet run --project src/TaskProcessor -- --Worker:Name=W2
```

![Bước 5. Host đã khởi động W1 và W2](images/05-host.png)

## Bước 6 · Nhận việc và chia tải (slide 37, 39–40)

`AsyncEventingBasicConsumer` nhận thông điệp với `autoAck: false`. `PrefetchCount = 1` giới hạn mỗi worker ở một việc chưa xác nhận. Lần chạy kiểm tra chia 5 việc thành 2 việc cho W1 và 3 việc cho W2.

![Bước 6. W1 và W2 chia nhau xử lý 5 việc](images/06-consumer.png)

## Bước 7 · ACK, NACK và giao lại (slide 38–40)

```powershell
dotnet run --project src/MessageSender -- 1 tam-thoi
dotnet run --project src/MessageSender -- hong
```

Worker ACK khi xử lý xong, NACK với `requeue: true` ở lần giao đầu của việc lỗi tạm, và NACK với `requeue: false` khi nhận JSON hỏng. Cuối phép thử, Ready và Unacked đều về 0.

![Bước 7. Lỗi tạm được giao lại, JSON hỏng bị loại, hàng đợi về 0](images/07-ack-nack.png)

## Bước 8 · Cấu hình và vòng đời (slide 41)

`appsettings.json` đặt mặc định `localhost`, W1, 2 giây mỗi việc và prefetch bằng 1. Dùng `$env:RabbitMQ__HostName` để đổi địa chỉ broker hoặc `--Worker:Name=W2` để đổi tên worker. Client bật tự kết nối lại sau khi một kết nối đã thiết lập bị gián đoạn. Nhấn Ctrl+C để dừng worker và đóng channel.

![Bước 8. Cấu hình mặc định, tên W2 ghi đè và hai kết nối đang hoạt động](images/08-config.png)

