# Bài 6 – Hàng đợi RabbitMQ và Worker Service

## Bước 1 – Khởi động RabbitMQ (trang 29)

Mở Docker Desktop. Khi Docker đã chạy, dùng PowerShell để khởi động RabbitMQ:

```powershell
docker run -d --name edusubmit-rabbitmq --rm -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
docker logs --tail 20 edusubmit-rabbitmq
```

Nếu container đã chạy, bỏ qua lệnh `docker run`. Khi log có dòng `Server startup complete`, mở [RabbitMQ Management trong Chrome](http://localhost:15672/#/) và đăng nhập bằng tài khoản mặc định `guest` / `guest`.

- Cổng `5672` dành cho ứng dụng kết nối RabbitMQ. Cổng `15672` dành cho trang quản trị. Cả hai chỉ mở trên máy này.
- Kiểm tra tab **Overview**. Ở bước này, RabbitMQ mới khởi động nên có **0 hàng đợi**.
- Khi gửi việc ở các bước sau, xem **Queues and Streams**. **Ready** là số thông điệp đang chờ giao. **Unacked** là số thông điệp đã giao nhưng worker chưa xác nhận.

Minh chứng: [Kiểm tra Docker trang 28](Screenshots/Buoc1/docker-hello-world.png) · [Lệnh khởi động RabbitMQ](Screenshots/Buoc1/khoi-dong.png) · [RabbitMQ Management](Screenshots/Buoc1/rabbitmq-management.jpg)

## TaskQueueDemo

Các lệnh dưới đây chạy trong thư mục [TaskQueueDemo](TaskQueueDemo/).

### Bước 2 – Tạo solution và ba project (trang 30)

Tạo solution gồm `Messaging.Contracts`, `MessageSender` và `TaskProcessor`. Hai project gửi và nhận tham chiếu chung `Messaging.Contracts`, dùng `RabbitMQ.Client` 7.2.2. Build 0 lỗi.

Minh chứng: [Danh sách project và kết quả build](Screenshots/Buoc2/build.png)

### Bước 3 – Khai báo hợp đồng thông điệp (trang 31)

Khai báo `QueueNames.TaskQueue = "demo.task.queue"` và record `TaskMessage` trong [TaskMessage.cs](TaskQueueDemo/src/Messaging.Contracts/TaskMessage.cs).

Minh chứng: [Tên hàng đợi và record TaskMessage](Screenshots/Buoc3/task-message.png)

### Bước 4a – Mở kết nối RabbitMQ và channel (trang 32)

`MessageSender` kết nối RabbitMQ tại `localhost:5672` và mở một channel.

Minh chứng: [Kết nối tới localhost:5672](Screenshots/Buoc4/4a-ket-noi.png)

### Bước 4b – Khai báo hàng đợi (trang 33)

Khai báo hàng đợi với `durable: true`, `exclusive: false`, `autoDelete: false`. Hàng đợi mới có Ready = 0, Unacked = 0.

Minh chứng: [Hàng đợi demo.task.queue được tạo](Screenshots/Buoc4/4b-khai-bao.png)

### Bước 4c – Gửi thông điệp và kiểm tra hàng đợi (trang 34–35)

Gửi 5 thông điệp JSON UTF-8 qua exchange mặc định. RabbitMQ hiển thị Ready = 5, Unacked = 0 khi chưa chạy worker.

Minh chứng: [PowerShell gửi 5 thông điệp](Screenshots/Buoc4/4c-gui-viec.png) · [RabbitMQ hiển thị Ready = 5](Screenshots/Buoc4/trang-35-ready-5.jpg)

### Bước 5 – Khởi chạy Worker Service (trang 36)

Đăng ký `QueueWorker` với .NET Host. RabbitMQ ghi nhận kết nối `TaskProcessor` dùng chung trong tiến trình.

Minh chứng: [TaskProcessor kết nối RabbitMQ](Screenshots/Buoc5/worker-service.png)

### Bước 6 – Nhận thông điệp trong QueueWorker (trang 37)

Worker nhận 5 việc qua `AsyncEventingBasicConsumer` với `autoAck: false`. Quan sát Ready = 0, Unacked = 5 trước khi bổ sung ACK/NACK.

Minh chứng: [Worker nhận đủ 5 việc](Screenshots/Buoc6/consumer.png)

### Bước 7 – Xử lý ACK, NACK và chia việc (trang 38–40)

Chạy W1 và W2 với prefetch 1. Hai worker chia đủ 5 việc và ACK sau xử lý. Lỗi tạm được NACK để giao lại, JSON hỏng được NACK và loại. Cuối lượt Ready = 0, Unacked = 0.

Minh chứng: [Kết quả ACK và NACK](Screenshots/Buoc7/ack-nack.png) · [Kiểm tra hai worker, ảnh 1](Screenshots/Buoc7/trang-40-1.png) · [Kiểm tra hai worker, ảnh 2](Screenshots/Buoc7/trang-40-2.png)

### Bước 8 – Cấu hình và vòng đời worker (trang 41)

Đọc tên, thời gian xử lý và prefetch từ [appsettings.json](TaskQueueDemo/src/TaskProcessor/appsettings.json). Worker có bật tự kết nối lại. Lần chạy ghi nhận W2 với delay 1 giây, prefetch 1 và ACK thành công.

Minh chứng: [Cấu hình mặc định và kết quả chạy W2](Screenshots/Buoc8/cau-hinh-worker.png)

```powershell
dotnet build TaskQueueDemo.slnx
dotnet run --project src/MessageSender -- 5
dotnet run --project src/TaskProcessor -- --Worker:Name=W2 --Worker:DelaySeconds=1
```

Để thấy Ready = 5 như trang 35, gửi 5 việc khi hàng đợi đang rỗng và chưa có worker. Để thử trang 40, chạy hai cửa sổ worker với tên W1 và W2 rồi gửi 5 việc, tiếp theo chạy hai lệnh sau trong cửa sổ gửi:

```powershell
dotnet run --project src/MessageSender -- 1 tam-thoi
dotnet run --project src/MessageSender -- hong
```

## EduSubmit

### Bước 1 – Tạo solution và hợp đồng

Tạo solution gồm `EduSubmit.Contracts`, `Submission.Api` và `Grading.Worker`. Khai báo tên hàng đợi `edusubmit.grading.jobs` cùng các record dùng chung trong [Messages.cs](AsyncQueueSubmissionSystem/src/EduSubmit.Contracts/Messages.cs).

Minh chứng: [Tạo solution và build thành công](Screenshots/EduSubmit/ChuanBi/build.png) · [Hợp đồng thông điệp](Screenshots/EduSubmit/Buoc1/contracts.png)

### Bước 2 – Tạo API nhận bài và tra trạng thái

API nhận yêu cầu nộp bài, cấp `submissionId`, lưu trạng thái ban đầu `Processing` trong bộ nhớ và cung cấp GET để tra trạng thái hoặc trả `404` nếu không tìm thấy mã.

Minh chứng: [API nhận bài và tra trạng thái](Screenshots/EduSubmit/Buoc2/api.png)

### Bước 3 – Gửi việc qua RabbitMQ và trả 202

API khai báo hàng đợi `edusubmit.grading.jobs`, gửi thông điệp bền vững qua RabbitMQ và trả `202 Accepted` cùng `Location` và `statusUrl`. Kiểm tra thực tế: bài hợp lệ được tiếp nhận, mã không tồn tại trả `404`, JSON sai trả `400`.

Minh chứng: [Publisher RabbitMQ](Screenshots/EduSubmit/Buoc3/publisher.png) · [Kết quả HTTP và hàng đợi](Screenshots/EduSubmit/Buoc3/trang-52.png)

### Bước 4 – Triển khai Grading.Worker

`Grading.Worker` tiêu thụ thông điệp từ hàng đợi, giả lập chấm trong 2 giây, in điểm rồi ACK thông điệp. JSON không hợp lệ bị NACK và không đưa lại vào hàng đợi.

Minh chứng: [Grading.Worker chấm bài](Screenshots/EduSubmit/Buoc4/grading-worker.png)

### Bước 5 – Kiểm tra luồng nộp và chấm bài

Gửi bốn bài khi worker tắt để thấy hàng đợi có bốn việc chờ; khởi động worker, theo dõi worker ACK từng bài và xác nhận hàng đợi trở về 0.

Minh chứng: [Ảnh kiểm tra 1](Screenshots/EduSubmit/Buoc5/minh-chung-1.png) · [Ảnh kiểm tra 2](Screenshots/EduSubmit/Buoc5/minh-chung-2.png)

### Bước 6 – Polling, callback và bài tập

Sau khi nhận `202 Accepted`, client đọc `statusUrl` từ phản hồi và GET trạng thái ba lần. Ảnh minh chứng ghi nhận `submissionId = 1004`; cả ba lần GET trả `200 OK` và `Processing`. Mã nộp tăng sau mỗi POST nên lần chạy mới có thể có mã khác. Worker mẫu hiện ACK sau khi in điểm nhưng chưa gửi callback cập nhật trạng thái về API.

![Minh chứng PowerShell Bước 6: POST 202 và polling Processing](Screenshots/EduSubmit/Buoc6/polling-processing.png)

Ảnh gốc: [polling-processing.png](Screenshots/EduSubmit/Buoc6/polling-processing.png).

Để chạy lại, mở API trong một PowerShell:

```powershell
dotnet run --project src/Submission.Api --urls http://localhost:5000
```

Ở PowerShell thứ hai, gửi bài và hỏi trạng thái từ `statusUrl` vừa nhận:

```powershell
$body = @{ assignmentId = 6; studentId = 'SV777'; answerText = 'Buoc 6 kiem tra trang thai qua statusUrl.' } | ConvertTo-Json -Compress
$post = Invoke-WebRequest -UseBasicParsing -Method Post -Uri 'http://localhost:5000/api/submissions' -ContentType 'application/json' -Body $body
Write-Output ("POST /api/submissions -> HTTP {0}" -f [int]$post.StatusCode)
$accepted = $post.Content | ConvertFrom-Json
$accepted | Format-List
$statusUrl = "http://localhost:5000$($accepted.statusUrl)"
1..3 | ForEach-Object {
    $response = Invoke-WebRequest -UseBasicParsing -Uri $statusUrl
    Write-Output ("GET {0} -> HTTP {1}" -f $_, [int]$response.StatusCode)
    ($response.Content | ConvertFrom-Json) | ConvertTo-Json -Compress
    if ($_ -lt 3) { Start-Sleep -Seconds 2 }
}
```

## Bài tập cuối chương (trang 61–62)

### BT1 – Priority và kiểm tra đầu vào (bắt buộc)

Thêm `Priority = 1` ở cuối `SubmitAssignmentRequest` và `GradingJobMessage` để tương thích với request cũ. API chỉ nhận mức 1–3, yêu cầu `studentId` và `answerText`; dữ liệu thiếu hoặc priority ngoài khoảng bị trả `400` trước khi tạo bài hay gửi vào RabbitMQ. `Grading.Worker` in priority khi nhận việc. Priority trong ví dụ chỉ được ghi log, chưa làm thay đổi thứ tự của RabbitMQ; muốn hàng đợi ưu tiên thật phải khai báo `x-max-priority`.

Các ca POST cho priority 3, priority 9 và thiếu `answerText` nằm trong [requests.http](AsyncQueueSubmissionSystem/requests.http).

### BT4 – Hai worker cùng nghe một hàng đợi

`Notification.Worker` nghe chính `edusubmit.grading.jobs`, ghi nhật ký submission rồi ACK. RabbitMQ phân phối mỗi thông điệp cho một consumer trong nhóm; vì vậy worker thông báo có thể nhận việc của worker chấm, khiến một số submission không được chấm. Đây là chia việc, không phải phát bản sao.

Muốn cả hai dịch vụ cùng nhận sự kiện, dùng fanout exchange và tạo một queue riêng cho mỗi dịch vụ, chẳng hạn queue chấm bài và queue thông báo. Worker chấm publish sự kiện `SubmissionGraded` vào exchange; mỗi queue nhận một bản sao. Cách fanout này là hướng đề xuất của Bài 7, chưa được triển khai trong bài tập này.

## Phá thử EduSubmit (trang 59)

Bốn ca HTTP đầu dưới đây đã được gửi tới API hiện tại. Các ca RabbitMQ/consumer bổ sung được đối chiếu với hành vi và kết quả ở trang 59–62; chúng không được chạy lại trong lượt này.

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| POST thiếu `answerText` | `400`, không tạo job | `400`: `studentId va answerText la bat buoc.` | BT1 kiểm tra dữ liệu trước khi cấp mã và publish; bản chưa có kiểm tra sẽ đẩy job lỗi vào queue. |
| POST JSON sai cú pháp `{ abc` | `400`, không vào queue | `400 Bad Request` | Minimal API không đọc được JSON body nên handler không chạy. |
| POST `priority = 9` | `400`, không vào queue | `400`: priority chỉ nhận 1–3 | BT1 giới hạn priority ở cửa vào. |
| GET submission `9999` | `404 Not Found` | `404` | Mã không có trong bộ nhớ của API. |
| Tắt RabbitMQ rồi POST hợp lệ | `500` | Trang 59 ghi nhận `BrokerUnreachableException` | API không thể gửi job nếu broker không hoạt động. |
| Cho `Notification.Worker` nghe cùng queue | Các worker chia nhau job | Trang 62 ghi nhận Notification nhận 3/4 job | Một queue nhiều consumer phân phối mỗi job cho một consumer; muốn sao chép sự kiện cần fanout và queue riêng. |

Các request tái hiện lỗi đầu vào nằm trong [requests.http](AsyncQueueSubmissionSystem/requests.http). Ca RabbitMQ ngừng hoạt động và ca consumer dùng chung được nêu theo kết quả trong giáo trình; không dừng broker đang chạy để tránh ảnh hưởng các phần khác.
