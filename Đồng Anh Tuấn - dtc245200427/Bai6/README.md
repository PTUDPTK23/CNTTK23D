# Bài 6 · Hàng đợi RabbitMQ và Worker

## Bài 1 · Hàng đợi công việc (slide 29–41)

 Solution nằm trong thư mục `TaskQueueDemo`, gồm ba project .NET 10. Chạy các lệnh .NET dưới đây từ thư mục đó.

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

## Bài 2 · Nộp bài và chấm điểm bất đồng bộ (slide 48–58)

Chạy các lệnh dưới đây từ `D:\CODE\Bai6\AsyncQueueSubmissionSystem`. Dùng RabbitMQ đã mở ở bài 1. Hàng đợi của bài 2 là `edusubmit.grading.jobs`.

### Tạo solution và hợp đồng dữ liệu · Slide 48–49

```powershell
dotnet build AsyncQueueSubmissionSystem.slnx
```

![Ba project .NET 10 biên dịch thành công](images/edu-48.png)

[Messages.cs](AsyncQueueSubmissionSystem/src/EduSubmit.Contracts/Messages.cs) định nghĩa bốn kiểu dữ liệu cho yêu cầu nộp bài, việc chấm điểm, biên nhận và trạng thái. Worker nhận cả câu trả lời trong thông điệp nên có thể chấm độc lập.

![Bước 1 — Bốn record và kết quả build thư viện](images/edu-49.png)

### Bước 2 và 3 · Nhận bài và gửi vào RabbitMQ · Slide 50–52

Mở PowerShell thứ nhất, chạy API và để worker tắt. Dùng [requests.http](AsyncQueueSubmissionSystem/requests.http) để gửi bốn yêu cầu POST rồi thử các yêu cầu GET và JSON hỏng.

```powershell
$env:RabbitMq__HostName = "127.0.0.1"
dotnet run --project src/Submission.Api
```

API cấp mã bằng `Interlocked.Increment`, lưu trạng thái trong bộ nhớ và đợi RabbitMQ xác nhận đã nhận thông điệp. Cả bốn yêu cầu đều trả `202 Accepted` kèm đường dẫn tra cứu.

![Bước 2 — Bốn biên nhận từ 1001 đến 1004](images/edu-50.png)

Publisher gửi JSON với `delivery_mode = 2` để lưu thông điệp bền vững. Khi kiểm tra nội dung bài 1001 qua Management API, chế độ requeue đưa bài trở lại hàng đợi. Vì vậy lần nhận đầu tiên của worker có cờ giao lại.

![Bước 3 — Thuộc tính và nội dung JSON lấy từ RabbitMQ](images/edu-51.png)

![GET trả 200 và 404, POST sai định dạng trả 400](images/edu-52.png)

![RabbitMQ Management khi chưa có worker, Ready 4 và Unacked 0](images/edu-ready4.png)

### Bước 4 và 5 · Chấm bài và xác nhận · Slide 53–54

Mở PowerShell thứ hai trong cùng thư mục.

```powershell
dotnet run --project src/Grading.Worker
```

[Grading.Worker](AsyncQueueSubmissionSystem/src/Grading.Worker/Program.cs) cho 3 điểm với câu trả lời dưới 12 ký tự, 6 điểm với 12–39 ký tự, 8 điểm với 40–79 ký tự và 10 điểm từ 80 ký tự. Worker chờ 2 giây để mô phỏng chấm bài rồi mới ACK.

![Bước 4 — Worker nhận việc đầu tiên với autoAck tắt](images/edu-53.png)

![Bước 5 — Bốn bài đạt 8 điểm, hàng đợi về 0](images/edu-54.png)

### Bước 6 · Tra cứu trạng thái · Slide 55

```powershell
Invoke-RestMethod http://localhost:5000/api/submissions/1001
```

Worker đã chấm bài 1001 và in điểm trong log. API vẫn trả `Processing` vì luồng một chiều của bài 6 chưa gửi kết quả về API. Khởi động lại API sẽ xóa các trạng thái lưu trong bộ nhớ.

![Bước 6 — Đối chiếu log chấm bài với kết quả GET](images/edu-55.png)

### Thí nghiệm 1 · Worker tạm dừng · Slide 56

Dừng worker bằng Ctrl+C, giữ API chạy và gửi ba bài. Cả ba yêu cầu đều được chấp nhận.

![Ba lần POST và số lượng bài chờ](images/edu-56a.png)

![Tab Queues khi Ready bằng 3 và Unacked bằng 0](images/edu-ready3.png)

Chạy lại worker bằng lệnh ở bước 4. Worker xử lý ba bài tồn đọng mà người nộp không cần gửi lại.

![Ba bài được chấm sau khi worker khởi động lại](images/edu-56b.png)

### Thí nghiệm 2 · Dừng giữa lúc chấm · Slide 57

Dừng worker cũ. Chạy W1, gửi một bài và dừng W1 khi đã thấy dòng nhận bài nhưng chưa ACK.

```powershell
$env:WORKER_NAME = "W1"
$env:GRADING_DELAY_SECONDS = "10"
dotnet run --project src/Grading.Worker
```

![W1 dừng khiến bài chuyển từ Unacked 1 sang Ready 1](images/edu-57a.png)

```powershell
$env:WORKER_NAME = "W2"
$env:GRADING_DELAY_SECONDS = "2"
dotnet run --project src/Grading.Worker
```

![W2 nhận lại cùng mã bài và ACK sau khi chấm](images/edu-57b.png)

### Thí nghiệm 3 · Ba worker xử lý mười bài · Slide 58

Dừng W2. Trong ba cửa sổ PowerShell, đặt tên lần lượt W1, W2, W3. Mỗi worker chỉ giữ một bài chưa ACK. Khi cả ba worker đã lắng nghe, gửi mười bài cùng lúc từ PowerShell 7.

```powershell
$env:WORKER_NAME = "W1"  # Đổi thành W2 và W3 ở hai cửa sổ còn lại
$env:GRADING_DELAY_SECONDS = "2"
$env:GRADING_PREFETCH = "1"
dotnet run --project src/Grading.Worker
```

```powershell
1..10 | ForEach-Object -Parallel {
    $body = @{ assignmentId = 6; studentId = "SV001"; answerText = "RabbitMQ luu bai nop va giao cho worker cham sau." } | ConvertTo-Json
    Invoke-RestMethod http://localhost:5000/api/submissions -Method Post -ContentType application/json -Body $body
} -ThrottleLimit 10
```

![Ba worker đang giữ ba bài và bảy bài còn chờ](images/edu-58a.png)

Lần đo này bắt đầu với API vừa khởi động lại nên mã bài bắt đầu từ 1001. W1 chấm 3 bài, W2 chấm 3 bài và W3 chấm 4 bài. Từ lúc gửi đến khi đủ 10 ACK mất 8,438 giây. Mỗi mã xuất hiện đúng một lần và cả Ready lẫn Unacked đều về 0.

![Phân công theo mã bài, số mã duy nhất và trạng thái cuối](images/edu-58b.png)
