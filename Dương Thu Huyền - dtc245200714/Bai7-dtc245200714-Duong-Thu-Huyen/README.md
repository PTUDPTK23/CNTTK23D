# Bài 7 — Event-driven và Pub/Sub với RabbitMQ

**Sinh viên:** Dương Thu Huyền  
**MSSV:** dtc245200714  
**Môn:** Phát triển ứng dụng phân tán

## Nội dung

- `PubSubDemo` gồm publisher, subscriber và hợp đồng. Topic exchange định tuyến theo mẫu, mỗi subscriber có một queue riêng.
- `EventDrivenNotificationSystem` gồm API nhận bài, worker chấm, Notification API, SignalR client và Analytics.Worker.
- Hợp đồng và tên queue, exchange, routing key nằm trong thư viện dùng chung.
- `anh/` chứa ảnh mã nguồn theo bước. Các ảnh này được tạo từ mã nguồn hiện tại bằng `tools/render_code_images.py`.

## Chuẩn bị

Cần .NET SDK 10 và Docker Desktop có thể chạy RabbitMQ. Từ thư mục gốc:

```powershell
docker compose up -d
dotnet build .\PubSubDemo\PubSubDemo.slnx
dotnet build .\EventDrivenNotificationSystem\EventDrivenNotificationSystem.slnx
```

RabbitMQ Management ở http://localhost:15672, tài khoản lab `guest` và `guest`. Container có hostname `rmq-dtc245200714`. Cổng AMQP là 5672.

## PubSubDemo

Mở ba terminal tại thư mục gốc rồi chạy lần lượt:

```powershell
dotnet run --project .\PubSubDemo\src\EventSubscriber -- "order.*"
dotnet run --project .\PubSubDemo\src\EventSubscriber -- "user.*"
dotnet run --project .\PubSubDemo\src\EventSubscriber -- "#"
```

Terminal thứ tư phát 5 sự kiện

```powershell
dotnet run --project .\PubSubDemo\src\EventPublisher
```

Mong đợi `order.*` nhận 3, `user.*` nhận 2, `#` nhận 5. Xem tab Exchanges → demo.events → Bindings để thấy ba đăng ký. Thử thêm

```powershell
dotnet run --project .\PubSubDemo\src\EventPublisher -- dup
dotnet run --project .\PubSubDemo\src\EventPublisher -- v2
dotnet run --project .\PubSubDemo\src\EventPublisher -- order.created.v2
```

`dup` gửi hai lần cùng EventId, subscriber ghi “Bo qua trung lap”. `v2` thêm trường Priority, hợp đồng cũ vẫn đọc được. Có thể truyền routing key và số lượng, ví dụ `order.created 3`.

## EduSubmit 7.3

Chạy Notification.Api và Analytics.Worker trước để queue bền được bind, sau đó mở các terminal còn lại

```powershell
dotnet run --project .\EventDrivenNotificationSystem\src\Notification.Api
dotnet run --project .\EventDrivenNotificationSystem\src\Analytics.Worker
dotnet run --project .\EventDrivenNotificationSystem\src\Submission.Api
dotnet run --project .\EventDrivenNotificationSystem\src\Grading.Worker
dotnet run --project .\EventDrivenNotificationSystem\src\Submission.RealtimeClient
```

API ở cổng 5200, Notification API ở 5300. Client nộp bài qua HTTP, theo dõi nhóm SignalR của mã bài và chờ tối đa 15 giây. Mã đầu tiên khi API mới khởi động là `71401` vì 4 số cuối MSSV nhân 100 rồi cộng 1. `requests.http` có 8 ca. Nếu đã gửi thêm bài, cập nhật `@id` theo phản hồi 202.

```mermaid
sequenceDiagram
    participant C as RealtimeClient
    participant A as Submission.Api
    participant Q as RabbitMQ job queue
    participant W as Grading.Worker
    participant E as Topic exchange
    participant N as Notification.Api
    participant T as Analytics.Worker
    C->>A: POST bài nộp
    A->>Q: GradingJobMessage
    A->>E: submission.received
    A-->>C: 202 + submissionId
    C->>N: WatchSubmission(id)
    Q->>W: Job
    W->>E: submission.graded
    W->>Q: ACK job
    E->>N: Queue thông báo
    E->>T: Queue thống kê
    N-->>C: SignalR SubmissionGraded
```

Notification API lưu thông báo trong RAM và ghi mỗi dòng vào `notifications.jsonl` tại thư mục chạy. Worker phát sự kiện trước khi ACK job. Notification chỉ ACK sau khi ghi và gửi SignalR. Analytics đếm sự kiện theo routing key và bỏ qua cặp loại sự kiện, mã bài đã thấy trong phiên chạy.

## Ba câu giải thích

1. **Sự kiện và yêu cầu.** Job yêu cầu một worker chấm bài. `submission.graded` thông báo việc đã xảy ra và chứa điểm. Worker chỉ biết exchange, routing key, không gọi HTTP tới Notification API. Với bài `71401`, luồng là API → job → worker → topic → queue thông báo → SignalR.
2. **Queue riêng.** Các consumer chung queue chia việc như Bài 6. Queue riêng nhận bản sao khi binding khớp. Với 5 sự kiện mẫu, kỳ vọng lần lượt 3, 2, 5 cho `order.*`, `user.*`, `#`; `order.#` còn nhận `order.created.v2`.
3. **Phát trước, ACK sau.** Nếu worker dừng sau khi phát và trước ACK, job có thể được giao lại. Subscriber cần xử lý trùng theo mã sự kiện hoặc mã nghiệp vụ. Demo dùng bộ nhớ, dữ liệu này mất khi tiến trình dừng.

## Phá thử

Các dòng sau là dự đoán và kết quả mong đợi để đối chiếu khi chạy. Ảnh màn hình runtime cần được chụp từ phiên chạy trên máy có Docker.

| Ca | Thao tác và dự đoán | Kết quả mong đợi | Giải thích |
|---|---|---|---|
| PT1 | Thêm subscriber `order.#`, phát `order.created.v2` | `order.*` không nhận, `order.#` và `#` nhận | `*` khớp một từ, `#` khớp không hoặc nhiều từ |
| PT2 | Dừng Notification.Api, nộp 2 bài rồi bật lại | Queue thông báo Ready 2, Consumers 0, sau đó nhận 2 | Queue durable giữ sự kiện sau khi dịch vụ dừng |
| PT3 | Chạy worker với `GRADING_ROUTING_KEY=submission.grade` | Worker in đã phát, client hết 15 giây | Không có binding khớp nên sự kiện bị bỏ khi mandatory=false |
| PT4 | Phát `dup`, sau đó đặt `DEMO_SKIP_DEDUPLICATION=1` và phát lại | Lần đầu bỏ qua bản trùng, lần sau in hai lần | Giao ít nhất một lần cần xử lý có tính lặp an toàn |

Lệnh PT3 và PT4 trong PowerShell, đặt biến ở đúng terminal rồi xóa sau khi xong

```powershell
$env:GRADING_ROUTING_KEY="submission.grade"
dotnet run --project .\EventDrivenNotificationSystem\src\Grading.Worker
Remove-Item Env:GRADING_ROUTING_KEY

$env:DEMO_SKIP_DEDUPLICATION="1"
dotnet run --project .\PubSubDemo\src\EventSubscriber -- "order.*"
# Terminal khác
dotnet run --project .\PubSubDemo\src\EventPublisher -- dup
Remove-Item Env:DEMO_SKIP_DEDUPLICATION
```

## Bài tập mở rộng

Analytics.Worker đăng ký queue riêng `edusubmit.analytics.submission-events` với mẫu `submission.*`. API phát `submission.received`, worker phát `submission.graded`, Analytics đếm cả hai. Notification ghi JSONL bằng `File.AppendAllTextAsync`. Khi ghi lỗi, consumer NACK không requeue để tránh lặp vô hạn; hệ thống thực tế nên có dead-letter queue và giám sát lỗi.

## Ảnh mã nguồn theo bước

| Bước | Tệp ảnh |
|---|---|
| Hợp đồng và MSSV | [01](anh/code-01-contracts.png) |
| Publisher topic | [02](anh/code-02-publisher.png) |
| Subscriber, binding và ACK | [03](anh/code-03-subscriber.png) |
| Hợp đồng EduSubmit | [04](anh/code-04-edu-contracts.png) |
| API nhận bài và publish | [05](anh/code-05-api.png) |
| Worker phát trước ACK | [06](anh/code-06-worker.png) |
| Notification và SignalR | [07](anh/code-07-notification.png) |
| Realtime client | [08](anh/code-08-client.png) |
| Analytics | [09](anh/code-09-analytics.png) |
| HTTP requests | [10](anh/code-10-http.png) |

Ảnh runtime B1–B6, PT1–PT4 cần chụp từ màn hình đang chạy để thể hiện giờ, MSSV và kết quả thực tế. Xem [hướng dẫn chụp](anh/README.md). Kết quả build đã kiểm tra trên môi trường tạo bài. Docker chưa có trên máy này nên các ca RabbitMQ và SignalR chưa được xác nhận bằng lần chạy thật.

## Dừng

Dừng các chương trình bằng Ctrl+C. Khi hoàn tất có thể chạy `docker compose down`.

