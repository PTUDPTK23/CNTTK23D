# Bài 7 – Event-driven và pub/sub với RabbitMQ

- **Họ tên:** Đinh Hà Ngọc Minh
- **MSSV:** `dtc245200843`
- **RabbitMQ node:** `rabbit@rmq-dtc245200843`

## 1. Bảng ảnh các bước (B1–B6)

| Ảnh | Bước | Nội dung |
| --- | --- | --- |
| B1 | Bước 0 – RabbitMQ | [anh/B1.png] |
| B2 | PubSubDemo chạy 4 cửa sổ | [anh/B2.png] |
| B3 | Exchange `demo.events` → Bindings (3 dòng) | [anh/B3.png] |
| B4 | EduSubmit 7.3 chạy 4 cửa sổ (`84301`, `score=8`) | [anh/B4.png] |
| B5 | Tab Connections (`Grading.Worker-dtc245200843`, `Notification.Api-dtc245200843`) | [anh/B5.png] |
| B6 | `requests.http` ca 5 (`200 Graded`, `84301`) | [anh/B6.png] |

## 2. Bảng 4 ca phá thử (PT1–PT4)

> Ghi dự đoán **trước khi chạy**, sau khi chụp ảnh nhớ cập nhật cột **Kết quả thật** đúng với ảnh của bạn.

| # | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
| --- | --- | --- | --- | --- | --- |
| PT1 | PubSubDemo: thêm `order.#`, phát `order.created.v2` | `order.*` không nhận; `order.#` và `#` nhận | *(điền sau khi chạy)* | `*` khớp đúng 1 từ sau `order.`, khóa `order.created.v2` có 3 từ nên `order.*` bỏ qua không báo lỗi; `#` khớp 0 hoặc nhiều từ nên `order.#` và `#` vẫn nhận. | [anh/PT1.png] |
| PT2 | Tắt `Notification.Api`, gửi ca 3 hai lần, sau đó bật lại | Sự kiện nằm chờ trong hàng đợi bền | *(điền mã 2 bài nhận lại sau khi bật)* | Hàng đợi `edusubmit.notifications.submission-graded` khai báo `durable: true, autoDelete: false` và vẫn được bind vào exchange nên sự kiện không mất khi tắt dịch vụ. | [anh/PT2a.png] [anh/PT2b.png] |
| PT3 | Sửa tạm `Grading.Worker`: `routingKey: "submission.grade"` | Không có binding khớp nên mất sự kiện | *(điền kết quả từ ảnh)* | Exchange không tìm thấy hàng đợi khớp, do `mandatory: false` nên RabbitMQ âm thầm bỏ tin và worker vẫn in log thành công; máy khách hết 15 giây báo quá thời gian. **Đã sửa lại sau khi chụp.** | [anh/PT3.png] |
| PT4 | PubSubDemo: chế độ `dup` có và không có `TryAdd` | Có `TryAdd` bỏ qua lần 2; bỏ `TryAdd` xử lý 2 lần | *(điền mã `EVT-0843-...`)* | RabbitMQ giao ít nhất một lần (at-least-once) nên subscriber phải tự nhớ `EventId` để đảm bảo idempotency; nếu bỏ kiểm tra sẽ xử lý trùng sự kiện. **Đã bỏ comment sau khi chụp.** | [anh/PT4a.png] [anh/PT4b.png] |

## 3. Ba câu giải thích

### Câu 1: Sự kiện khác yêu cầu thế nào? Vì sao `Grading.Worker` không gọi `Notification.Api` bằng HTTP?
- **Yêu cầu (Request)** là mệnh lệnh điểm–điểm, bên gửi biết địa chỉ bên nhận và thường chờ phản hồi (ví dụ `POST /api/submissions` trả `202 Accepted` kèm mã `84301`).
- **Sự kiện (Event)** là sự thật đã xảy ra ở thì quá khứ (ví dụ `submission.graded`, `order.created`), bên phát chỉ gửi lên exchange và không biết ai sẽ nhận.
- `Grading.Worker` không gọi trực tiếp `Notification.Api` qua HTTP để giảm phụ thuộc: khi `Notification.Api` tạm tắt hoặc cần thêm dịch vụ mới (như `Analytics.Worker`), không phải sửa code của worker.
- Luồng thực tế trên máy: `RealtimeClient` → (`POST :5200`, `08:53:10`) → `Submission.Api` (`84301`, `Processing`) → queue `edusubmit.grading.jobs` → `Grading.Worker` (chấm `score=8`, phát `submission.graded` lúc `08:53:12`) → exchange `edusubmit.submission.events` → queue `edusubmit.notifications.submission-graded` → `Notification.Api` → SignalR nhóm `submission:84301` → `RealtimeClient` (`08:53:12`, tổng ~2 giây).

### Câu 2: Vì sao mỗi subscriber một hàng đợi riêng? So với Bài 6.
- Ở **Bài 6**, nhiều worker **chung một hàng đợi** (`edusubmit.grading.jobs`) để **chia nhau** công việc (mỗi job chỉ đến 1 worker).
- Ở **Bài 7**, mỗi subscriber có **hàng đợi riêng** bind vào exchange để mỗi bên nhận một **bản sao** sự kiện. Trong **B2**, khi publisher phát 5 sự kiện (`EVT-0843-97f5b1`, `EVT-0843-03ad15`, `EVT-0843-6b1ef1`, `EVT-0843-24b27d`, `EVT-0843-6a295b`), `order.*` nhận đúng 3 sự kiện đơn hàng, `user.*` nhận 2 sự kiện người dùng và `#` nhận cả 5. Trong **PT1**, việc dùng mẫu bind quyết định chính xác hàng đợi nào nhận bản sao sự kiện.

### Câu 3: Vì sao worker phát trước, ack sau? RabbitMQ giao "ít nhất một lần" thì subscriber phải làm gì?
- Nếu ack job trước rồi mới phát sự kiện, lỡ worker sập ở giữa thì job đã bị xóa khỏi hàng đợi và sự kiện không bao giờ được phát (**mất kết quả**). Phát `submission.graded` **trước** rồi mới `BasicAckAsync` đảm bảo nếu sập giữa chừng thì job được giao lại (chấp nhận **có thể trùng** thay vì mất).
- Vì RabbitMQ giao tin kiểu **ít nhất một lần (at-least-once)**, subscriber phải **chống xử lý trùng (idempotent)** bằng cách lưu các `EventId` đã xử lý (`ConcurrentDictionary` như trong `EventSubscriber`, hoặc CSDL/Redis trong hệ thống thật) — nếu gặp lại mã cũ thì bỏ qua xử lý nhưng **vẫn ack** để xóa tin khỏi hàng đợi, như thấy ở **PT4**.