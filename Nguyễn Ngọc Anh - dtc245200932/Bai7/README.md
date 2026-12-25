# Báo cáo thực hành Bài 7 – Lập trình hướng sự kiện (RabbitMQ + SignalR)

- **Sinh viên thực hiện:** Nguyễn Ngọc Anh
- **MSSV:** `dtc245200932` (4 số cuối: `0932`, mã bài nộp bắt đầu từ `93201`)
- **Node RabbitMQ:** `rabbit@rmq-dtc245200932`

---

## 1. Kết quả thực hiện các bước (B1 – B6)

| Bước | Nội dung thực hiện | Ảnh minh họa |
| :--- | :--- | :--- |
| **B1** | Khởi chạy RabbitMQ với `--hostname rmq-dtc245200932` và kiểm tra trang quản trị Overview | ![B1](anh/B1.png) |
| **B2** | Chạy `PubSubDemo` với 3 subscriber (`order.*`, `user.*`, `#`) và 1 publisher phát 5 sự kiện `EVT-0932-...` | ![B2](anh/B2.png) |
| **B3** | Kiểm tra bảng Bindings của Topic Exchange `demo.events` trên RabbitMQ Management | ![B3](anh/B3.png) |
| **B4** | Chạy toàn hệ thống EduSubmit 7.3 (`Submission.Api`, `Notification.Api`, `Grading.Worker`, `RealtimeClient`) nhận điểm `score=8` qua SignalR cho bài `93201` | ![B4](anh/B4.png) |
| **B5** | Kiểm tra tab Connections trên RabbitMQ thấy rõ `Grading.Worker-dtc245200932` và `Notification.Api-dtc245200932` | ![B5](anh/B5.png) |
| **B6** | Kiểm thử `requests.http` Ca 5 (`GET /api/submissions/93201/notifications`) trả về `200 OK` (`Graded`, `score=8`) | ![B6](anh/B6.png) |

---

## 2. Kết quả 4 thí nghiệm phá thử (PT1 – PT4)

| Ca phá thử | Dự đoán trước khi chạy | Kết quả thực tế | Giải thích nguyên nhân | Ảnh minh họa |
| :--- | :--- | :--- | :--- | :--- |
| **PT1** (Khóa 3 cấp `order.created.v2`) | Subscriber `order.*` sẽ không nhận được; chỉ `order.#` và `#` nhận được. | Đúng như dự đoán: `order.*` bỏ qua, `order.#` và `#` nhận được sự kiện `EVT-0932-f7646d`. | Ký tự `*` trong Topic Exchange chỉ khớp đúng 1 từ (1 cấp), còn `#` khớp 0 hoặc nhiều từ cách nhau bởi dấu chấm. | ![PT1](anh/PT1.png) |
| **PT2** (Tắt `Notification.Api`, nộp 2 bài, bật lại) | Sự kiện chấm xong không bị mất mà nằm chờ trong hàng đợi bền; khi bật lại sẽ tự động nhận đủ 2 sự kiện. | Khi tắt `Notification.Api`, nộp 2 bài `93203` và `93204`, hàng đợi `edusubmit.notifications.submission-graded` giữ `Ready = 2`. Khi bật lại, `Notification.Api` tự nhận ngay cả 2 sự kiện. | Hàng đợi được khai báo `durable: true, autoDelete: false` và bind sẵn với exchange nên broker lưu giữ tin nhắn an toàn khi consumer tạm ngừng. | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| **PT3** (Gõ sai `routingKey` thành `"submission.grade"`) | Worker vẫn phát sự kiện bình thường không báo lỗi, nhưng `Notification.Api` không nhận được nên client chờ quá 15 giây. | Worker báo đã phát sự kiện cho bài `93205` (`score=8`), nhưng client hết 15s báo `"Qua thoi gian cho thong bao SubmissionGraded."`. | Broker không tìm thấy hàng đợi nào bind với khóa `"submission.grade"` nên tự động loại bỏ thông điệp (drop) mà không báo lỗi ngược lại cho publisher. | ![PT3](anh/PT3.png) |
| **PT4** (Gửi trùng `EventId` có và không có `TryAdd`) | Khi có `TryAdd`, sự kiện trùng lần 2 bị bỏ qua; khi tắt `TryAdd`, subscriber xử lý 2 lần. | Với `TryAdd`, subscriber in `"Bo qua trung lap: EVT-0932-fe737f"`. Khi comment `TryAdd`, subscriber xử lý `EVT-0932-dd1d10` 2 lần liên tiếp. | Cơ chế *at-least-once delivery* có thể gửi lặp thông điệp; lưu `EventId` vào `ConcurrentDictionary` giúp đảm bảo tính lũy đẳng (idempotency). | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

---

## 3. Trả lời câu hỏi giải thích

1. **Vì sao `Submission.Api` khi gọi `GET /api/submissions/93201` vẫn trả về trạng thái `Processing` trong khi `Notification.Api` đã trả về `Graded` (`score=8`)?**
   - Theo kiến trúc hướng sự kiện (Event-Driven), `Submission.Api` chỉ làm nhiệm vụ tiếp nhận bài nộp (`93201`), đẩy lệnh chấm vào hàng đợi `edusubmit.grading.jobs` và trả về `202 Accepted` (`Processing`). Sau khi `Grading.Worker` chấm xong lúc `09:39:19`, worker phát sự kiện `SubmissionGradedEvent` lên exchange `edusubmit.submission.events` thay vì gọi ngược lại `Submission.Api`. `Notification.Api` đăng ký nhận sự kiện này nên cập nhật ngay kết quả `Graded` (`score=8`), giúp tách biệt hoàn toàn hai dịch vụ (loose coupling).

2. **Tại sao cần dùng Topic Exchange (`edusubmit.submission.events`) thay vì gửi thẳng vào hàng đợi của `Notification.Api`?**
   - Dùng Topic Exchange giúp mở rộng hệ thống dễ dàng mà không phải sửa code của `Grading.Worker`. Trong tương lai, nếu có thêm dịch vụ thống kê điểm hoặc gửi email phụ huynh, các dịch vụ mới chỉ cần tạo hàng đợi riêng và bind vào `edusubmit.submission.events` với routing key `submission.graded` (hoặc `submission.#`).

3. **Ý nghĩa của việc gọi `BasicPublishAsync` phát sự kiện TRƯỚC rồi mới gọi `BasicAckAsync` xác nhận job trong `Grading.Worker` là gì?**
   - Nhằm đảm bảo không bị mất dữ liệu nếu worker gặp sự cố sập nguồn đột ngột giữa chừng: nếu ack job trước khi phát sự kiện mà worker bị tắt ngay sau đó, bài nộp `93201` sẽ biến mất khỏi hàng đợi chấm mà sự kiện kết quả vẫn chưa được phát đi. Phát sự kiện trước rồi mới ack đảm bảo sự kiện đã tới broker an toàn trước khi xóa job.
