# Bài 7 – Event-driven và Pub/Sub với RabbitMQ

Nguyễn Việt Đô · `dtc245200604` · Lớp CNTT K23D

## 1. Hướng dẫn chạy bài

### Khởi động RabbitMQ (Docker trong Ubuntu WSL 2)

```powershell
wsl.exe -d Ubuntu -- docker run -d --name bai7-rabbitmq --hostname rmq-dtc245200604 -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
```

Mở trang quản trị [RabbitMQ Management](http://localhost:15672) (tài khoản `guest` / `guest`), kiểm tra node `rabbit@rmq-dtc245200604`.

### Phần 2 – `PubSubDemo`

Mở 4 cửa sổ PowerShell tại thư mục `PubSubDemo`:

```powershell
dotnet build
# Cửa sổ 1–3: bật các subscriber trước
dotnet run --no-build --project src/EventSubscriber -- "order.*"
dotnet run --no-build --project src/EventSubscriber -- "user.*"
dotnet run --no-build --project src/EventSubscriber -- "#"
# Cửa sổ 4: phát 5 sự kiện (hoặc thay bằng: dup | order.created.v2)
dotnet run --no-build --project src/EventPublisher
```

### Phần 3 & BT1/BT3 – `EventDrivenNotificationSystem` (EduSubmit 7.3)

Build solution một lần tại `EventDrivenNotificationSystem`, sau đó mở các cửa sổ riêng cho từng dịch vụ:

```powershell
dotnet build
# Cửa sổ 1: API nhận bài (http://localhost:5200)
dotnet run --no-build --project src/Submission.Api
# Cửa sổ 2: API thông báo + SignalR hub (http://localhost:5300) + ghi notifications.jsonl (BT3)
dotnet run --no-build --project src/Notification.Api
# Cửa sổ 3: Worker chấm bài và phát sự kiện submission.graded
dotnet run --no-build --project src/Grading.Worker
# Cửa sổ 4 (BT1): Analytics.Worker thống kê submission.received và submission.graded
dotnet run --no-build --project src/Analytics.Worker
# Cửa sổ 5: Máy khách console nộp bài qua REST và chờ kết quả qua SignalR
dotnet run --no-build --project src/Submission.RealtimeClient
```

Kiểm thử 9 ca REST & SignalR negotiate (đủ mã `200`, `202`, `400`, `404`, mỗi ca đều có dòng `# Mong đợi:`) trong [EventDrivenNotificationSystem/requests.http](EventDrivenNotificationSystem/requests.http).

---

## 2. Minh chứng các bước chạy (B1–B7)

| Ảnh | Bước | Quan sát thực tế khớp ảnh | Minh chứng |
|---|---|---|---|
| **B1** | RabbitMQ mang MSSV | Chạy container `bai7-rabbitmq` với `--hostname rmq-dtc245200604` (commit `345c77c`), trang Overview hiển thị `Cluster rabbit@rmq-dtc245200604` lúc `08:52`. | ![B1](anh/B1.png) |
| **B2** | PubSubDemo 4 cửa sổ | Lúc `10:01:22–10:01:24`, Publisher phát 5 sự kiện (`EVT-0604-e4b412`, `71d4e0`, `b6ce8f`, `3a6e3c`, `8e1c1d`); `order.*` nhận 3, `user.*` nhận 2, `#` nhận đủ 5. | ![B2](anh/B2.png) |
| **B3** | Bindings của `demo.events` | Trên `rabbit@rmq-dtc245200604` (`10:20:18`), exchange `demo.events` (`topic`, `durable: true`) có bảng Bindings đủ 3 dòng: `demo.subscriber.hash` (`#`), `demo.subscriber.order.star` (`order.*`), `demo.subscriber.user.star` (`user.*`). | ![B3](anh/B3.png) |
| **B4** | EduSubmit 7.3 4 cửa sổ | Lúc `10:03:31`, `Submission.RealtimeClient` nộp bài `60401` (`202 Processing`), theo dõi nhóm `submission:60401` (kết nối `6kLjJE5xxheRj7GVmf2vnA`); `Grading.Worker` chấm `score=8` lúc `10:03:32` và phát `submission.graded`; `Notification.Api` đẩy SignalR và client nhận ngay lúc `10:03:32`. | ![B4](anh/B4.png) |
| **B5** | Tab Connections | Trên `rabbit@rmq-dtc245200604` (`10:03:37`), tab Connections hiển thị đủ 3 kết nối mang MSSV: `Analytics.Worker-dtc245200604`, `Grading.Worker-dtc245200604`, `Notification.Api-dtc245200604`. | ![B5](anh/B5.png) |
| **B6** | `requests.http` | VS Code mở `requests.http` (9 ca); gửi ca 5 `GET /api/submissions/60401/notifications` lúc `10:21:35` trả `HTTP/1.1 200 OK` với `"submissionId": 60401`, `"studentId": "dtc245200604"`, `"score": 8`, `"status": "Graded"`; ca 4 ở `Submission.Api` vẫn trả `200 OK` `Processing`. | ![B6](anh/B6.png) |
| **B7** | **BT1** – `Analytics.Worker` | `Analytics.Worker` nghe `submission.received` (`10:03:30`, `da nhan 1 bai, da cham 0 bai`) và `submission.graded` (`10:03:32`, `score=8`, `da nhan 1 bai, da cham 1 bai`) cho bài `60401` mà không sửa `Grading.Worker` hay `Notification.Api`. | ![B7](anh/B7.png) |

---

## 3. Bảng phá thử (PT1–PT4)

| Ca và thao tác | Dự đoán (ghi trước khi chạy) | Kết quả thực tế | Giải thích | Ảnh |
|---|---|---|---|---|
| **PT1** – Bật 3 subscriber `order.*`, `order.#`, `#`; phát `EventPublisher -- order.created.v2` | `order.*` không nhận; `order.#` và `#` nhận. | Khớp dự đoán: lúc `10:01:46`, publisher phát `EVT-0604-c967c3` (`order.created.v2`, 164 byte). Cửa sổ `order.*` im lặng; cả `order.#` (`demo.subscriber.order.hash`) và `#` (`demo.subscriber.hash`) đều nhận đủ sự kiện. | Trong topic exchange, `*` chỉ khớp **đúng 1 từ** phân tách bởi dấu `.` nên `order.*` chỉ khớp khóa 2 từ, không khớp `order.created.v2` (3 từ). Còn `#` khớp **0 hoặc nhiều từ**, nên `order.#` và `#` đều khớp. | ![PT1](anh/PT1.png) |
| **PT2** – Tắt `Notification.Api` sau khi đã bind, nộp 2 bài (`60402`, `60403`), rồi bật lại `Notification.Api` | Worker vẫn chấm. Hai tin chờ ở queue thông báo, bật lại sẽ nhận đủ. | `Grading.Worker` chấm xong `60402` (`10:03:51`, `score=8`) và `60403` (`10:03:53`, `score=8`) không lỗi; hàng đợi `edusubmit.notifications.submission-graded` (`D`) hiện `Ready=2, Unacked=0` (`PT2a`). Bật lại `Notification.Api` (`10:04:19`), dịch vụ nhận ngay cả `60402` và `60403`, hàng đợi về `Ready=0` (`PT2b`). | Hàng đợi thông báo khai báo bền (`durable: true, autoDelete: false`) và đã bind sẵn vào exchange `edusubmit.submission.events` (tin nhắn `Persistent = true`), nên RabbitMQ giữ tin khi consumer tắt. Khác với trường hợp phát sự kiện khi chưa từng có hàng đợi nào bind (tin bị vứt bỏ ngay). | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| **PT3** – Sửa tạm `Grading.Worker` phát nhầm `routingKey: "submission.grade"` (thiếu chữ `d`), chạy lại worker và máy khách | Worker vẫn báo phát; client chờ 15 giây rồi hết hạn. | `Grading.Worker` chấm bài `60401` lúc `10:04:42` và vẫn in `Da cham submission 60401: score=8. Da phat event submission.graded.` mà không báo lỗi. `Submission.RealtimeClient` nộp lúc `10:04:40`, chờ 15 giây rồi in `Qua thoi gian cho thong bao SubmissionGraded.`. Đã khôi phục đúng `MessagingNames.SubmissionGradedRoutingKey` sau khi chụp. | Với `mandatory: false`, RabbitMQ định tuyến sự kiện theo bảng binding; vì không có queue nào bind khóa `"submission.grade"` (chỉ có `"submission.graded"`), broker âm thầm loại bỏ tin nhắn mà không ném lỗi về publisher. | ![PT3](anh/PT3.png) |
| **PT4** – Bật `order.*`, phát `EventPublisher -- dup` khi **có** khối `processedIds.TryAdd` (`PT4a`) và khi **comment tạm** khối đó (`PT4b`) | Có kiểm tra thì xử lý một lần; bỏ đi thì xử lý hai lần. | Ở `PT4a` (`10:01:59`), `EVT-0604-8eb225` (`order.paid`) phát 2 lần: subscriber xử lý `lan 1` và in `Bo qua trung lap: EVT-0604-8eb225`. Ở `PT4b` (`10:02:17`), `EVT-0604-6f0212` phát 2 lần: subscriber xử lý cả 2 lần (`lan 1` và `lan 2 - TRUNG`). Đã bỏ comment khôi phục code. | RabbitMQ giao tin ít nhất một lần (*at-least-once*). Nếu thiếu cơ chế chống trùng theo `EventId`, trong hệ thống thực tế sự kiện `order.paid` đến hai lần có thể gây trừ tiền, xuất kho hoặc gửi hóa đơn trùng cho cùng một đơn hàng. | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

---

## 4. Trả lời ba câu giải thích

### Câu 1: Sự kiện khác yêu cầu thế nào? Vì sao `Grading.Worker` không gọi `Notification.Api` bằng HTTP?

- **Khác biệt giữa yêu cầu (*request/command*) và sự kiện (*event*):**
  - *Yêu cầu* mang tính mệnh lệnh gửi tới **một đích cụ thể** (ví dụ `POST http://localhost:5200/api/submissions` gửi tới `Submission.Api`), bên gọi biết rõ địa chỉ bên nhận và chờ phản hồi trực tiếp (`202 Accepted` hoặc `200 OK`).
  - *Sự kiện* là **sự thật đã xảy ra** ở thì quá khứ (ví dụ `submission.received`, `submission.graded`). Bên phát chỉ đưa sự kiện lên topic exchange `edusubmit.submission.events` theo kiểu phát-và-quên (*fire-and-forget*), không biết và không quan tâm có bao nhiêu dịch vụ đang nghe.
- **Vì sao `Grading.Worker` không gọi trực tiếp `Notification.Api` bằng HTTP:**
  1. **Tránh ghép chặt theo địa chỉ và trạng thái sống:** Nếu gọi HTTP tới `http://localhost:5300`, khi `Notification.Api` tạm dừng (như ở **PT2**), `Grading.Worker` sẽ gặp lỗi kết nối, bị chậm lại hoặc phải tự viết logic retry/lưu tạm. Dùng RabbitMQ, ở **PT2** (`10:03:51–10:03:53`) worker vẫn chấm bình thường hai bài `60402` và `60403` dù `Notification.Api` đang tắt.
  2. **Mở rộng không cần sửa worker:** Khi thêm dịch vụ thứ ba `Analytics.Worker` (**BT1**, ảnh **B7**), số dòng phải sửa trong `Grading.Worker` và `Notification.Api` là **0 dòng**; `Analytics.Worker` chỉ cần tự tạo hàng đợi riêng và bind vào exchange `edusubmit.submission.events`.
- **Luồng thực tế của bài nộp `60401` (`dtc245200604`, ảnh B4 và B7):**

```text
Submission.RealtimeClient (kết nối SignalR id=6kLjJE5xxheRj7GVmf2vnA, vào nhóm submission:60401)
   │  [10:03:31] POST /api/submissions -> 202 Accepted (submissionId=60401, status=Processing)
   ▼
Submission.Api (:5200)
   ├──► [queue] edusubmit.grading.jobs (job chấm bài 60401)
   └──► [topic exchange] edusubmit.submission.events (routingKey = submission.received)
            └──► queue edusubmit.analytics.submission-events ──► Analytics.Worker [10:03:30] (nhận 1, chấm 0)
   │
   ▼ (nhận job từ edusubmit.grading.jobs, giả lập chấm 2 giây -> score=8)
Grading.Worker
   └──► [10:03:32] publish lên edusubmit.submission.events (routingKey = submission.graded, 60401, score=8)
        rồi mới BasicAckAsync job 60401
            ├──► queue edusubmit.notifications.submission-graded ──► Notification.Api (:5300)
            │        ├── ghi notifications.jsonl (BT3) & lưu NotificationStore (ca 5 requests.http -> 200 Graded)
            │        └── đẩy SignalR "SubmissionGraded" nhóm submission:60401
            │                └──► Submission.RealtimeClient [10:03:32]: "submission 60401 da cham xong, score=8"
            └──► queue edusubmit.analytics.submission-events ──► Analytics.Worker [10:03:32] (nhận 1, chấm 1)
```

### Câu 2: Vì sao mỗi subscriber dùng một hàng đợi riêng? So sánh với Bài 6 (nhiều worker chung một hàng đợi)

- Trong RabbitMQ, một tin nhắn trong **cùng một hàng đợi** chỉ được giao cho **duy nhất một consumer**.
  - **Bài 6 (Work Queue – nhiều worker chung 1 hàng đợi):** `Grading.Worker` chạy nhiều bản sao cùng nghe chung một queue `edusubmit.grading.jobs` để **chia tải** (mỗi bài nộp chỉ được chấm đúng 1 lần bởi 1 worker, không ai chấm trùng việc của nhau).
  - **Bài 7 (Pub/Sub – mỗi dịch vụ 1 hàng đợi riêng):** Các dịch vụ có vai trò khác nhau đều cần nhận **bản sao độc lập** của cùng một sự kiện. Do đó mỗi subscriber tạo hàng đợi riêng và bind vào topic exchange theo mẫu routing key mình cần; exchange sẽ nhân bản tin nhắn tới từng hàng đợi khớp mẫu.
- **Dẫn chứng từ kết quả thực tế:**
  - Ở **B2** (`10:01:22–10:01:24`) và **B3** (`10:20:18`), ba subscriber tạo 3 hàng đợi riêng (`demo.subscriber.order.star`, `demo.subscriber.user.star`, `demo.subscriber.hash`) bind vào `demo.events`. Cùng sự kiện `EVT-0604-e4b412` (`order.created`) được nhân bản gửi đồng thời cho cả `order.*` lẫn `#`; tổng 5 sự kiện phát ra được nhận theo tỷ lệ `3 / 2 / 5`.
  - Ở **PT1** (`10:01:46`), khi phát `EVT-0604-c967c3` với khóa `order.created.v2`, cả hai hàng đợi riêng `demo.subscriber.order.hash` (`order.#`) và `demo.subscriber.hash` (`#`) đều nhận bản sao sự kiện, trong khi `demo.subscriber.order.star` (`order.*`) không nhận vì `*` chỉ khớp đúng một từ.
  - Tương tự ở EduSubmit (**B4**, **B7**), sự kiện `submission.graded` của bài `60401` được giao đồng thời tới cả `edusubmit.notifications.submission-graded` (`Notification.Api`) và `edusubmit.analytics.submission-events` (`Analytics.Worker`).

### Câu 3: Vì sao worker phát sự kiện trước, `ack` sau? RabbitMQ giao "ít nhất một lần" thì subscriber phải làm gì?

- **Vì sao phát `submission.graded` trước rồi mới `BasicAckAsync` job sau:**
  - Nếu `Grading.Worker` gọi `ack` trước rồi tiến trình bị tắt/sập trước khi kịp phát `submission.graded`, job `60401` đã bị xóa khỏi `edusubmit.grading.jobs` nhưng `Notification.Api` không bao giờ nhận được kết quả — sinh viên bị **mất kết quả chấm vĩnh viễn**.
  - Ngược lại, khi phát sự kiện lên `edusubmit.submission.events` xong mới `ack` job: nếu worker sập ở giữa hai bước, RabbitMQ sẽ giao lại job cho worker khác chấm và phát lại sự kiện. Hệ thống chấp nhận rủi ro **trùng sự kiện** thay vì **mất sự kiện** (*at-least-once delivery*).
- **Subscriber phải làm gì với cơ chế *at-least-once*:**
  - Subscriber bắt buộc phải thiết kế **lũy đẳng (*idempotent*)**: ghi nhận `EventId` (hoặc khóa duy nhất như `SubmissionId`) đã xử lý vào tập tra cứu (trong `PubSubDemo` dùng `ConcurrentDictionary<string, byte> processedIds`; trong hệ thống thực tế cần lưu ở CSDL/Redis với ràng buộc `UNIQUE` để không mất sau khi khởi động lại). Khi nhận lại cùng `EventId`, bỏ qua nghiệp vụ và vẫn gọi `ack` để giải phóng tin khỏi hàng đợi.
- **Dẫn chứng từ PT4:**
  - Ở **PT4a** (`10:01:59`), publisher phát cùng `EVT-0604-8eb225` (`order.paid`) hai lần; nhờ `if (!processedIds.TryAdd(evt.EventId, 0))`, subscriber chỉ xử lý lần 1 và in `Bo qua trung lap: EVT-0604-8eb225` ở lần 2 rồi `ack`.
  - Ở **PT4b** (`10:02:17`), khi tạm comment khối `TryAdd`, cùng `EVT-0604-6f0212` bị xử lý cả hai lần (`lan 1` và `lan 2 - TRUNG`).

---

## 5. Phần bài tập mở rộng (BT1 & BT3)

- **BT1 (`Analytics.Worker` + `submission.received`):** `Submission.Api` phát thêm sự kiện `submission.received` lên `edusubmit.submission.events`; `Analytics.Worker` bind hàng đợi riêng `edusubmit.analytics.submission-events` vào cả `submission.received` và `submission.graded` (`ClientProvidedName = "Analytics.Worker-dtc245200604"`), không sửa dòng nào ở `Grading.Worker` và `Notification.Api` (minh chứng ảnh **B5** và **B7**).
- **BT3 (Ghi nhật ký `notifications.jsonl` trong `Notification.Api`):** Mỗi khi nhận `submission.graded`, `Notification.Api` ghi thêm một dòng JSON vào `notifications.jsonl` bằng `File.AppendAllTextAsync` (tệp nhật ký chạy máy được loại trừ trong `.gitignore`). Nếu ghi tệp gặp `IOException`, dịch vụ log lỗi và gọi `BasicNackAsync(..., requeue: false)` thay vì `requeue: true`: nếu để `requeue: true`, tin bị lỗi (ví dụ hết đĩa hoặc lỗi quyền ghi) sẽ quay lại hàng đợi ngay lập tức và thất bại lặp vô hạn (*poison message*), làm nghẽn consumer; dùng `requeue: false` (kết hợp Dead-Letter Queue trong môi trường thật) giúp cô lập tin lỗi an toàn.