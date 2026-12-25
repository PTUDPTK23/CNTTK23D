# Bài 7 - Event-driven Pub/Sub

## Ảnh từng bước

| Bước | Nội dung | Ảnh |
| --- | --- | --- |
| B1 | RabbitMQ với MSSV của mình | ![B1](anh/B1.png) |
| B2 | PubSubDemo: publisher và ba subscriber | ![B2](anh/B2.png) |
| B3 | Bindings của topic exchange | ![B3](anh/B3.png) |
| B4 | EduSubmit: client nhận điểm qua SignalR | ![B4](anh/B4.png) |
| B5 | RabbitMQ Connections của Grading.Worker và Notification.Api | ![B5](anh/B5.png) |
| B6 | requests.http: Processing và Graded | ![B6](anh/B6.png) |
| B7 | Analytics.Worker nhận submission.received và submission.graded | ![B7](anh/B7.png) |

## Kết quả phá thử

| Ca | Thao tác | Kết quả | Giải thích | Ảnh |
| --- | --- | --- | --- | --- |
| PT1 | Phát order.created.v2 với order.*; thêm order.# và # | order.* không nhận; order.# và # nhận | * khớp đúng một từ, còn # khớp không hoặc nhiều từ | ![PT1](anh/PT1.png) |
| PT2 | Tắt Notification.Api, nộp hai bài rồi bật lại | Khi tắt: Ready 2, Consumers 0; bật lại thì nhận cả hai event | Queue durable vẫn tồn tại và được bind khi subscriber tắt | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | Tạm đổi routing key thành submission.grade | Worker phát, Notification.Api không nhận và client hết 15 giây | Không có binding khớp khóa sai nên event không được chuyển vào queue thông báo | ![PT3](anh/PT3.png) |
| PT4 | Phát trùng cùng EventId, có rồi bỏ TryAdd | Có TryAdd thì bỏ qua lần trùng; bỏ TryAdd thì xử lý hai lần | RabbitMQ giao ít nhất một lần; subscriber cần chống xử lý trùng | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

## Ba câu giải thích

### 1. Sự kiện khác yêu cầu thế nào? Vì sao Grading.Worker không gọi Notification.Api bằng HTTP?

Yêu cầu cần một bên xử lý và trả lời; sự kiện ghi lại việc đã xảy ra để nhiều bên tự đăng ký nhận. Với submission 37401, Submission.Api đưa job vào queue, Grading.Worker chấm được 8 điểm rồi phát `submission.graded`; Notification.Api nhận event và gửi SignalR tới client. Worker không gọi HTTP tới Notification.Api nên có thể thêm subscriber mà không sửa worker.

### 2. Vì sao mỗi subscriber cần một queue riêng? So với Bài 6 thì khác gì?

Các worker Bài 6 dùng chung một queue để chia nhau xử lý job. Subscriber Pub/Sub cần queue riêng để mỗi dịch vụ nhận một bản sao của event. Ở PT1, `order.*` không nhận `order.created.v2`, còn `order.#` và `#` đều nhận vì mẫu `#` khớp nhiều từ.

### 3. Vì sao worker phát event trước rồi mới ack? Subscriber cần làm gì khi RabbitMQ giao lại?

Worker chỉ ack job sau khi publish `submission.graded` thành công, tránh xóa job trước khi tạo event. Nếu worker publish xong nhưng dừng trước ack, RabbitMQ có thể giao job lại và phát event trùng. Subscriber cần lưu EventId đã xử lý; PT4a bỏ qua bản trùng, PT4b khi bỏ kiểm tra thì xử lý hai lần.
