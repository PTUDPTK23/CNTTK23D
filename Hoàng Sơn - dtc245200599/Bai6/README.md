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

## Phá thử TaskQueueDemo (trang 42)

Ảnh ghi lại bốn kết quả được hiển thị trong PowerShell.

| Ca | Kết quả trên ảnh |
|---|---|
| `AUTO_ACK` | Ready giảm từ 3 xuống 2 sau khi worker ngắt kết nối. |
| `MISSING_ACK` | Ready từ 0 lên 1 sau khi ngắt kết nối, `Redelivered=true`. |
| `WRONG_QUEUE` | Hàng đợi gửi có Ready = 1, hàng đợi tên sai rỗng. |
| `DURABLE_MISMATCH` | RabbitMQ trả lỗi `406 PRECONDITION_FAILED` do giá trị `durable` không khớp. |

![Minh chứng phá thử TaskQueueDemo trang 42](Screenshots/PhaThu/trang-42.png)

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

### Minh chứng chạy được (`anh/CD1.png`, `anh/CD2.png`)

- **CD1 – Chạy hệ thống EduSubmit thành công (terminal `Submission.Api` và `Grading.Worker`):**

![CD1 - Terminal Submission.Api và Grading.Worker](anh/CD1.png)

- **CD2 – Trang RabbitMQ Management (tab Queues hiển thị `Ready` / `Unacked`):**

![CD2 - RabbitMQ Management tab Queues](anh/CD2.png)

## Bài tập cuối chương (trang 61–62)

### BT1 – Priority và kiểm tra đầu vào (bắt buộc)

Thêm `Priority = 1` ở cuối `SubmitAssignmentRequest` và `GradingJobMessage` để tương thích với request cũ. API chỉ nhận mức 1–3, yêu cầu `studentId` và `answerText`; dữ liệu thiếu hoặc priority ngoài khoảng bị trả `400` trước khi tạo bài hay gửi vào RabbitMQ. `Grading.Worker` in `priority` khi nhận việc. Priority trong ví dụ chỉ được ghi log, chưa làm thay đổi thứ tự của RabbitMQ; muốn hàng đợi ưu tiên thật phải khai báo `x-max-priority`.

Các ca POST cho priority 3, priority 9 và thiếu `answerText` nằm trong [requests.http](AsyncQueueSubmissionSystem/requests.http).

### Câu 3 / BT4 – Nhiều worker cùng đọc một hàng đợi (`Notification.Worker`)

- **Cơ chế phân phối của RabbitMQ (Competing Consumers):** Khi nhiều worker cùng đăng ký tiêu thụ trên **cùng một hàng đợi** (`edusubmit.grading.jobs`), RabbitMQ phân phối **mỗi thông điệp cho đúng một consumer** (theo cơ chế xoay vòng round-robin có xét `prefetchCount`). Sau khi consumer đó gửi `ACK`, thông điệp bị xóa hẳn khỏi hàng đợi và các consumer khác không nhận được nữa.
- **Chuyện gì xảy ra nếu cho `Notification.Worker` nghe chung `edusubmit.grading.jobs` với `Grading.Worker`:** Hai worker sẽ **chia nhau** các thông điệp trong hàng đợi thay vì cùng nhận đủ. Những bài nộp mà `Notification.Worker` nhận được chỉ bị ghi log thông báo rồi `ACK`, dẫn tới **`Grading.Worker` không bao giờ nhận được các bài đó để chấm điểm** (mất việc chấm bài).
- **Phân biệt hai trường hợp sử dụng:**
  - *Nhiều bản sao cùng vai trò* (ví dụ 2–3 tiến trình `Grading.Worker` cùng nghe `edusubmit.grading.jobs` với `prefetch = 1`): **đúng thiết kế**, giúp chia tải (load balancing) và tăng thông lượng xử lý song song.
  - *Nhiều dịch vụ khác vai trò* (`Grading.Worker` chấm bài và `Notification.Worker` gửi thông báo): **sai thiết kế** nếu dùng chung một queue vì dịch vụ này sẽ lấy mất thông điệp của dịch vụ kia.
- **Giải pháp đúng:** Tách **mỗi dịch vụ dùng một hàng đợi riêng** và kết nối qua **Fanout Exchange** (hoặc **Topic Exchange**). Khi đó mỗi sự kiện publish lên exchange sẽ được sao chép vào từng queue riêng (ví dụ `edusubmit.grading.jobs` cho dịch vụ chấm bài và `edusubmit.notifications` cho dịch vụ thông báo), hoặc `Grading.Worker` chấm xong sẽ publish sự kiện `SubmissionGraded` lên exchange để `Notification.Worker` đọc từ queue riêng của nó.

## Phá thử EduSubmit (trang 59)

Bốn ca phá thử chính (**PT1 – PT4**) dùng các request tương ứng trong [requests.http](AsyncQueueSubmissionSystem/requests.http). Ảnh trong thư mục `anh/` ghi lại request và phản hồi HTTP thực tế từ `Submission.Api`.

| Mã | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|---|
| **PT1** | POST thiếu `answerText` | `400 Bad Request`, không tạo job | `400 Bad Request`: `{"error":"studentId va answerText la bat buoc."}` | BT1 kiểm tra `studentId` và `answerText` trước khi cấp `submissionId` và publish, tránh đẩy job rỗng vào hàng đợi. | ![PT1](anh/PT1.png) |
| **PT2** | POST JSON sai cú pháp `{ abc` | `400 Bad Request`, không vào queue | `400 Bad Request` | Minimal API không parse được JSON body nên dừng ngay ở lớp binding, handler không chạy và không gửi gì lên RabbitMQ. | ![PT2](anh/PT2.png) |
| **PT3** | POST `priority = 9` (ngoài khoảng 1–3) | `400 Bad Request`, không vào queue | `400 Bad Request`: `{"error":"priority chi nhan gia tri tu 1 den 3."}` | BT1 chặn giá trị `priority` không hợp lệ ở cửa vào API trước khi tạo bài và publish. | ![PT3](anh/PT3.png) |
| **PT4** | GET `/api/submissions/9999` (mã không tồn tại) | `404 Not Found` | `404 Not Found` | Mã `9999` không tồn tại trong `SubmissionStore` của API. | ![PT4](anh/PT4.png) |

**Các ca phá thử bổ sung (đối chiếu hành vi RabbitMQ/consumer theo giáo trình trang 59–62):**
- **Tắt RabbitMQ rồi POST hợp lệ:** API trả lỗi `500` (`BrokerUnreachableException`) do không kết nối được broker, đồng thời `store.Remove(submissionId)` thu hồi mã bài vừa tạo.
- **Cho `Notification.Worker` nghe cùng queue `edusubmit.grading.jobs`:** Các worker chia nhau job theo cơ chế competing consumers nên một số bài không tới được `Grading.Worker`; cần dùng fanout/topic exchange và queue riêng cho từng dịch vụ như đã phân tích ở Câu 3.
