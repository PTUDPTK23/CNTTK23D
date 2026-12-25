# BÁO CÁO THỰC HÀNH BÀI 7 – EVENT-DRIVEN VÀ PUB/SUB VỚI RABBITMQ (PI 7.2 – 7.3)
# Vũ Duy Linh - DTC245200402 - CNTT K23D

## A. Giới thiệu

- **Họ tên sinh viên:** Vũ Duy Linh
- **MSSV:** `DTC245200402` (mã trong mã nguồn: `dtc245200402`, 4 số cuối: `0402`)
- **Lớp:** CNTT K23D
- **Tên bài thực hành:** Bài 7 – Event-driven và Pub/Sub với RabbitMQ (gồm Phần 2: `PubSubDemo` – PI 7.2 và Phần 3: `EduSubmit 7.3` / `EventDrivenNotificationSystem` – PI 7.3).
- **Quy ước định danh theo MSSV:**
  - `StudentInfo.Mssv`: `dtc245200402`
  - RabbitMQ hostname / node: `rmq-dtc245200402` (`rabbit@rmq-dtc245200402`)
  - Tiền tố mã sự kiện (`PubSubDemo`): `EVT-0402-`
  - `SubmissionIdBase` (`EduSubmit 7.3`): `0402 * 100 = 40200` → **Mã bài nộp đầu tiên:** `40201`
- **Mục tiêu:**
  - Hiểu và triển khai mô hình **Publish/Subscribe (Pub/Sub)** với **Topic Exchange** trên RabbitMQ (`demo.events`, `edusubmit.submission.events`).
  - Phân biệt **Direct Queue (lệnh / công việc)** và **Exchange + Routing Key (sự kiện)**, hiểu rõ quy tắc wildcard `*` (đúng 1 từ) và `#` (0 hoặc nhiều từ).
  - Cài đặt cơ chế **chống trùng lặp thông điệp (Idempotency)** ở Subscriber bằng `ConcurrentDictionary`.
  - Tách luồng thông báo sang dịch vụ độc lập `Notification.Api`, kết hợp **RabbitMQ Event Bus** và **ASP.NET Core SignalR** để đẩy kết quả chấm bài thời gian thực cho máy khách.
- **Kiến trúc tổng quát:**
  - **Phần 2 (`PubSubDemo`):** `EventPublisher` → Topic Exchange `demo.events` → định tuyến theo routing key (`order.*`, `user.*`, `#`, `order.#`) tới các hàng đợi riêng của từng `EventSubscriber` (`demo.subscriber.*`).
  - **Phần 3 (`EduSubmit 7.3`):**

```text
Submission.RealtimeClient
   │  1. POST /api/submissions (202 Accepted)
   ▼
Submission.Api (:5200) ──► Queue: edusubmit.grading.jobs
                                  │
                                  ▼
                           Grading.Worker (chấm 2s)
                                  │  2. Publish: submission.graded
                                  ▼
                   Topic Exchange: edusubmit.submission.events
                                  │
                                  ▼
              Queue: edusubmit.notifications.submission-graded
                                  │
                                  ▼
                  Notification.Api (:5300) ──► REST GET /notifications
                                  │  3. SignalR Group submission:{id}
                                  ▼
                        Submission.RealtimeClient
```

> **Tài liệu đối chiếu:** Báo cáo đã được đối chiếu trực tiếp với tài liệu gốc *Bài 7 – Viết code từng bước và kịch bản test (TS. Dương Thu Mây)*, mã nguồn thực tế, cấu hình dự án, kết quả build và toàn bộ 12 ảnh minh chứng trong thư mục `anh/`.

---

## B. Môi trường thực hành

Thông tin môi trường được xác nhận trực tiếp từ máy thực hành, file `.csproj`, `project.assets.json` và ảnh chụp màn hình:

| Thành phần | Phiên bản / Cấu hình thực tế | Nguồn xác nhận |
| :--- | :--- | :--- |
| **.NET SDK** | `10.0.404` (trên máy có `10.0.202` và `10.0.404`), Target Framework `net10.0` | `dotnet --list-sdks`, các file `.csproj` |
| **RabbitMQ & Docker** | RabbitMQ `3.13.7` / Erlang `26.2.5.16`, container Docker `edusubmit-rabbitmq`, hostname `rmq-dtc245200402` | Ảnh `anh/B1.png`, `anh/B3.png`, `anh/B5.png` |
| **RabbitMQ.Client** | `7.2.2` | `EventPublisher.csproj`, `EventSubscriber.csproj`, `Submission.Api.csproj`, `Grading.Worker.csproj`, `Notification.Api.csproj` và `obj/project.assets.json` |
| **Microsoft.AspNetCore.SignalR.Client** | `10.0.15` | `Submission.RealtimeClient.csproj` và `obj/project.assets.json` |
| **Git** | `2.55.0.windows.4` | `git --version` |
| **Cổng kết nối** | `5672` (AMQP), `15672` (RabbitMQ Management UI), `5200` (`Submission.Api`), `5300` (`Notification.Api`) | `launchSettings.json`, `requests.http`, ảnh `anh/B1.png`, `anh/B3.png`, `anh/B6.png`, `anh/PT7.png` |
| **Công cụ phát triển** | Visual Studio Code, PowerShell, VS Code REST Client | Ảnh minh chứng |

### Khởi chạy RabbitMQ (Phần 1 – Chuẩn bị môi trường)

```powershell
docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200402 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

Kết quả quan sát trong `anh/B1.png`: node khởi chạy với tên `rabbit@rmq-dtc245200402`, thư mục dữ liệu `/var/lib/rabbitmq/mnesia/rabbit@rmq-dtc245200402`, bộ nhớ high watermark `3139 MiB`.

![Khởi chạy RabbitMQ container rmq-dtc245200402](anh/B1.png)

### Cây thư mục dự án `D:\Code_demo\Bai7`

```text
Bai7/
├── README.md
├── .gitignore
├── anh/                                # 14 ảnh minh chứng thực tế
│   ├── B1.png
│   ├── B2.png
│   ├── B3.png
│   ├── B4.png
│   ├── B5.png
│   ├── B6.png
│   ├── CD1.png                         # Chạy đúng 4 terminal EduSubmit 7.3 (nhận SignalR thành công)
│   ├── CD2.png                         # RabbitMQ Overview: Ready=0, Unacked=0, Total=0
│   ├── PT1.png
│   ├── PT2a.png
│   ├── PT2b.png
│   ├── PT4a.png
│   ├── PT4b.png
│   └── PT7.png                         # (Nội dung thực tế: ảnh kiểm thử PT3)
├── PubSubDemo/
│   ├── .gitignore
│   ├── PubSubDemo.slnx
│   └── src/
│       ├── EventContracts/
│       │   ├── EventContracts.csproj
│       │   ├── EventContracts.cs       # Topic Exchange, RoutingKeys, DemoEvent
│       │   └── StudentInfo.cs          # dtc245200402, Last4 = 0402
│       ├── EventPublisher/
│       │   ├── EventPublisher.csproj   # RabbitMQ.Client 7.2.2
│       │   └── Program.cs              # Chế độ all / dup / v2 / custom routing key
│       └── EventSubscriber/
│           ├── EventSubscriber.csproj  # RabbitMQ.Client 7.2.2
│           └── Program.cs              # Queue bind pattern, ACK/NACK, chống trùng EventId
├── EventDrivenNotificationSystem/
│   ├── .gitignore
│   ├── EventDrivenNotificationSystem.slnx
│   ├── requests.http                   # 8 ca kiểm thử REST API (ID 40201)
│   └── src/
│       ├── EduSubmit.Contracts/
│       │   ├── EduSubmit.Contracts.csproj
│       │   ├── Messages.cs             # MessagingNames + 6 record hợp đồng
│       │   └── StudentInfo.cs          # dtc245200402, SubmissionIdBase = 40200
│       ├── Submission.Api/
│       │   ├── Submission.Api.csproj   # RabbitMQ.Client 7.2.2
│       │   ├── Program.cs              # Minimal API (:5200), đẩy job vào edusubmit.grading.jobs
│       │   ├── appsettings.json
│       │   ├── appsettings.Development.json
│       │   └── Properties/launchSettings.json
│       ├── Grading.Worker/
│       │   ├── Grading.Worker.csproj   # RabbitMQ.Client 7.2.2
│       │   └── Program.cs              # Nhận job, chấm điểm 2s, phát submission.graded rồi ACK
│       ├── Notification.Api/
│       │   ├── Notification.Api.csproj # RabbitMQ.Client 7.2.2
│       │   ├── Program.cs              # BackgroundService + SignalR Hub (:5300)
│       │   ├── appsettings.json
│       │   ├── appsettings.Development.json
│       │   └── Properties/launchSettings.json
│       └── Submission.RealtimeClient/
│           ├── Submission.RealtimeClient.csproj # Microsoft.AspNetCore.SignalR.Client 10.0.15
│           └── Program.cs              # Kết nối SignalR, nộp bài, WatchSubmission, chờ 15s
└── src/                                # Thư mục mẫu dư thừa ở gốc (Class1.cs, Hello World) - giữ nguyên không xóa
    ├── EventContracts/
    └── EventSubscriber/
```

---

## C. Phần 2 – PubSubDemo (PI 7.2)

### 1. Mục tiêu và kiến trúc
Minh họa mô hình Publish/Subscribe bằng Topic Exchange `demo.events` (`durable: true`). Publisher phát sự kiện kèm routing key mà không cần biết có bao nhiêu Subscriber đang nghe; mỗi Subscriber tự tạo hàng đợi độc quyền (`exclusive: true`, `autoDelete: true`), bind theo mẫu (`order.*`, `user.*`, `#`, `order.#`), xử lý chống trùng lặp theo `EventId` và xác nhận `ACK` thủ công.

### 2. Đối chiếu các bước (Bước 1 – Bước 7)

| Bước | Nội dung | File thực hiện | Trạng thái |
| :--- | :--- | :--- | :--- |
| Bước 1 | Tạo solution `PubSubDemo.slnx` gồm 3 project | [PubSubDemo.slnx](PubSubDemo/PubSubDemo.slnx) | Đã hoàn thành |
| Bước 2 | Định nghĩa hợp đồng sự kiện và MSSV | [EventContracts.cs](PubSubDemo/src/EventContracts/EventContracts.cs), [StudentInfo.cs](PubSubDemo/src/EventContracts/StudentInfo.cs) | Đã hoàn thành |
| Bước 3 | Publisher khai báo Topic Exchange `demo.events` | [EventPublisher/Program.cs](PubSubDemo/src/EventPublisher/Program.cs#L24-L30) | Đã hoàn thành |
| Bước 4 | Publisher phát 5 sự kiện (`order.*`, `user.*`) | [EventPublisher/Program.cs](PubSubDemo/src/EventPublisher/Program.cs#L32-L47) | Đã hoàn thành |
| Bước 5 | Subscriber tạo hàng đợi riêng và bind pattern | [EventSubscriber/Program.cs](PubSubDemo/src/EventSubscriber/Program.cs#L30-L46) | Đã hoàn thành |
| Bước 6 | Subscriber nhận tin, delay 500ms, `BasicAckAsync` / `BasicNackAsync` | [EventSubscriber/Program.cs](PubSubDemo/src/EventSubscriber/Program.cs#L58-L103) | Đã hoàn thành |
| Bước 7 | Chống trùng lặp (`ConcurrentDictionary`) và các chế độ phát (`all`, `dup`, `v2`, routing key tùy chỉnh) | [EventPublisher/Program.cs](PubSubDemo/src/EventPublisher/Program.cs#L36-L85), [EventSubscriber/Program.cs](PubSubDemo/src/EventSubscriber/Program.cs#L54-L87) | Đã hoàn thành |

### 3. Mã nguồn chính

- **[StudentInfo.cs](PubSubDemo/src/EventContracts/StudentInfo.cs):**
```csharp
public static class StudentInfo
{
    public const string Mssv = "dtc245200402";
    public static string Last4 => Mssv[^4..];
    public static string Tag => $"[{Mssv}]";
}
```

- **[EventContracts.cs](PubSubDemo/src/EventContracts/EventContracts.cs):**
  - `EventNames.Exchange = "demo.events"`
  - `RoutingKeys`: `order.created`, `order.paid`, `order.shipped`, `user.registered`, `user.updated`
  - Record `DemoEvent(string EventId, string EventType, string Message, string Version, DateTimeOffset Timestamp)`

- **[EventPublisher/Program.cs](PubSubDemo/src/EventPublisher/Program.cs):**
  - Đọc biến môi trường `RabbitMQ__HostName` (mặc định `"localhost"`).
  - Khai báo `demo.events` kiểu `ExchangeType.Topic`, `durable: true`, `autoDelete: false`.
  - Tạo `EventId` theo mẫu `EVT-0402-<6 ký tự GUID>`:
    ```csharp
    string NextId() => $"EVT-{StudentInfo.Last4}-{Guid.NewGuid().ToString("N")[..6]}";
    ```
  - Hỗ trợ 4 chế độ dòng lệnh: `all` (mặc định, phát đủ 5 routing key), `dup` (phát 2 lần cùng `EventId` cho `order.paid`), `v2` (phát bản 2.0 có thêm trường `Priority = "High"`), và chế độ mặc định `<routingKey> [count]`.
  - *(Lưu ý kỹ thuật: chế độ `v2` đã có sẵn trong code nhưng chưa có ảnh minh chứng chạy riêng.)*

- **Câu hỏi kiểm tra ca `P4-3` – *5 sự kiện vừa phát đi đâu khi chưa có Subscriber nào?***
  - **Trả lời:** Bị **mất hẳn**. Exchange trong RabbitMQ **không lưu trữ thông điệp**; nó chỉ chép tin sang các hàng đợi đã `bind`. Khi chưa có Subscriber nào tạo hàng đợi và đăng ký (`bind`) vào `demo.events` (và `mandatory: false`), 5 sự kiện vừa phát bị RabbitMQ bỏ luôn mà không báo lỗi. Đây là điểm khác biệt lớn nhất so với Bài 6 (hàng đợi giữ tin chờ worker nhận).

- **[EventSubscriber/Program.cs](PubSubDemo/src/EventSubscriber/Program.cs):**
  - Đặt tên hàng đợi theo pattern: `demo.subscriber.{pattern.Replace("*", "star").Replace("#", "hash")}`.
  - Khai báo `durable: false, exclusive: true, autoDelete: true`, sau đó `QueueBindAsync` tới `demo.events`.
  - Chống trùng lặp trong bộ nhớ:
    ```csharp
    var processedIds = new ConcurrentDictionary<string, byte>();
    if (!processedIds.TryAdd(evt.EventId, 0))
    {
        Console.WriteLine($"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] Bo qua trung lap: {evt.EventId}");
        await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
        return;
    }
    ```
  - Lưu ý: khi `evt is null`, gọi `BasicNackAsync(..., requeue: false)` để bỏ thông điệp không hợp lệ. Sau khi nhận bình thường, chờ `500ms` rồi gọi `BasicAckAsync`.

### 4. Kết quả chạy thực tế và ảnh minh chứng

Chạy đồng thời 3 Subscriber với pattern `order.*`, `user.*`, `#`, sau đó chạy `EventPublisher` (chế độ `all`):

- `EventPublisher` phát 5 sự kiện: `EVT-0402-c4c4ae` (`order.created`, 155 byte), `EVT-0402-b85f2c` (`order.paid`, 149 byte), `EVT-0402-87fb9b` (`order.shipped`, 155 byte), `EVT-0402-29a389` (`user.registered`, 159 byte), `EVT-0402-398610` (`user.updated`, 153 byte).
- `demo.subscriber.order.star` (`order.*`): nhận **3** sự kiện đơn hàng.
- `demo.subscriber.user.star` (`user.*`): nhận **2** sự kiện người dùng.
- `demo.subscriber.hash` (`#`): nhận đủ **5** sự kiện.

![Kết quả chạy 3 EventSubscriber và EventPublisher](anh/B2.png)

Giao diện RabbitMQ Management UI (tab Exchanges → `demo.events`) xác nhận kiểu `topic`, `durable: true` và đầy đủ 3 binding: `demo.subscriber.hash` (`#`), `demo.subscriber.order.star` (`order.*`), `demo.subscriber.user.star` (`user.*`).

![Exchange demo.events và các binding trên Management UI](anh/B3.png)

---

## D. Phần 3 – EduSubmit 7.3 (`EventDrivenNotificationSystem` – PI 7.3)

### 1. Mục tiêu và luồng xử lý
Xây dựng hệ thống nộp – chấm – thông báo sự kiện bất đồng bộ gồm 5 project trong [EventDrivenNotificationSystem.slnx](EventDrivenNotificationSystem/EventDrivenNotificationSystem.slnx):
- `Submission.Api` (`http://localhost:5200`): nhận bài nộp `POST /api/submissions`, tạo `submissionId` bắt đầu từ `40201`, lưu trạng thái `"Processing"`, đẩy `GradingJobMessage` vào queue `edusubmit.grading.jobs` (default exchange) và trả về `HTTP 202 Accepted`.
- `Grading.Worker`: lắng nghe `edusubmit.grading.jobs`, chấm điểm theo độ dài `AnswerText` (`>=80` → `10`, `>=40` → `8`, `>=12` → `6`, còn lại `3`), giả lập thời gian chấm `2 giây`, **phát sự kiện `SubmissionGradedEvent`** lên Topic Exchange `edusubmit.submission.events` với routing key `submission.graded` **trước rồi mới `BasicAckAsync` job**.
- `Notification.Api` (`http://localhost:5300`): chạy `RabbitMqGradedEventSubscriber` (`BackgroundService`) nghe queue bền vững `edusubmit.notifications.submission-graded`, lưu kết quả vào `NotificationStore`, đẩy thông báo `"SubmissionGraded"` vào SignalR Group `submission:{submissionId}` tại `/hubs/submissions`, rồi mới `BasicAckAsync`.
- `Submission.RealtimeClient`: kết nối SignalR tới `Notification.Api`, gửi bài lên `Submission.Api`, gọi `WatchSubmission(submissionId)` và chờ tối đa 15 giây để nhận thông báo `SubmissionGraded`.

### 2. Đối chiếu các bước (Bước 1 – Bước 9)

| Bước | Nội dung | File thực hiện | Trạng thái |
| :--- | :--- | :--- | :--- |
| Bước 1 | Tạo solution `EventDrivenNotificationSystem.slnx` gồm 5 project | [EventDrivenNotificationSystem.slnx](EventDrivenNotificationSystem/EventDrivenNotificationSystem.slnx) | Đã hoàn thành |
| Bước 2 | Hợp đồng `MessagingNames`, 6 record và `StudentInfo` (`SubmissionIdBase = 40200`) | [Messages.cs](EventDrivenNotificationSystem/src/EduSubmit.Contracts/Messages.cs), [StudentInfo.cs](EventDrivenNotificationSystem/src/EduSubmit.Contracts/StudentInfo.cs) | Đã hoàn thành |
| Bước 3 | `Submission.Api` (Minimal API cổng `5200`, publish job) | [Submission.Api/Program.cs](EventDrivenNotificationSystem/src/Submission.Api/Program.cs), [launchSettings.json](EventDrivenNotificationSystem/src/Submission.Api/Properties/launchSettings.json) | Đã hoàn thành |
| Bước 4 | `Grading.Worker` nhận và chấm bài | [Grading.Worker/Program.cs](EventDrivenNotificationSystem/src/Grading.Worker/Program.cs#L56-L102) | Đã hoàn thành |
| Bước 5 | `Grading.Worker` phát sự kiện `submission.graded` rồi ACK | [Grading.Worker/Program.cs](EventDrivenNotificationSystem/src/Grading.Worker/Program.cs#L91-L152) | Đã hoàn thành |
| Bước 6 | `Notification.Api` nhận sự kiện và cung cấp REST API | [Notification.Api/Program.cs](EventDrivenNotificationSystem/src/Notification.Api/Program.cs#L39-L246) | Đã hoàn thành |
| Bước 7 | `Notification.Api` tích hợp SignalR Hub `/hubs/submissions` | [Notification.Api/Program.cs](EventDrivenNotificationSystem/src/Notification.Api/Program.cs#L54-L90) | Đã hoàn thành |
| Bước 8 | `Submission.RealtimeClient` kết nối SignalR, nộp bài, theo dõi nhóm | [Submission.RealtimeClient/Program.cs](EventDrivenNotificationSystem/src/Submission.RealtimeClient/Program.cs) | Đã hoàn thành (`anh/CD1.png`) |
| Bước 9 | File `requests.http` kiểm thử 8 ca | [requests.http](EventDrivenNotificationSystem/requests.http) | File đã đầy đủ; có ảnh chụp ca 5 (`anh/B6.png`) |

> **Lưu ý nhỏ khi đối chiếu PDF (Bước 1 & Bước 7):** Hai tệp `appsettings.json` hiện chưa khai báo khối `"RabbitMq": { "HostName": "localhost" }` (mã nguồn vẫn chạy bình thường nhờ giá trị mặc định `?? "localhost"`), và `requests.http` chưa thêm ca 9 tùy chọn (`POST {{noti}}/hubs/submissions/negotiate?negotiateVersion=1`).

- **Câu hỏi để nghĩ (Bước 4 – `Grading.Worker`) – *Worker chấm xong rồi, ai báo cho sinh viên?***
  - **Cách một khối / gọi trực tiếp:** `Grading.Worker` gọi thẳng HTTP/gRPC tới `Notification.Api`. Cách này làm hai dịch vụ phụ thuộc chặt vào nhau: nếu `Notification.Api` tắt hoặc đổi địa chỉ, worker sẽ lỗi.
  - **Cách Bài 7 (event-driven / pub/sub):** `Grading.Worker` **không gọi trực tiếp** `Notification.Api` và không biết dịch vụ thông báo tồn tại. Worker chỉ **phát sự kiện `submission.graded`** lên Topic Exchange `edusubmit.submission.events` **trước rồi mới `ACK` job**; dịch vụ nào quan tâm (`Notification.Api`, hoặc các dịch vụ mở rộng như `Analytics.Worker`, `Submission.Api`...) sẽ tự tạo hàng đợi riêng, `bind` vào exchange và tự xử lý. *(Phát sự kiện trước, `ACK` sau để nếu worker sập ở giữa thì job được giao lại thay vì mất kết quả.)*

### 3. Bảng tên hàng đợi / exchange / routing key

| Hằng số (`MessagingNames`) | Giá trị | Thuộc tính |
| :--- | :--- | :--- |
| `GradingQueue` | `edusubmit.grading.jobs` | `durable: true`, `exclusive: false`, `autoDelete: false` |
| `SubmissionEventsExchange` | `edusubmit.submission.events` | `Topic`, `durable: true`, `autoDelete: false` |
| `SubmissionGradedRoutingKey` | `submission.graded` | Routing key sự kiện chấm xong |
| `NotificationQueue` | `edusubmit.notifications.submission-graded` | `durable: true`, `exclusive: false`, `autoDelete: false` |

### 4. Ảnh minh chứng và quan sát thực tế

- **Chạy end-to-end lần đầu (`anh/B4.png`):**
  - `Submission.Api` ở ảnh này đang lắng nghe tại cổng `5195` (sau đó `launchSettings.json` đã được cập nhật về `5200`).
  - `Grading.Worker` chấm bài `40201` lúc `10:00:35` (`score=8`) và phát `submission.graded`.
  - `Notification.Api` nhận sự kiện `submission 40201 score=8 -> da gui SignalR nhom submission:40201`.
  - `Submission.RealtimeClient` kết nối tới `http://localhost:5300/hubs/submissions`, nộp bài `40201` lúc `10:00:33`, gọi `WatchSubmission`, nhưng chờ hết 15 giây báo **`Qua thoi gian cho thong bao SubmissionGraded.`** (nguyên nhân làm rõ qua ảnh `anh/B5.png` bên dưới).

![Chạy đồng thời 4 tiến trình EduSubmit 7.3](anh/B4.png)

- **Kiểm tra Connections trên RabbitMQ Management UI (`anh/B5.png`):**
  Hiển thị 3 kết nối đang mở: `Grading.Worker-dtc245200402` (1 kết nối) và **2 kết nối `Notification.Api-dtc245200402`** (`172.17.0.1:51224` và `172.17.0.1:58552`). Trong `anh/B4.png`, log của `Notification.Api` hiển thị gửi SignalR nhưng **không có** dòng `Ket noi ... theo doi submission:40201` ngay trước đó — chứng tỏ có tiến trình `Notification.Api` thứ hai (cũ/khác) đang cùng tiêu thụ hàng đợi hoặc Client đang gắn vào kết nối SignalR khác với tiến trình nhận event.

![Ba kết nối RabbitMQ cho thấy có hai tiến trình Notification.Api chạy song song](anh/B5.png)

- **Kiểm thử REST API bằng `requests.http` (`anh/B6.png`):**
  Đường dẫn: [requests.http](EventDrivenNotificationSystem/requests.http). Ảnh `anh/B6.png` ghi nhận kết quả **ca 5** (`GET http://localhost:5300/api/submissions/40201/notifications`):
  - Mã trạng thái: `HTTP/1.1 200 OK` (`12ms`)
  - Body JSON:
    ```json
    {
      "submissionId": 40201,
      "studentId": "dtc245200402",
      "score": 8,
      "status": "Graded",
      "gradedAt": "2026-12-25T03:31:29.7322986+00:00"
    }
    ```

![Kết quả ca 5 trong requests.http trả về HTTP 200 Graded](anh/B6.png)

- **Chạy end-to-end thành công (`anh/CD1.png`) và trạng thái RabbitMQ sau khi xử lý (`anh/CD2.png`):**
  - `anh/CD1.png`: 4 terminal chạy đồng thời **chỉ 1 tiến trình mỗi dịch vụ**:
    - `Submission.Api`: `[dtc245200402] Nhan bai 40201, da day job vao hang doi`.
    - `Notification.Api`: `Ket noi oSYR-N-TqBDu6eWfTSEj3w theo doi submission:40201` và `Nhan event submission.graded: submission 40201 score=8 -> da gui SignalR nhom submission:40201`.
    - `Grading.Worker`: `[11:33:00] Da cham submission 40201: score=8. Da phat event submission.graded.`
    - `Submission.RealtimeClient`: nộp `40201` lúc `11:32:58`, **nhận SignalR thành công lúc `11:33:00`** (~2 giây): `[dtc245200402] [11:33:00] SignalR: submission 40201 da cham xong, score=8`.
  - `anh/CD2.png`: Trang **Overview** của RabbitMQ Management UI (`rabbit@rmq-dtc245200402`) hiển thị `Queued messages`: **`Ready = 0`**, **`Unacked = 0`**, **`Total = 0`**; `Global counts`: `Connections: 3`, `Channels: 3`, `Exchanges: 9`, `Queues: 3`, `Consumers: 3`.

![Chạy đúng 4 terminal EduSubmit 7.3 nhận SignalR thành công](anh/CD1.png)

![RabbitMQ Management UI Overview với Ready = 0 và Unacked = 0](anh/CD2.png)

### 5. Danh sách 8 ca trong `requests.http`

| Ca | Request | Kỳ vọng | Trạng thái minh chứng |
| :--- | :--- | :--- | :--- |
| 1 | `GET {{api}}/` (`:5200`) | `200` – `Submission.Api` đang chạy | Chưa có ảnh chụp riêng |
| 2 | `GET {{noti}}/` (`:5300`) | `200` – `Notification.Api` đang chạy | Chưa có ảnh chụp riêng |
| 3 | `POST {{api}}/api/submissions` | `202 Processing` (tạo `40201`) | Chưa có ảnh chụp riêng |
| 4 | `GET {{api}}/api/submissions/40201` | `200 Processing` | Chưa có ảnh chụp riêng |
| 5 | `GET {{noti}}/api/submissions/40201/notifications` | `200 Graded` + `score` | **Đã có ảnh (`anh/B6.png`)** – `200 OK`, `score: 8` |
| 6 | `GET {{noti}}/api/submissions/99999/notifications` | `404` | Chưa có ảnh chụp riêng |
| 7 | `GET {{api}}/api/submissions/99999` | `404` | Chưa có ảnh chụp riêng |
| 8 | `POST {{api}}/api/submissions` (JSON hỏng) | `400` | Chưa có ảnh chụp riêng |

---

## E. Phần 4 – Phá thử PT1–PT4

Mỗi ca phá thử gồm đầy đủ 4 mục theo đúng yêu cầu tài liệu: **(1) Dự đoán trước khi chạy**, **(2) Thao tác**, **(3) Kết quả thật**, **(4) Giải thích & trả lời câu hỏi gợi ý quan sát**.

| Ca phá thử | Dự đoán trước khi chạy | Thao tác thực hiện | Kết quả thật (từ ảnh) | Giải thích & trả lời câu hỏi quan sát | Ảnh minh chứng |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **PT1** | `order.*` không nhận vì chỉ khớp 1 từ; `order.#` nhận đủ 2 sự kiện | Phát `order.created.v2` (2 lần: `EVT-0402-5fb3d9` và `EVT-0402-06f481`) khi 2 subscriber nghe `order.*` và `order.#` | `demo.subscriber.order.star` (`order.*`) **không in** dòng `Nhan` nào; `demo.subscriber.order.hash` (`order.#`) **in đủ 2 dòng `Nhan`** | **Cửa sổ nhận:** chỉ `order.#` (và `#` nếu đang chạy). **Số từ:** `order.created.v2` có **3 từ** (`order`, `created`, `v2`), ngăn cách bằng dấu chấm. **Khác nhau giữa `*` và `#`:** trong Topic Exchange, `*` khớp **đúng 1 từ**, còn `#` khớp **0 hoặc nhiều từ**, nên sau `order.` chỉ `#` khớp 2 từ `created.v2` | ![PT1](anh/PT1.png) |
| **PT2 (trước)** | Worker không lỗi; hàng đợi bền giữ lại 2 sự kiện chờ | `Ctrl+C` tắt `Notification.Api`, gửi ca 3 hai lần, mở tab Queues | `edusubmit.notifications.submission-graded` (`durable: true`) có `Consumers = 0`, **`Ready = 2`**, `Unacked = 0`, `Total = 2` | **Worker có báo lỗi không?** Không — worker chỉ phát lên exchange, không phụ thuộc `Notification.Api`. **Hai sự kiện nằm ở đâu?** Nằm an toàn trong hàng đợi bền `edusubmit.notifications.submission-graded` (`durable: true`, `autoDelete: false`) với message `Persistent = true` | ![PT2a](anh/PT2a.png) |
| **PT2 (sau)** | Bật lại `Notification.Api` sẽ nhận hết 2 sự kiện tồn đọng | Bật lại `Notification.Api` | Hàng đợi `edusubmit.notifications.submission-graded` về `Consumers = 1`, **`Ready = 0`**, `Unacked = 0`, `Total = 0` | **Bật lại thì sao?** `Notification.Api` kết nối lại, tiêu thụ và `ACK` ngay cả 2 tin. **So với `P4-3`:** ở `P4-3` chưa từng có hàng đợi nào `bind` nên tin **mất hẳn** (exchange không giữ tin); ở `PT2` hàng đợi bền đã tồn tại và `bind` sẵn nên tin **được giữ lại** chờ dịch vụ bật lên | ![PT2b](anh/PT2b.png) |
| **PT3** *(tên file ảnh: `PT7.png`)* | Worker vẫn phát không báo lỗi; máy khách timeout sau 15 giây | Đổi tạm `routingKey` trong `Grading.Worker/Program.cs` thành `"submission.grade"` (thiếu chữ `d`), chạy lại worker và máy khách với `40201` | Worker vẫn chấm `40201` (`score=8`) và in `Da phat event submission.graded.`; `Notification.Api` ghi `Ket noi 5wRz3YvVJ7LbwTHFN3DiQIg theo doi submission:40201`; máy khách chờ 15s không nhận được thông báo. *(Code hiện tại đã sửa lại đúng `MessagingNames.SubmissionGradedRoutingKey`)* | **Worker in gì?** Vẫn in dòng `Da phat event submission.graded.` (do chuỗi log viết cứng). **Có lỗi nào không?** Không — vì `mandatory: false` nên RabbitMQ bỏ lặng lẽ tin không khớp binding. **Máy khách nhận được gì sau 15s?** Không nhận được gì (hết 15s in `Qua thoi gian cho thong bao SubmissionGraded.`) | ![PT3 lưu trong file PT7.png](anh/PT7.png) |
| **PT4 (bật chống trùng)** | Lần 1 nhận, lần 2 bỏ qua do trùng `EventId` | Phát `EventPublisher -- dup` (2 tin cùng ID `EVT-0402-647204`, `order.paid`) khi bật `processedIds.TryAdd` | Dòng `Nhan:` in **1 lần** (`lan 1`), lần 2 in `Bo qua trung lap: EVT-0402-647204` | `ConcurrentDictionary.TryAdd` phát hiện `EventId` đã gặp nên bỏ qua xử lý nhưng **vẫn gọi `BasicAckAsync`** để RabbitMQ xóa tin (không `ACK` thì tin sẽ bị giao lại mãi) | ![PT4a](anh/PT4a.png) |
| **PT4 (tắt chống trùng)** | Cả 2 tin trùng đều bị xử lý | Comment khối `if (!processedIds.TryAdd(...))`, phát `EventPublisher -- dup` (ID `EVT-0402-4586c4`) | Dòng `Nhan:` in **2 lần** (`lan 1` và `lan 2 - TRUNG`). *(Code hiện tại đã bỏ comment)* | **Hậu quả trong hệ thống thật:** xử lý 2 lần sự kiện *"đã thanh toán"* có thể gây giao hàng/cấp quyền 2 lần, cộng tiền/điểm thưởng/hoàn tiền 2 lần, gửi email trùng và sai lệch đối soát kế toán. Vì broker giao tin *at-least-once*, hệ thống thật phải lưu `EventId` trong CSDL hoặc Redis để đảm bảo idempotency | ![PT4b](anh/PT4b.png) |

> **Ghi nhận tên file ảnh:** File `anh/PT7.png` thực tế chứa minh chứng của **PT3** (`routingKey: "submission.grade", // PT3: thiếu chữ d`). Báo cáo giữ nguyên tên file gốc, không đổi tên hay xóa file ảnh minh chứng.

---

## F. Phần 5 – Bài tập và trả lời câu hỏi lý thuyết

### 1. BT1 (cộng điểm, ảnh B7) – `Analytics.Worker`
- **Trạng thái hiện tại:** **Chưa triển khai mã nguồn và chưa có ảnh `anh/B7.png`.**
- **Tóm tắt yêu cầu theo tài liệu gốc:**
  1. Thêm vào `Messages.cs`: `SubmissionReceivedRoutingKey = "submission.received"`, `AnalyticsQueue = "edusubmit.analytics.submission-events"` và record `SubmissionReceivedEvent(int SubmissionId, int AssignmentId, string StudentId, DateTimeOffset ReceivedAt)`.
  2. Trong `Submission.Api`: sau khi đẩy job vào `edusubmit.grading.jobs`, phát thêm sự kiện `submission.received` lên exchange `edusubmit.submission.events` (không cần biết ai nhận).
  3. Tạo project console `Analytics.Worker` (không sửa `Grading.Worker` và `Notification.Api`): khai báo exchange, tạo hàng đợi bền riêng `edusubmit.analytics.submission-events`, bind cả `submission.received` và `submission.graded` (hoặc `submission.*`), đếm theo `eventArgs.RoutingKey` và đặt `ClientProvidedName = $"Analytics.Worker-{StudentInfo.Mssv}"`.

### 2. BT3 – Ghi nhật ký thông báo (`notifications.jsonl`)
- **Trạng thái triển khai:** **Chưa triển khai mã nguồn.**
- **Câu hỏi:** *Nếu ghi tệp `notifications.jsonl` bị lỗi thì gọi `BasicNackAsync(..., requeue: false)`. Vì sao không để `requeue: true`?*
- **Trả lời:**
  - Nếu lỗi mang tính bền vững (ví dụ đường dẫn tệp sai, thiếu quyền ghi, ổ đĩa đầy, hoặc bản tin không hợp lệ), đặt `requeue: true` sẽ khiến RabbitMQ **đẩy lại cùng một bản tin vào hàng đợi và giao lại liên tục vô hạn (poison message / vòng lặp thử lại vô hạn)**, làm nghẽn consumer, tốn CPU/IO và ngập log lỗi.
  - Đặt `requeue: false` (kết hợp ghi log lỗi, hoặc trong hệ thống thật chuyển sang **Dead Letter Queue – DLQ** sau một số lần retry có giới hạn) giúp hàng đợi không bị kẹt và vẫn bảo toàn dữ liệu để điều tra/xử lý sau.

### 3. Gợi ý mở rộng (thảo luận) – Cập nhật trạng thái ở `Submission.Api`
- **Câu hỏi:** *Muốn `Submission.Api` đổi trạng thái `Processing` → `Graded` (ca `E6-5`) thì làm thế nào mà **không** để `Grading.Worker` gọi trực tiếp API?*
- **Trả lời:** Cho chính `Submission.Api` trở thành **một Subscriber sự kiện thứ hai** lắng nghe `edusubmit.submission.events` (hoàn toàn không sửa `Grading.Worker` hay `Notification.Api`):
  1. Thêm một `BackgroundService` trong `Submission.Api` (ví dụ `SubmissionGradedUpdater`).
  2. Khai báo cùng exchange `edusubmit.submission.events` (`ExchangeType.Topic`, `durable: true`).
  3. Khai báo **một hàng đợi bền riêng biệt** cho `Submission.Api` (ví dụ `edusubmit.submissions.status-updater` — **tuyệt đối không** dùng chung `edusubmit.notifications.submission-graded` để tránh tranh nhau thông điệp với `Notification.Api`).
  4. `Bind` hàng đợi đó vào `edusubmit.submission.events` với routing key `submission.graded`.
  5. Trong `ReceivedAsync`, khi nhận `SubmissionGradedEvent`, cập nhật trạng thái trong `SubmissionStore` (hoặc CSDL trong hệ thống thật) từ `"Processing"` sang `"Graded"` (và có thể lưu kèm `Score`, `GradedAt`), sau đó mới gọi `BasicAckAsync`.
- **Ưu điểm:** `Grading.Worker` vẫn giữ nguyên nguyên tắc pub/sub (không biết ai nhận), `Submission.Api` không bị phụ thuộc vòng, và mỗi dịch vụ vẫn độc lập khi bật/tắt hoặc mở rộng.

### 4. Tổng hợp nhanh toàn bộ câu hỏi trong tài liệu

| Vị trí trong tài liệu | Câu hỏi | Tóm tắt trả lời |
| :--- | :--- | :--- |
| Ca `P4-3` (trang 11) | 5 sự kiện vừa phát đi đâu khi chưa có subscriber? | Mất hẳn vì exchange không giữ tin và chưa có queue nào `bind`. |
| Bước 4 `Grading.Worker` (trang 27) | Worker chấm xong rồi, ai báo cho sinh viên? | Worker không gọi `Notification.Api`; chỉ phát `submission.graded` lên exchange rồi `ACK`, dịch vụ nào quan tâm tự nghe. |
| `PT1` (trang 37) | Cửa sổ nào in `Nhan`? `order.created.v2` có mấy từ? `*` khác `#` thế nào? | Chỉ `order.#` (và `#`). Có 3 từ. `*` khớp đúng 1 từ, `#` khớp 0 hoặc nhiều từ. |
| `PT2` (trang 37) | Worker có lỗi không? 2 tin ở đâu khi `Notification.Api` tắt? Bật lại thì sao? So với `P4-3`? | Worker không lỗi; 2 tin nằm trong queue bền `edusubmit.notifications.submission-graded` (`Ready = 2`); bật lại giao hết (`Ready = 0`). Khác `P4-3` là hàng đợi bền đã tồn tại & `bind` sẵn. |
| `PT3` (trang 37) | Worker in gì? Có lỗi không? Máy khách nhận gì sau 15s? | Vẫn in `Da phat event submission.graded.`, không báo lỗi (`mandatory: false`); máy khách không nhận được gì sau 15s. |
| `PT4` (trang 38) | `EventId` in mấy lần ở mỗi lần? Hậu quả xử lý trùng sự kiện "đã thanh toán"? | Có chống trùng: nhận 1 lần + bỏ qua 1 lần; tắt chống trùng: nhận 2 lần. Hệ thống thật sẽ thu/cấp/hoàn tiền 2 lần, gửi thông báo trùng, lệch đối soát. |
| `BT3` (trang 38) | Vì sao ghi tệp lỗi phải `BasicNackAsync(..., requeue: false)` mà không `requeue: true`? | Tránh vòng lặp giao lại vô hạn (poison message) làm nghẽn consumer; hệ thống thật nên kết hợp DLQ. |
| Mở rộng (trang 38) | Làm sao `Submission.Api` đổi `Processing` → `Graded` mà worker không gọi API? | `Submission.Api` chạy `BackgroundService` với hàng đợi bền **riêng** bind `submission.graded` để tự cập nhật kho trạng thái. |

---

## G. Kết quả kiểm thử tổng hợp

### 1. Kết quả build thực tế (chạy kiểm tra ngày 25/12/2026)

| Solution | Lệnh kiểm tra | Kết quả | Ghi chú |
| :--- | :--- | :--- | :--- |
| `PubSubDemo.slnx` (Debug) | `dotnet build --no-restore -m:1 -nodeReuse:false` | Thất bại ở bước copy `apphost.exe` (`MSB3027`/`MSB3021`) | `EventContracts` và `EventPublisher` build xong; `EventSubscriber.exe` đang bị khóa bởi tiến trình khác đang chạy |
| `PubSubDemo.slnx` (Release) | `dotnet build --no-restore -c Release -m:1 -nodeReuse:false` | **Build succeeded (0 Warning, 0 Error)** | Xác nhận cả 3 project biên dịch sạch |
| `EventDrivenNotificationSystem.slnx` (Debug) | `dotnet build --no-restore -m:1 -nodeReuse:false` | **Build succeeded (0 Warning, 0 Error)** | Cả 5 project (`EduSubmit.Contracts`, `Grading.Worker`, `Notification.Api`, `Submission.Api`, `Submission.RealtimeClient`) biên dịch sạch |

### 2. Tổng hợp các ca P0–P7 (`PubSubDemo`)

| Mã | Nội dung | Kết quả | Minh chứng |
| :--- | :--- | :--- | :--- |
| P0 | Bật RabbitMQ `rmq-dtc245200402` | Đạt | `anh/B1.png` |
| P1 | Tạo solution `PubSubDemo.slnx` (3 project) | Đạt | Build Release OK, `PubSubDemo.slnx` |
| P2 | Contract `DemoEvent` + `StudentInfo` (`dtc245200402`, `0402`) | Đạt | `EventContracts.cs`, `StudentInfo.cs` |
| P3 | Khai báo Topic Exchange `demo.events` (`durable: true`) | Đạt | `anh/B3.png` |
| P4 | Phát 5 sự kiện `EVT-0402-*` | Đạt | `anh/B2.png` |
| P5 | Tạo queue `demo.subscriber.*` và bind pattern | Đạt | `anh/B2.png`, `anh/B3.png` |
| P6 | Subscriber nhận đúng theo pattern và `ACK` | Đạt | `anh/B2.png` (`order.*`: 3, `user.*`: 2, `#`: 5) |
| P7 | Chống trùng lặp (`dup`) + chế độ `v2` | `dup` đạt; `v2` có code nhưng chưa có ảnh chạy riêng | `anh/PT4a.png`, `anh/PT4b.png`, `EventPublisher/Program.cs` |

### 3. Tổng hợp các ca E1–E9 (`EduSubmit 7.3`)

| Mã | Nội dung | Kết quả | Minh chứng |
| :--- | :--- | :--- | :--- |
| E1 | Tạo solution `EventDrivenNotificationSystem.slnx` (5 project) | Đạt | Build Debug OK |
| E2 | Contract `MessagingNames`, 6 record, `SubmissionIdBase = 40200` | Đạt | `Messages.cs`, `StudentInfo.cs` |
| E3 | `Submission.Api` cổng `5200`, trả `202` | Đạt (code & `launchSettings.json` đã ở `5200`) | `anh/PT7.png` (listening `5200`, nhận `40201`) |
| E4 | `Grading.Worker` nhận và chấm bài | Đạt | `anh/B4.png`, `anh/PT7.png` (`score=8`) |
| E5 | `Grading.Worker` phát event `submission.graded` rồi ACK | Đạt (đã khôi phục sau PT3) | `anh/B4.png`, `Grading.Worker/Program.cs` |
| E6 | `Notification.Api` nhận sự kiện + REST API | Đạt | `anh/B4.png`, `anh/B6.png` (`200 OK`, `Graded`, `score: 8`) |
| E7 | `Notification.Api` thêm SignalR Hub `/hubs/submissions` | Đạt | `anh/PT7.png` (`Ket noi ... theo doi submission:40201`) |
| E8 | `Submission.RealtimeClient` nhận thông báo realtime | **Đạt** | `anh/CD1.png` (`11:32:58` → `11:33:00`, `score=8`); `anh/B4.png` ghi nhận lần chạy trước bị timeout do 2 `Notification.Api` (`anh/B5.png`) |
| E9 | `requests.http` 8 ca | File đầy đủ; có ảnh ca 5 | `anh/B6.png`; thiếu ảnh các ca 1–4, 6–8 |

### 4. Tổng hợp các ca PT1–PT4

| Ca | Nội dung | Kết quả | Minh chứng |
| :--- | :--- | :--- | :--- |
| PT1 | So sánh `order.*` vs `order.#` với `order.created.v2` | Đạt | `anh/PT1.png` |
| PT2 | Tắt và bật lại `Notification.Api` (`Ready = 2` → `0`) | Đạt | `anh/PT2a.png`, `anh/PT2b.png` |
| PT3 | Gõ sai routing key `submission.grade` (thiếu `d`) | Đạt | `anh/PT7.png` (đặt tên file là `PT7.png`) |
| PT4 | Phát `dup` khi bật vs tắt chống trùng lặp | Đạt | `anh/PT4a.png`, `anh/PT4b.png` |

---

## H. Khó khăn và cách khắc phục

1. **`Submission.RealtimeClient` bị timeout 15s trong `anh/B4.png`**
   - **Biểu hiện:** Dù `Grading.Worker` đã chấm `40201` (`score=8`) và `Notification.Api` ghi nhận đã gửi SignalR, client vẫn in `Qua thoi gian cho thong bao SubmissionGraded.`
   - **Nguyên nhân:** Ảnh `anh/B5.png` cho thấy có **2 tiến trình `Notification.Api-dtc245200402`** đang mở kết nối tới RabbitMQ cùng lúc (ngoài ra `Submission.Api` trong `B4.png` chạy ở cổng `5195` trước khi `launchSettings.json` được chỉnh về `5200`).
   - **Lưu ý thiết kế thêm:** `Submission.RealtimeClient/Program.cs` hiện gọi `POST /api/submissions` trước rồi mới gọi `connection.InvokeAsync("WatchSubmission", accepted.SubmissionId)`. Dù Worker có độ trễ 2 giây nên thường vẫn kịp, nếu gọi `WatchSubmission` hoặc đảm bảo chỉ chạy duy nhất 1 tiến trình `Notification.Api` sẽ tránh hẳn hiện tượng mất thông báo.
   - **Cách khắc phục:** Tắt toàn bộ tiến trình cũ trước khi chạy lại, đảm bảo mỗi dịch vụ chỉ chạy 1 bản trên đúng cổng `5200` / `5300`.

2. **Lỗi khóa file `apphost.exe` khi build `PubSubDemo` (`MSB3027`/`MSB3021`)**
   - **Biểu hiện:** `dotnet build PubSubDemo.slnx` (Debug) thất bại khi ghi đè `EventSubscriber.exe`.
   - **Nguyên nhân:** Một tiến trình `EventSubscriber.exe` từ lần chạy trước vẫn đang chạy nền.
   - **Cách khắc phục:** Đóng terminal/tiến trình `EventSubscriber` cũ trước khi build lại Debug (bản Release đã xác nhận build thành công `0 Warning, 0 Error`).

3. **Lỗi build khi khởi động lại `Grading.Worker` trong lúc tiến trình cũ chưa dừng (`anh/PT7.png`)**
   - **Biểu hiện:** Terminal báo không thể truy cập `Grading.Worker.exe` vì đang được sử dụng.
   - **Cách khắc phục:** Nhấn `Ctrl+C` dừng tiến trình cũ trước khi chạy lại `dotnet run --project src/Grading.Worker`.

4. **Khác biệt chữ hoa/thường tên biến môi trường host RabbitMQ**
   - `PubSubDemo` dùng `RabbitMQ__HostName`, trong khi `Grading.Worker` dùng `RabbitMq__HostName`. Trên Windows không phân biệt chữ hoa/thường nên đều hoạt động, nhưng nếu chạy trên Linux/container cần thống nhất chính xác tên biến.

5. **Thư mục mẫu dư thừa `D:\Code_demo\Bai7\src\` và tên file ảnh `anh/PT7.png`**
   - Thư mục `src/` ở gốc `Bai7` chỉ chứa file template rỗng (`Class1.cs`, `Hello, World!`), được giữ nguyên để không xóa file người dùng nhưng không đưa vào lịch sử commit chính.
   - File `anh/PT7.png` chứa minh chứng của ca **PT3** (`submission.grade`), được giữ nguyên tên file và ghi chú rõ trong báo cáo.

---

## I. Kết luận

- **Kiến thức đạt được:**
  - Làm chủ mô hình Publish/Subscribe với **Topic Exchange**, hiểu rõ khác biệt giữa wildcard `*` và `#` (kiểm chứng qua `anh/B2.png`, `anh/PT1.png`).
  - Nắm vững tính chất bền vững của hàng đợi sự kiện (`durable: true`, `Persistent = true`) giúp hệ thống chịu lỗi khi dịch vụ nhận tin tạm dừng (kiểm chứng qua `anh/PT2a.png`, `anh/PT2b.png`).
  - Triển khai chống trùng lặp (`Idempotency`) ở Subscriber để an toàn trước cơ chế giao lại ít nhất một lần (kiểm chứng qua `anh/PT4a.png`, `anh/PT4b.png`).
  - Hoàn thiện kiến trúc hướng sự kiện nhiều dịch vụ (`Submission.Api` → `Grading.Worker` → `Notification.Api` → `Submission.RealtimeClient`) với `RabbitMQ.Client` `7.2.2` và SignalR `10.0.15`.
- **Những phần cần hoàn thiện thêm (thủ công):**
  - Chạy lại và chụp ảnh xác nhận `Submission.RealtimeClient` nhận thông báo `SubmissionGraded` thành công khi chỉ chạy **1** `Notification.Api` duy nhất.
  - Chụp ảnh đầy đủ các ca 1–4 và 6–8 của `requests.http` (hiện mới có ảnh ca 5).
  - Chụp ảnh chạy chế độ `EventPublisher -- v2` và triển khai mã nguồn Phần 5 (**BT1 `Analytics.Worker`**, **BT3 `notifications.jsonl`**, nếu nộp phần cộng điểm). Toàn bộ câu hỏi lý thuyết của tài liệu (P4-3, Bước 4, PT1–PT4, BT3, mở rộng `Submission.Api`) đã được trả lời đầy đủ trong báo cáo.

---

## J. Báo cáo kiểm tra ảnh minh chứng

- **Tổng số ảnh tìm thấy trong `anh/`:** **14 ảnh** (`14/14` đã được đọc kiểm tra nội dung trực tiếp và nhúng vào README).
- **Bảng đối chiếu toàn bộ ảnh:**

| Tên file | Nội dung thực tế trên ảnh | Vị trí nhúng |
| :--- | :--- | :--- |
| `anh/B1.png` | Docker khởi chạy RabbitMQ `rmq-dtc245200402` | Mục B |
| `anh/B2.png` | 3 `EventSubscriber` (`order.*`, `user.*`, `#`) + `EventPublisher` (5 sự kiện `EVT-0402-*`) | Mục C.4 |
| `anh/B3.png` | Management UI: Exchange `demo.events` (`topic`, `durable: true`) và 3 binding | Mục C.4 |
| `anh/B4.png` | 4 terminal `EduSubmit 7.3` (`Submission.Api :5195`, `Notification.Api`, `Grading.Worker`, `RealtimeClient` timeout 15s) | Mục D.4 |
| `anh/B5.png` | Management UI Connections: 1 `Grading.Worker` + 2 `Notification.Api-dtc245200402` | Mục D.4 |
| `anh/B6.png` | REST Client ca 5 `GET /api/submissions/40201/notifications` → `200 OK`, `Graded`, `score: 8` | Mục D.4 |
| `anh/CD1.png` | 4 terminal `EduSubmit 7.3` chạy đúng, nhận SignalR `submission 40201 score=8` sau 2 giây | Mục D.4 |
| `anh/CD2.png` | Management UI Overview (`rabbit@rmq-dtc245200402`): `Ready = 0`, `Unacked = 0`, `Total = 0`, `Queues: 3`, `Consumers: 3` | Mục D.4 |
| `anh/PT1.png` | PT1: `order.created.v2` với `order.*` (không nhận) vs `order.#` (nhận 2 tin) | Mục E |
| `anh/PT2a.png` | PT2 trước: tắt `Notification.Api` → `edusubmit.notifications.submission-graded` `Ready = 2`, `Consumers = 0` | Mục E |
| `anh/PT2b.png` | PT2 sau: bật lại `Notification.Api` → `Ready = 0`, `Consumers = 1` | Mục E |
| `anh/PT4a.png` | PT4 có chống trùng: `Bo qua trung lap: EVT-0402-647204` | Mục E |
| `anh/PT4b.png` | PT4 tắt chống trùng (comment `TryAdd`): xử lý cả 2 tin `EVT-0402-4586c4` | Mục E |
| `anh/PT7.png` | **PT3** (`routingKey: "submission.grade"` thiếu chữ `d`): client chờ 15s không nhận thông báo | Mục E |

- **Các ảnh minh chứng còn thiếu:**
  - `PubSubDemo`: ảnh chạy riêng chế độ `EventPublisher -- v2`.
  - `requests.http`: ảnh các ca 1, 2, 3, 4, 6, 7, 8 (đã có ảnh ca 5).
  - Phần 5 (BT1 – `Analytics.Worker`): chưa triển khai nên chưa có ảnh `anh/B7.png`.
