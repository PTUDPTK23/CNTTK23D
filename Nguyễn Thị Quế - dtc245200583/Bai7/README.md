# Bài 7 – dtc245200583

## Môi trường và cách chạy

- Windows, .NET SDK 8.0.427; mọi project target `net8.0`.
- Docker Desktop không dùng được trên máy này. Máy đã có RabbitMQ Windows service 4.4.2, đang chạy trên `localhost:5672`; management UI ở `http://localhost:15672` (guest/guest). Node hiện có tên `rabbit@Admin-PC`, nên hostname trong đề `rmq-dtc245200583` không áp dụng được nếu không đổi cấu hình/dữ liệu service. Ứng dụng vẫn gắn MSSV vào toàn bộ tên kết nối, log và payload.
- Chạy PubSubDemo: vào `Bai7/PubSubDemo`, build solution, rồi mở 3 terminal cho subscriber `order.*`, `user.*`, `#`; terminal thứ tư chạy publisher.
- Chạy EduSubmit: vào `Bai7/EventDrivenNotificationSystem`, build solution; mở terminal riêng chạy Submission.Api, Notification.Api, Grading.Worker, sau đó chạy Submission.RealtimeClient hoặc dùng `requests.http`.
- Dừng từng tiến trình bằng Ctrl+C. Không dừng RabbitMQ Windows service giữa các ca.

## Kết quả/giải đáp câu hỏi trong hướng dẫn

### Đối chiếu từng phần trong PDF

| Phần hướng dẫn | Trạng thái sau khi rà soát |
| --- | --- |
| Bước 0 | Đã xác nhận .NET 8 và RabbitMQ Windows service; thay Docker theo giới hạn máy. Node không đổi thành `rmq-dtc245200583`. |
| PubSubDemo P1–P7 | Đã build, chạy pub/sub, kiểm tra exchange mismatch 406, broker unreachable, publish không binding, queue/binding staging, broadcast 3/2/5, duplicate, v2 và exclusive lock. |
| EduSubmit E1–E9 | Đã build 5 project + Analytics, chạy API/job, tách thử E4 không phát và E5 không binding, chạy Notification, SignalR, client và ca HTTP 1–9. |
| PT1–PT4 | Đã chạy đủ wildcard, queue bền khi Notification.Api tắt, routing key sai, idempotency bật/tắt. |
| BT1, BT3 | Đã thêm Analytics.Worker và journal JSONL; đã xác nhận số đếm và dòng JSONL được ghi. |
| Ảnh B1–B7/PT | Đã có tệp ảnh cho B1–B7 và PT1–PT4; tiêu đề/mã bước trên các ảnh output đã được cắt bỏ, phần kết quả được giữ lại. Các ảnh `RabbitMQ-*.png` là ảnh chụp trực tiếp Management UI. Ảnh output vẫn không phải ảnh chụp VS Code nguyên trạng. |

E4 thực tế: worker in `(Buoc 4: chua phat su kien)`, queue job về Ready=0 và trạng thái API còn `Processing`. E5 thực tế: worker phát `submission.graded`, nhưng exchange không có binding; Management API chỉ còn queue `edusubmit.grading.jobs`, nên sự kiện không được giữ lại.

### PubSubDemo

- P4-3: Năm sự kiện phát khi chưa có binding nào bị exchange bỏ đi. Exchange không lưu tin; queue mới bind sau đó không thể lấy lại những sự kiện này.
- P5-3: Binding `order.*` nhận ba sự kiện order; binding `#` nhận cả năm. Một sự kiện được sao chép tới mọi queue phù hợp, không chia vòng như nhiều worker cùng đọc một queue.
- P3-4: Khai báo lại `demo.events` với `fanout` sau khi nó đã tồn tại kiểu `topic` bị RabbitMQ từ chối vì thuộc tính exchange không tương thích (406 PRECONDITION_FAILED).
- P3-5: Đã thử với `RabbitMQ__HostName=broker-does-not-exist.invalid` để không dừng RabbitMQ Windows service của máy. Publisher báo `BrokerUnreachableException: None of the specified endpoints were reachable`.
- Bước 5 của PubSub: chạy subscriber với `--setup-only` để giữ queue/binding mà chưa consume; sau publish, management API xác nhận `order.* Ready=3`, `# Ready=5`, `Consumers=0`. Dừng subscriber làm queue tự xóa.
- P7-2: publisher `-- v2` gửi thêm trường `Priority=High`; subscriber cũ vẫn nhận event `v2.0` và bỏ qua trường lạ.
- P7-3: chạy hai subscriber cùng pattern `order.*` trong lúc subscriber đầu còn giữ exclusive queue; RabbitMQ từ chối kết nối thứ hai với mã 405 `RESOURCE_LOCKED`.

### PT1 – wildcard

- Dự đoán: `order.created.v2` có ba từ. `order.*` không nhận vì `*` khớp đúng một từ; `order.#` nhận vì `#` khớp không hoặc nhiều từ sau `order`.
- Kết quả cần đối chiếu khi chạy: subscriber `order.#` in sự kiện; `order.*` không in. Ảnh: `anh/PT1.png`.

### PT2 – queue bền khi Notification.Api tắt

- Dự đoán: worker không báo lỗi khi không có consumer Notification.Api. Hai sự kiện đã bind vào queue bền `edusubmit.notifications.submission-graded`, nên cột Ready tăng 2, Consumers bằng 0. Khi bật Notification.Api lại, queue được consume và Ready trở về 0. Khác P4-3: tại đây đã có queue và binding lúc publish.
- Ảnh: `anh/PT2a.png`, `anh/PT2b.png`.

### PT3 – routing key sai

- Dự đoán: worker vẫn chấm và ack job, nhưng phát `submission.grade` thay vì `submission.graded`. Vì queue Notification.Api chỉ bind `submission.graded`, event không vào queue; worker không nhất thiết có lỗi. Máy khách chờ hết 15 giây và in thông báo hết thời gian. Sau ảnh phải khôi phục routing key đúng.
- Ảnh: `anh/PT3.png`.

### PT4 – xử lý trùng

- Có khối idempotency: publisher gửi hai message cùng EventId; subscriber xử lý một lần và in một dòng `Bo qua trung lap` cho bản lặp.
- Bỏ khối idempotency: cùng EventId được xử lý/in hai lần. Với sự kiện thanh toán, xử lý hai lần có thể trừ tiền hoặc ghi nhận giao dịch hai lần. Bộ nhớ hiện tại chỉ chống trùng trong vòng đời tiến trình; hệ thống thật cần kho idempotency bền.
- Ảnh: `anh/PT4a.png`, `anh/PT4b.png`.

### EduSubmit 7.3

- E6: Sau khi worker chấm, `Notification.Api` nhận sự kiện và báo sinh viên qua SignalR; API nộp bài không bị worker gọi trực tiếp.
- E6-5 / câu hỏi mở rộng: để Submission.Api cập nhật Processing thành Graded mà không bị worker gọi, cho Submission.Api có subscriber riêng bind `submission.graded`, lưu trạng thái theo SubmissionId. Đây là một consumer khác với queue riêng.
- BT1: Analytics.Worker cũng bind exchange vào queue riêng và nghe cả `submission.received` và `submission.graded`; đếm mỗi routing key. Publisher không cần biết Analytics.Worker.
- BT3: Khi ghi journal lỗi, `requeue: true` có thể tạo vòng lặp nóng: cùng message lỗi được giao lại ngay liên tục, làm đầy log/tải và giữ queue. `requeue: false` loại message lỗi khỏi queue chính; hệ thống thực tế nên cấu hình dead-letter queue để điều tra.

## Ảnh bằng chứng

`RabbitMQ-Overview.png`, `RabbitMQ-Exchanges.png`, `RabbitMQ-Bindings.png`, `RabbitMQ-Queues.png` và `RabbitMQ-Connections.png` là ảnh chụp trực tiếp các trang RabbitMQ Management UI đang chạy thật, gồm Overview, exchange/binding, queue và các kết nối có tên MSSV. Các PNG B1–B7, E4/E5 và PT1–PT4 là ảnh trình bày stdout/stderr thật theo kiểu terminal; tiêu đề/mã bước đã được cắt khỏi ảnh, nhưng đây vẫn không phải ảnh chụp VS Code nguyên trạng. B1 có sai khác môi trường đã ghi ở trên: máy dùng RabbitMQ Windows service, Docker không chạy được và hostname node là `rabbit@Admin-PC`, không thể hiện `rabbit@rmq-dtc245200583`.
