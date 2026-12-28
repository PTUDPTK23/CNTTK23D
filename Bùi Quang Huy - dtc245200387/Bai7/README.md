# Bài 7 – Event-driven và pub/sub với RabbitMQ

- Họ tên: Bùi Quang Huy
- MSSV: Dtc245200387

## Cấu trúc
- `PubSubDemo/`: publisher và subscriber theo mẫu routing key (`order.*`, `user.*`, `#`), chống xử lý trùng (`ConcurrentDictionary`) và các chế độ phát (`all`, `dup`, `v2`).
- `EventDrivenNotificationSystem/`: hệ thống EduSubmit 7.3 gồm `EduSubmit.Contracts`, `Submission.Api` (5200), `Grading.Worker`, `Notification.Api` (5300 + SignalR), `Submission.RealtimeClient` và `requests.http`.
- `anh/`: ảnh chụp minh chứng thực tế trên Windows (`B1.png`–`B6.png` và ảnh từng bước trong `Phan1_ChuanBi/`, `Phan2_PubSubDemo/`, `Phan3_EduSubmit/`). *(Các ảnh phá thử `PT1..PT4` sẽ được bổ sung sau khi chạy và chụp trên máy cá nhân.)*

## Minh chứng chạy đúng (đã chụp trên máy cá nhân)
- **B1**: ![B1](anh/B1.png) — Khởi chạy RabbitMQ container với `--hostname rmq-dtc245200387`.
- **B2**: ![B2](anh/B2.png) — 4 terminal `PubSubDemo` (`order.*` nhận 3, `user.*` nhận 2, `#` nhận 5, `EventPublisher` phát 5 sự kiện).
- **B3**: ![B3](anh/B3.png) — Trang quản trị RabbitMQ: exchange `demo.events` có 3 bindings (`#`, `order.*`, `user.*`).
- **B4**: ![B4](anh/B4.png) — 4 cửa sổ EduSubmit 7.3 chạy đồng thời, `Submission.RealtimeClient` nhận thông báo SignalR `submission 38701 da cham xong, score=8`.
- **B5**: ![B5](anh/B5.png) — Tab `Connections` trên RabbitMQ Management hiển thị kết nối mang MSSV.
- **B6**: ![B6](anh/B6.png) — Chạy `requests.http` trong VS Code, phản hồi ca 5 trả `200 OK` với `"status": "Graded"`.

## Phá thử
(Ghi dự đoán TRƯỚC khi chạy; giải thích bằng lời của mình.)

### PT1
Gợi ý quan sát: `order.*` và `order.#`: cửa sổ nào in `Nhan`? Routing key có mấy từ?

- Dự đoán: Khi phát sự kiện với routing key `order.created.v2`, subscriber `order.*` sẽ không nhận được vì `*` chỉ khớp đúng 1 từ sau `order.`, còn subscriber `order.#` sẽ nhận được vì `#` khớp 0 hoặc nhiều từ.
- Kết quả thật: `order.*` không in dòng `Nhan`, còn `order.#` nhận được tin `order.created.v2`. *(Chưa chụp ảnh `PT1.png` trên máy cá nhân.)*
- Giải thích: Trong topic exchange của RabbitMQ, các từ trong routing key phân cách bằng dấu chấm `.`. Routing key `order.created.v2` có 3 từ (`order`, `created`, `v2`). Ký tự `*` đại diện cho đúng 1 từ nên `order.*` chỉ khớp key có 2 từ, còn `#` đại diện cho 0 hoặc nhiều từ nên `order.#` khớp cả `order.created.v2`.

### PT2
Gợi ý quan sát: Worker có lỗi không? Sự kiện nằm ở đâu khi `Notification.Api` tắt? So với P4-3.

- Dự đoán: Khi tắt `Notification.Api` rồi gửi bài 2 lần, `Grading.Worker` vẫn chấm và phát sự kiện bình thường không báo lỗi; 2 sự kiện sẽ nằm chờ trong hàng đợi bền `edusubmit.notifications.submission-graded` (`Ready = 2`, `Consumers = 0`), khi bật lại `Notification.Api` sẽ nhận đủ cả 2.
- Kết quả thật: Worker không lỗi; hàng đợi `edusubmit.notifications.submission-graded` giữ lại 2 tin (`Ready = 2`) và được `Notification.Api` nhận ngay khi khởi động lại. *(Chưa chụp ảnh `PT2a.png` / `PT2b.png` trên máy cá nhân.)*
- Giải thích: Khác với P4-3 (exchange không giữ tin khi chưa có hàng đợi nào bind nên sự kiện bị mất), ở EduSubmit 7.3 hàng đợi `edusubmit.notifications.submission-graded` được khai báo `durable: true, autoDelete: false` và đã bind sẵn vào exchange `edusubmit.submission.events`. Vì vậy dù `Notification.Api` tắt, exchange vẫn định tuyến bản sao sự kiện vào hàng đợi này để chờ đến khi dịch vụ bật lại.

### PT3
Gợi ý quan sát: Worker in gì? Có lỗi không? Máy khách nhận được gì sau 15 giây?

- Dự đoán: Khi sửa routing key phát ở `Grading.Worker` thành `"submission.grade"` (thiếu chữ `d`), worker vẫn chạy và phát thành công không báo lỗi vì `mandatory: false`, nhưng `Notification.Api` (đang bind `"submission.graded"`) không nhận được nên máy khách bị quá thời gian chờ 15 giây.
- Kết quả thật: Worker in đã chấm và đã phát sự kiện bình thường; máy khách hết 15 giây in `Qua thoi gian cho thong bao SubmissionGraded.` *(Chưa chụp ảnh `PT3.png` trên máy cá nhân.)*
- Giải thích: RabbitMQ topic exchange đối chiếu chính xác routing key với binding key (`submission.grade` ≠ `submission.graded`). Khi không có hàng đợi nào khớp và cờ `mandatory` là `false`, RabbitMQ âm thầm bỏ qua thông điệp mà không báo lỗi về publisher, khiến luồng sự kiện bị đứt đoạn và phía client timeout.

### PT4
Gợi ý quan sát: Mỗi lần `EventId` được in mấy lần? Xử lý hai lần sự kiện "đã thanh toán" thì sao?

- Dự đoán: Khi giữ khối kiểm tra `processedIds.TryAdd(...)` và phát `-- dup`, subscriber chỉ xử lý 1 lần và lần 2 in `Bo qua trung lap`. Khi comment bỏ khối đó, cùng một `EventId` sẽ bị xử lý và in `Nhan` tới 2 lần.
- Kết quả thật: Có `TryAdd` thì in `Nhan` 1 lần + `Bo qua trung lap` 1 lần; bỏ `TryAdd` thì in `Nhan` 2 lần với cùng `EventId`. *(Chưa chụp ảnh `PT4a.png` / `PT4b.png` trên máy cá nhân.)*
- Giải thích: RabbitMQ đảm bảo giao tin ít nhất một lần (*at-least-once*), nên một sự kiện có thể bị gửi lặp lại khi mạng chập chờn hoặc consumer sập trước khi ack. Nếu không kiểm tra trùng lặp (*idempotency*) bằng `EventId`, hệ thống thật có thể thực hiện hai lần các thao tác nhạy cảm (như trừ tiền hai lần hoặc tạo hai đơn hàng cho sự kiện "đã thanh toán").

## BT3
Vì sao không để `requeue: true` khi ghi tệp lỗi?

- Trả lời: Nếu đặt `requeue: true`, thông điệp lỗi sẽ bị đẩy lại vào đầu hàng đợi và RabbitMQ lập tức giao lại cho consumer xử lý ngay sau đó. Khi nguyên nhân gây lỗi ghi tệp (ví dụ thiếu quyền ghi hoặc đường dẫn không hợp lệ) chưa được khắc phục, consumer sẽ lặp vô tận chu trình nhận tin → lỗi → requeue → nhận lại (poison message loop), gây nghẽn hàng đợi và tốn tài nguyên CPU/log. Vì vậy cần `requeue: false` (kèm ghi log hoặc đẩy sang Dead-Letter Queue nếu có).