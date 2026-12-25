# Bài 7 – Event-driven và Pub/Sub với RabbitMQ

- **Họ và tên:** Nguyễn Tuấn Anh
- **MSSV:** DTC245200502 (`dtc245200502`)
- **RabbitMQ node:** `rabbit@rmq-dtc245200502`
- **Mã sự kiện (PubSubDemo):** `EVT-0502-xxxxxx`
- **Mã bài nộp (EduSubmit):** `50201`, `50202`, `50203`, ...

---

## 1. Ảnh minh chứng các bước (B1–B6)

| Ảnh | Bước | Mô tả & Kết quả thực tế | Minh chứng |
| :--- | :--- | :--- | :--- |
| **B1a, B1b** | Bước 0 – RabbitMQ | Lệnh `docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200502 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management`, log khởi động hiện `node : rabbit@rmq-dtc245200502` | ![B1a](anh/B1a.png)<br>![B1b](anh/B1b.png) |
| **B2** | PubSubDemo chạy | 4 cửa sổ trên 1 màn hình (`09:28:13`–`09:28:15`): Publisher phát 5 sự kiện (`EVT-0502-84dc3c`, `c95ee1`, `710956`, `8a6b87`, `0bd22d`); `order.*` nhận 3, `user.*` nhận 2, `#` nhận đủ 5 | ![B2](anh/B2.png) |
| **B3** | Bindings | Tab Exchanges → `demo.events` (`Type: topic`, `durable: true`), bảng Bindings 3 dòng (`demo.subscriber.hash` ← `#`, `demo.subscriber.order.star` ← `order.*`, `demo.subscriber.user.star` ← `user.*`), góc phải `rabbit@rmq-dtc245200502` | ![B3](anh/B3.png) |
| **B4** | EduSubmit 7.3 chạy | 4 cửa sổ: bài `50201` nộp lúc `09:34:14`, Worker chấm & phát lúc `09:34:16`, Client nhận SignalR `score=8` lúc `09:34:16` (~2 giây); bài `50202` nộp `09:42:51` → nhận SignalR `09:42:53` (`score=8`) | ![B4](anh/B4.png) |
| **B5** | Connections | Tab Connections hiển thị 2 kết nối `running`: `Grading.Worker-dtc245200502`, `Notification.Api-dtc245200502`, cluster `rabbit@rmq-dtc245200502` | ![B5](anh/B5.png) |
| **B6** | `requests.http` | VS Code: bên trái `requests.http` (`@id = 50201`), bên phải phản hồi ca 5 `HTTP/1.1 200 OK`: `submissionId: 50201`, `studentId: "dtc245200502"`, `score: 8`, `status: "Graded"` | ![B6](anh/B6.png) |

---

## 2. Bài tập cộng điểm – BT1: `Analytics.Worker` (ảnh B7)

- Thêm dịch vụ thứ ba **`Analytics.Worker`** nghe cả `submission.received` (phát từ `Submission.Api`) và `submission.graded` (phát từ `Grading.Worker`) thông qua hàng đợi bền riêng `edusubmit.analytics.submission-events`, **không sửa dòng nào** ở `Grading.Worker` và `Notification.Api`.
- **Kết quả thực tế (mã bài `50201`):**
  - `[10:18:45] submission.received` (`"SubmissionId":50201,"StudentId":"dtc245200502"`) → `Thong ke: da nhan 1 bai, da cham 0 bai`
  - `[10:18:47] submission.graded` (`"SubmissionId":50201,"Score":8,"Status":"Graded"`) → `Thong ke: da nhan 1 bai, da cham 1 bai`

![B7](anh/B7.png)

---

## 3. Kết quả phá thử (PT1–PT4)

| Ca | Thao tác | Dự đoán (trước khi chạy) | Kết quả thực tế | Giải thích | Ảnh |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **PT1** | PubSubDemo: thêm subscriber `order.#`, phát `order.created.v2` | `order.*` không nhận, `order.#` nhận | Publisher phát `EVT-0502-567d11` (`order.created.v2`, 164 byte) lúc `10:28:32`. `order.*` không in dòng `Nhan:` nào; `order.#` nhận `EVT-0502-567d11 [order.created.v2] v1.0 - Su kien order.created.v2 #1` | `*` chỉ khớp đúng 1 từ sau `order.`, còn `order.created.v2` có 2 từ (`created.v2`). `#` khớp 0 hoặc nhiều từ nên khớp được. | ![PT1](anh/PT1.png) |
| **PT2** | Tắt `Notification.Api`, nộp 2 bài (ca 3), rồi bật lại | Sự kiện không mất mà nằm chờ trong hàng đợi | `Notification.Api` đã tắt (`Application is shutting down...`). `Submission.Api` nhận 2 bài `50201`, `50202`; Worker chấm xong lúc `10:37:52` và `10:37:57` (`score=8`). Tab Queues hiện `edusubmit.notifications.submission-graded` **`Ready = 2`**. Khi bật lại `Notification.Api`, queue về `Consumers = 1, Ready = 0` và `Notification.Api` nhận bù đủ cả `50201`, `50202` | Hàng đợi `edusubmit.notifications.submission-graded` khai báo `durable: true`, `autoDelete: false` nên vẫn tồn tại và giữ binding khi dịch vụ tắt. | ![PT2a](anh/PT2a.png)<br>![PT2b](anh/PT2b.png) |
| **PT3** | Worker sửa tạm `routingKey: "submission.grade"` (thiếu chữ `d`) | Không báo lỗi nhưng Client không nhận được điểm | `Submission.Api` nhận bài `50203`; Worker chấm lúc `10:49:36` (`score=8`) và vẫn in `Da phat event submission.graded.` không lỗi; `Notification.Api` không nhận được sự kiện cho `50203`; Client nộp lúc `10:49:34`, chờ 15s rồi báo `Qua thoi gian cho thong bao SubmissionGraded.` | Không có binding nào khớp `submission.grade` nên exchange bỏ tin lặng lẽ (`mandatory: false`). Cần dùng hằng số trong `EduSubmit.Contracts` để tránh gõ sai chuỗi tay. | ![PT3](anh/PT3.png) |
| **PT4** | PubSubDemo phát `-- dup` khi có và khi comment khối `TryAdd` | Có `TryAdd`: bỏ qua lần 2. Comment: xử lý cả 2 lần | **PT4a** (`10:57:23`, có `TryAdd`): phát 2 lần `EVT-0502-37f3ec` → `order.*` in `Nhan` lần 1 rồi `Bo qua trung lap: EVT-0502-37f3ec`. **PT4b** (`11:02:54`, đã comment dòng 59–64): phát 2 lần `EVT-0502-9208fb` → `order.*` in `Nhan` cả 2 lần (`11:02:54` lần 1, `11:02:55` lần 2 - TRUNG) | RabbitMQ giao tin ít nhất 1 lần (at-least-once). Subscriber phải lưu `EventId` đã xử lý để đảm bảo tính bất biến (idempotency), tránh xử lý trùng. | ![PT4a](anh/PT4a.png)<br>![PT4b](anh/PT4b.png) |

---

## 4. Ba câu giải thích

### Câu 1: Sự kiện khác yêu cầu thế nào? Vì sao `Grading.Worker` không gọi `Notification.Api` bằng HTTP?
- **Yêu cầu (Request)** là mệnh lệnh giao tiếp điểm-điểm, bên gửi biết rõ địa chỉ bên nhận và thường chờ phản hồi đồng bộ (ví dụ: `POST /api/submissions`). **Sự kiện (Event)** là thông báo một sự thật đã xảy ra ở thì quá khứ (`submission.graded`), phát kiểu bắn-và-quên (1-nhiều) lên exchange, bên phát không biết ai sẽ nhận.
- `Grading.Worker` không gọi trực tiếp `Notification.Api` bằng HTTP để **giảm phụ thuộc (loose coupling)**: như ở **PT2**, khi `Notification.Api` tắt thì Worker vẫn chấm xong `50201`, `50202` bình thường; và ở **BT1 (ảnh B7)**, thêm hẳn dịch vụ mới `Analytics.Worker` cũng **0 dòng sửa** ở `Grading.Worker` và `Notification.Api`.
- **Luồng thực tế trên máy (mã bài `50201`, ảnh B4):**
  `Submission.RealtimeClient` --(`POST :5200`, `09:34:14`)--> `Submission.Api` (`202 Processing`, mã `50201`) --(queue `edusubmit.grading.jobs`)--> `Grading.Worker` (chấm 2s, `score=8`, `09:34:16`) --(exchange `edusubmit.submission.events`, key `submission.graded`)--> queue `edusubmit.notifications.submission-graded` --> `Notification.Api` (`:5300`) --(SignalR group `submission:50201`, `09:34:16`)--> `Submission.RealtimeClient`.

### Câu 2: Vì sao mỗi subscriber cần một hàng đợi riêng? So với Bài 6 (nhiều worker chung hàng đợi).
- Trong **Pub/Sub (Bài 7)**, mỗi subscriber tạo hàng đợi riêng (`demo.subscriber.order.star`, `demo.subscriber.user.star`, `demo.subscriber.hash`) và bind vào exchange theo mẫu của mình. Khi Publisher phát 5 sự kiện lúc `09:28:13` (ảnh **B2**), exchange sao chép tin tới mọi hàng đợi khớp: `order.*` nhận 3 (`EVT-0502-84dc3c`, `EVT-0502-c95ee1`, `EVT-0502-710956`), `user.*` nhận 2 (`EVT-0502-8a6b87`, `EVT-0502-0bd22d`), `#` nhận đủ 5 (cùng `EventId` ở cả 3 cửa sổ). Ở **PT1**, `order.#` nhận được `EVT-0502-567d11 [order.created.v2]` còn `order.*` không nhận.
- Ngược lại, ở **Bài 6 (Work Queue)**, nhiều worker dùng **chung một hàng đợi** (`edusubmit.grading.jobs`) để chia tải (competing consumers): mỗi job chỉ được giao cho đúng 1 worker.

### Câu 3: Vì sao Worker phát sự kiện trước, ack job sau? RabbitMQ giao "ít nhất một lần" thì subscriber phải làm gì?
- Worker phải **publish sự kiện `submission.graded` trước rồi mới `BasicAck` job**: nếu tiến trình sập ở giữa hai bước, job chưa ack sẽ được RabbitMQ giao lại cho worker chấm và phát lại (có thể trùng nhưng không mất kết quả). Nếu ack trước rồi sập trước khi publish, job bị xóa vĩnh viễn và kết quả bị mất hoàn toàn.
- Vì RabbitMQ đảm bảo giao tin **ít nhất một lần (at-least-once)**, subscriber có thể nhận trùng cùng một sự kiện. Do đó subscriber phải tự chống trùng (idempotency) bằng cách lưu lại `EventId` đã xử lý (như `ConcurrentDictionary` ở **PT4**: khi bật `TryAdd` ở **PT4a**, mã `EVT-0502-37f3ec` chỉ xử lý 1 lần, lần 2 in `Bo qua trung lap` và vẫn ack; khi comment đi ở **PT4b**, mã `EVT-0502-9208fb` bị xử lý 2 lần lúc `11:02:54` và `11:02:55`).
