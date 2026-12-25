# Bài 7 – Event-driven và Pub/Sub với RabbitMQ

* **Họ và tên:** Triệu Văn Huy
* **MSSV:** `dtc245200686`
* **Lớp:** CNTTK23D
* **Thông số cá nhân hóa:**
  * Hostname RabbitMQ: `rmq-dtc245200686` (`rabbit@rmq-dtc245200686`)
  * Tiền tố `EventId` (Phần 2): `EVT-0686-<6 ký tự ngẫu nhiên>`
  * Mã bài nộp bắt đầu (Phần 3): `68601` (`0686 × 100 + 1`)
  * Tag log: `[dtc245200686]`
* **Môi trường:** Windows PowerShell, .NET 10, RabbitMQ 3.13 (`rabbitmq:3-management`), Docker Desktop, REST Client.

## 1. Cấu trúc thư mục bài nộp

```text
bai7/
├── PubSubDemo/                      # Phần 2 – Pub/Sub cơ bản (demo.events)
│   ├── PubSubDemo.slnx
│   └── src/
│       ├── EventContracts/          # StudentInfo.cs, EventContracts.cs
│       ├── EventPublisher/          # Phát 5 sự kiện, chế độ dup, v2, routing key tùy chọn
│       └── EventSubscriber/         # Hàng đợi riêng, bind theo pattern, chống trùng
├── EventDrivenNotificationSystem/   # Phần 3 – EduSubmit 7.3 (cổng 5200 + 5300)
│   ├── EventDrivenNotificationSystem.slnx
│   ├── requests.http                # Kịch bản kiểm thử 8 ca + ca 9 (SignalR negotiate)
│   └── src/
│       ├── EduSubmit.Contracts/     # StudentInfo.cs, Messages.cs
│       ├── Submission.Api/          # Cổng 5200 – nhận bài, đẩy job, trả 202
│       ├── Grading.Worker/          # Nhận job, chấm điểm, phát sự kiện submission.graded
│       ├── Notification.Api/        # Cổng 5300 – nhận sự kiện, lưu kho, đẩy SignalR
│       └── Submission.RealtimeClient/ # Nộp bài qua REST, nhận kết quả qua SignalR
├── anh/                             # Toàn bộ ảnh chụp minh chứng
└── README.md
```

## 2. Cách chạy nhanh

### Bước 0 – Bật RabbitMQ mang MSSV

```powershell
docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200686 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

* Trang quản trị: `http://localhost:15672` (tài khoản: `guest` / `guest`).
* Xác nhận góc phải trên hiện **`rabbit@rmq-dtc245200686`**.

### Phần 2 – `PubSubDemo` (mở 4 cửa sổ terminal trong `PubSubDemo/`)

```powershell
# Cửa sổ 1
dotnet run --project src/EventSubscriber -- "order.*"
# Cửa sổ 2
dotnet run --project src/EventSubscriber -- "user.*"
# Cửa sổ 3
dotnet run --project src/EventSubscriber -- "#"
# Cửa sổ 4
dotnet run --project src/EventPublisher
```

Các chế độ phát mở rộng (Bước 7):

```powershell
dotnet run --project src/EventPublisher -- dup
dotnet run --project src/EventPublisher -- v2
dotnet run --project src/EventPublisher -- order.created.v2
```

### Phần 3 – `EventDrivenNotificationSystem` (mở 4 cửa sổ terminal trong `EventDrivenNotificationSystem/`)

```powershell
# Cửa sổ 1 (cổng 5200)
dotnet run --project src/Submission.Api
# Cửa sổ 2 (cổng 5300)
dotnet run --project src/Notification.Api
# Cửa sổ 3
dotnet run --project src/Grading.Worker
# Cửa sổ 4 (chạy khi 3 cửa sổ trên đã sẵn sàng)
dotnet run --project src/Submission.RealtimeClient
```

## 3. Bảng tổng hợp ca kiểm thử

| Phần | Mã ca | Nội dung kiểm tra | Mong đợi | Ảnh minh chứng | Kết quả |
| --- | --- | --- | --- | --- | --- |
| Chuẩn bị | P0-1, P0-2 | RabbitMQ mang MSSV, tab Exchanges sạch | `rabbit@rmq-dtc245200686`, 7 exchange mặc định | `/anh` | ĐẠT |
| PubSubDemo | P1-1..P2-3 | Build solution, hợp đồng sự kiện, MSSV | `0 Error(s)`, `[dtc245200686]`, 5 routing key | — | ĐẠT |
| PubSubDemo | P3-1..P3-5 | Khai báo `demo.events`, thử lệch type (`406`), tắt broker | Exchange `topic`, durable `D` | — | ĐẠT |
| PubSubDemo | P4-1..P4-3 | Phát 5 sự kiện khi chưa có subscriber | In 5 dòng `Da phat`, tin mất vì exchange không giữ tin | — | ĐẠT |
| PubSubDemo | P5-1..P5-4 | Tạo hàng đợi riêng + bind (chưa nhận) | `order.star` Ready 3, `hash` Ready 5, autoDelete | — | ĐẠT |
| PubSubDemo | P6-1..P6-5 | 3 subscriber nhận tin và ack | `order.*` nhận 3, `user.*` nhận 2, `#` nhận 5 | `/anh` | ĐẠT |
| PubSubDemo | P7-1..P7-3 | Chống trùng (`dup`), tương thích tiến (`v2`), `exclusive` | Bỏ qua mã trùng, đọc được `v2.0`, lỗi `RESOURCE_LOCKED` | — | ĐẠT |
| EduSubmit | E1-1..E2-1 | Build 5 project, hợp đồng chung, MSSV | `0 Error(s)`, `SubmissionIdBase = 68600` | — | ĐẠT |
| EduSubmit | E3-1..E3-6 | `Submission.Api` trả `202`, đẩy job vào hàng đợi | Mã bài `68601`, `edusubmit.grading.jobs` Ready 1 | — | ĐẠT |
| EduSubmit | E4-1..E5-4 | `Grading.Worker` chấm và phát `submission.graded` | Exchange `edusubmit.submission.events` kiểu `topic` | — | ĐẠT |
| EduSubmit | E6-1..E6-7 | `Notification.Api` nhận sự kiện, lưu và cho `GET` | Hỏi sớm `404`, sau ~2s `200 Graded`, API vẫn `Processing` | — | ĐẠT |
| EduSubmit | E7-1..E8-3 | SignalR hub + `Submission.RealtimeClient` | Client nhận `SignalR: submission 68601 da cham xong, score=8` | `/anh` | ĐẠT |
| EduSubmit | Ca 1–8 | Chạy đủ 8 ca trong `requests.http` | Ca 1/2/4/5: `200`, ca 3: `202`, ca 6/7: `404`, ca 8: `400` | `/anh` | ĐẠT |

## 4. Phá thử PT1–PT4

### PT1 – Phân biệt wildcard `*` và `#`

* **Thao tác:** Trong `PubSubDemo`, bật `EventSubscriber` với `"order.*"` và `"order.#"`, sau đó chạy `EventPublisher` với đối số `order.created.v2`.
* **Dự đoán trước khi chạy:** `order.*` sẽ **không** nhận được vì `order.created.v2` có 3 từ, còn `order.#` sẽ nhận được.
* **Kết quả thực tế:** Cửa sổ `order.*` không in dòng `Nhan` nào; cửa sổ `order.#` nhận được sự kiện `[order.created.v2]`.
* **Giải thích:** Trong topic exchange của RabbitMQ, các từ trong routing key phân cách bằng dấu chấm (`.`). Ký tự `*` chỉ khớp **đúng một từ**, còn `#` khớp **không hoặc nhiều từ**. Do `order.created.v2` có 2 từ đứng sau `order.` nên chỉ khớp mẫu `order.#`, không khớp `order.*`.
* **Ảnh minh chứng:** trong thư mục `/anh`

### PT2 – Hàng đợi bền (`durable`) khi consumer tạm tắt

* **Thao tác:** Trong `EduSubmit`, nhấn `Ctrl+C` tắt `Notification.Api`, gửi **ca 3** trong `requests.http` **hai lần**, mở tab **Queues**; sau đó bật lại `Notification.Api`.
* **Dự đoán trước khi chạy:** `Grading.Worker` vẫn chấm và phát sự kiện bình thường; hai sự kiện nằm chờ trong hàng đợi của `Notification.Api`, bật lại sẽ tự nhận đủ cả 2.
* **Kết quả thực tế:** Worker không báo lỗi. Hàng đợi `edusubmit.notifications.submission-graded` hiện `Ready 2`, `Consumers 0`. Khi bật lại `Notification.Api`, log lập tức nhận đủ cả 2 sự kiện `submission.graded`.
* **Giải thích:** Hàng đợi `edusubmit.notifications.submission-graded` được khai báo `durable: true`, `exclusive: false`, `autoDelete: false` và đã được bind vào exchange từ trước nên không bị xóa khi `Notification.Api` tắt. Khác với **P4-3** (phát khi chưa có hàng đợi nào bind vào exchange nên sự kiện bị mất hẳn), ở đây hàng đợi đã tồn tại nên giữ lại sự kiện chờ consumer bật lại.
* **Ảnh minh chứng:** trong thư mục `/anh`

### PT3 – Gõ sai `routingKey` khi phát sự kiện

* **Thao tác:** Trong `Grading.Worker/Program.cs`, sửa tạm `routingKey:` thành `"submission.grade"` (thiếu chữ `d`), khởi động lại worker và chạy `Submission.RealtimeClient`. *(Chụp xong đã sửa lại đúng `MessagingNames.SubmissionGradedRoutingKey`.)*
* **Dự đoán trước khi chạy:** Worker vẫn báo đã phát sự kiện bình thường nhưng máy khách không nhận được thông báo và báo quá thời gian chờ 15 giây.
* **Kết quả thực tế:** Worker không báo lỗi, in `Da phat event submission.graded.`. Máy khách `Submission.RealtimeClient` chờ hết 15 giây rồi in `Qua thoi gian cho thong bao SubmissionGraded.`
* **Giải thích:** Vì `mandatory: false` và bên phát không biết ai nhận, RabbitMQ vẫn nhận tin có routing key `"submission.grade"`. Do hàng đợi thông báo chỉ bind `"submission.graded"` nên không khớp mẫu và exchange âm thầm bỏ qua sự kiện.
* **Ảnh minh chứng:** trong thư mục `/anh`

### PT4 – Chống xử lý trùng (Idempotency)

* **Thao tác:** Trong `PubSubDemo`, bật `order.*`, chạy `EventPublisher -- dup` khi **có** khối `if (!processedIds.TryAdd(...))`; sau đó comment cả khối đó lại (`Ctrl+/`), khởi động lại subscriber và chạy `dup` lần nữa. *(Chụp xong đã bỏ comment lại.)*
* **Dự đoán trước khi chạy:** Khi bật chống trùng, subscriber chỉ xử lý lần 1 và bỏ qua lần 2; khi tắt chống trùng, cùng một `EventId` bị xử lý cả 2 lần.
* **Kết quả thực tế:** Lần đầu (có khối chống trùng) in `Nhan` 1 lần và `Bo qua trung lap: EVT-0686-...` ở lần 2. Lần sau (đã comment) in `Nhan` cả 2 lần với cùng một `EventId`.
* **Giải thích:** RabbitMQ đảm bảo giao tin ít nhất một lần (*at-least-once*) nên tin trùng có thể xảy ra. Dùng `ConcurrentDictionary` để ghi nhớ `EventId` giúp bỏ qua tin đã xử lý mà vẫn `BasicAckAsync` để RabbitMQ xóa tin khỏi hàng đợi. Trong hệ thống thật, nếu không chống trùng với sự kiện "đã thanh toán", khách hàng có thể bị trừ tiền hoặc tạo đơn hàng hai lần.
* **Ảnh minh chứng:** trong thư mục `/anh`

## 5. Ảnh chụp minh chứng

Toàn bộ ảnh chụp kết quả kiểm thử (B1–B6) và ảnh phá thử (PT1–PT4) được lưu trong thư mục `/anh`.

## 6. Trả lời câu hỏi mở rộng

* **Làm sao để `Submission.Api` cập nhật trạng thái từ `Processing` sang `Graded` (ca E6-5) mà không để `Grading.Worker` gọi trực tiếp `Submission.Api`?**
  Cho chính `Submission.Api` đóng thêm vai trò **subscriber**: tạo một hàng đợi bền riêng (ví dụ `edusubmit.submissions.submission-graded`), bind vào exchange `edusubmit.submission.events` với routing key `submission.graded`, rồi chạy `BackgroundService` nghe sự kiện để tự cập nhật trạng thái trong `SubmissionStore`. Khi đó `Grading.Worker` vẫn hoàn toàn không biết đến `Submission.Api`.

* **Trong BT3 (ghi `notifications.jsonl`), vì sao khi ghi tệp lỗi nên dùng `BasicNackAsync(..., requeue: false)` thay vì `requeue: true`?**
  Nếu để `requeue: true` trong khi lỗi mang tính bền vững (ví dụ đầy ổ cứng, sai quyền ghi, tệp bị khóa), RabbitMQ sẽ lập tức giao lại tin đó vô hạn lần gây vòng lặp tin độc (*poison message*), làm nghẽn consumer và tăng tải hệ thống.