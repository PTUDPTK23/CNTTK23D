# Bài 7 — Event-driven và Pub/Sub

**Sinh viên:** DTC245200103  
**Nền tảng:** .NET 10  
**Solution:** `Bai7.slnx`

> **Trạng thái môi trường:** mã đã build và chạy với RabbitMQ cài trực tiếp trên Windows (không cần Docker Desktop). RabbitMQ Management đã bật tại `http://localhost:15672`; RabbitMQ 4.4.2 đang chạy trên node `rabbit@DESKTOP-3MFRBD2`. Tên node khác `rabbit@rmq-DTC245200103` trong ví dụ Docker của đề do broker chạy native Windows. Ảnh giao diện thật nằm trong `anh/`.

## Cấu trúc

- `PubSubDemo`: `EventContracts`, `EventPublisher`, `EventSubscriber`; topic exchange `demo.events`.
- `EventDrivenNotificationSystem`: `EduSubmit.Contracts`, `Submission.Api` (5200), `Grading.Worker`, `Notification.Api` (5300 + SignalR), `Submission.RealtimeClient`, `Analytics.Worker` (bài cộng điểm).
- `requests.http`: 8 ca REST trong tài liệu.
- `anh/`: nơi lưu ảnh sau khi chạy thật. Danh sách ảnh yêu cầu ở cuối file.

## Bước 0 — Broker và build

Tài liệu gốc yêu cầu RabbitMQ 3 Management, cổng AMQP 5672 và UI 15672. Docker Desktop không dùng được trên máy này nên bài đang kết nối tới RabbitMQ cài trực tiếp trên Windows. Nếu đổi sang broker khác, đặt biến môi trường trước khi chạy:

```powershell
$env:RabbitMQ_HostName = 'TEN_HOST_RABBITMQ'
$env:RabbitMq__HostName = 'TEN_HOST_RABBITMQ'
```

Broker native hiện dùng `guest/guest`; Management đang hoạt động tại `http://localhost:15672`. Có thể cấu hình `RabbitMQ_HostName` và `RabbitMq__HostName` nếu broker không ở localhost.

```powershell
dotnet --version
dotnet build .\Bai7.slnx
```

Mã sinh viên được đặt ở `EventContracts/StudentInfo.cs` và `EduSubmit.Contracts/Messages.cs`. Mã bài đầu tiên là `10301` (`0103 * 100 + 1`).

## Phần 2 — PubSubDemo theo bước

### Bước 1: solution và project

Đã tạo solution gồm một class library hợp đồng và hai console app publisher/subscriber, cùng project reference và RabbitMQ.Client 7.2.2.

### Bước 2: hợp đồng chung

`EventContracts` định nghĩa MSSV, exchange `demo.events`, năm routing key, `DemoEvent` và tiền tố ID `EVT-0103-...`.

### Bước 3–4: publisher

Publisher khai báo topic exchange durable rồi phát 5 event khi chạy mặc định:

```powershell
dotnet run --project .\PubSubDemo\src\EventPublisher
```

Các chế độ kiểm tra:

```powershell
dotnet run --project .\PubSubDemo\src\EventPublisher -- dup
dotnet run --project .\PubSubDemo\src\EventPublisher -- v2
dotnet run --project .\PubSubDemo\src\EventPublisher -- order.created.v2 3
```

### Bước 5–7: subscribers

Mở ba terminal riêng, mỗi subscriber tự tạo queue riêng và bind theo pattern:

```powershell
dotnet run --project .\PubSubDemo\src\EventSubscriber -- 'order.*'
dotnet run --project .\PubSubDemo\src\EventSubscriber -- 'user.*'
dotnet run --project .\PubSubDemo\src\EventSubscriber -- '#'
```

Chạy publisher sau khi subscribers đã bind. Kết quả mong đợi là `order.*` nhận 3, `user.*` nhận 2, `#` nhận 5. Subscriber ack sau xử lý, nack không requeue JSON lỗi, và bỏ qua EventId trùng trong bộ nhớ của tiến trình. Queue exclusive tự xóa khi subscriber dừng.

## Phần 3 — EduSubmit 7.3

Chạy 4 terminal theo thứ tự:

```powershell
# Terminal 1
 dotnet run --project .\EventDrivenNotificationSystem\src\Submission.Api --urls http://localhost:5200
# Terminal 2
 dotnet run --project .\EventDrivenNotificationSystem\src\Notification.Api --urls http://localhost:5300
# Terminal 3
 dotnet run --project .\EventDrivenNotificationSystem\src\Grading.Worker
# Terminal 4
 dotnet run --project .\EventDrivenNotificationSystem\src\Submission.RealtimeClient
```

Client kết nối SignalR trước, gửi bài qua REST, nhận HTTP 202, tham gia group theo submission ID và chờ `SubmissionGraded`. Worker chỉ phát event `submission.graded` vào exchange, không gọi Notification.Api. Notification.Api lưu thông báo trong memory, ghi thêm `notifications.jsonl`, ack sau khi lưu và gửi SignalR cho đúng group. Chạy Analytics.Worker song song để đếm `submission.received` và `submission.graded` qua queue riêng. Tài liệu dùng kho RAM nên dữ liệu trạng thái mất khi restart.

Mở terminal thứ năm và chạy `dotnet run --project .\\EventDrivenNotificationSystem\\src\\Analytics.Worker`. Các endpoint và 8 ca ở `requests.http`; ID đầu tiên là `10301`. Ca 5 có thể cần đợi khoảng 2 giây sau khi worker nhận job. Ca 8 là JSON sai, dự kiến HTTP 400.

## Phần 4 — Phá thử và trả lời

### PT1 — wildcard `*` và `#`

`*` khớp đúng một từ giữa hai dấu chấm; `#` khớp không hoặc nhiều từ. Vì vậy `order.created.v2` không khớp `order.*` nhưng khớp `order.#`. Publisher vẫn phát thành công vì exchange không có nghĩa vụ giữ event chưa được queue bind nhận.

- **Dự đoán:** `order.*` không nhận; `order.#` và `#` nhận.
- **Đã quan sát:** `order.#` và `#` nhận `order.created.v2`; subscriber `order.*` và `user.*` không nhận. Kết quả lưu tại `anh/PT1-results.txt`.

### PT2 — Notification.Api tắt

Notification queue là durable, non-exclusive và không auto-delete. Khi API tắt, event đã route vào queue sẽ nằm chờ; Management sẽ tăng `Ready`, worker vẫn ack job sau khi publish. Khi Notification.Api chạy lại, nó consume queue và lưu/gửi thông báo. Để thử đúng, gửi job khi Notification.Api đã dừng và queue đã được tạo từ lần chạy trước.

- **Dự đoán:** khi API dừng, queue có `Ready = 1`, `Consumers = 0`; bật lại API thì message được xử lý.
- **Đã quan sát:** queue giữ một event khi API dừng; sau khi bật lại, queue về 0 và notification được trả về `Graded`.
- Ảnh chụp trạng thái queue: `anh/PT2a.png` và `anh/PT2b.png`.

### PT3 — routing key sai

Nếu worker publish `submission.grade` thay vì `submission.graded`, binding không khớp. Với `mandatory: false`, RabbitMQ bỏ event không route mà không làm worker ném lỗi. Worker vẫn log đã publish/ack job; notification không đến, GET notification trả 404 và client hết thời gian chờ 15 giây. Sửa routing key về `submission.graded`, restart worker rồi gửi bài mới.

- **Dự đoán:** worker vẫn ack job; Notification.Api không có notification và client timeout.
- **Đã quan sát:** với routing key sai, client timeout; sau khi khôi phục `submission.graded` và clean-build worker, realtime client nhận SignalR với score 8. Log PT3 nằm ở `anh/PT3-client-output.txt`.

### PT4 — bỏ kiểm tra trùng

Nếu comment khối `processedIds.TryAdd` và nhánh ack duplicate, chạy chế độ `dup`: cùng EventId được xử lý hai lần. Bỏ kiểm tra trùng có thể gây ghi nhận thanh toán/gửi email/cập nhật số liệu hai lần. Sau khi chụp PT4a, bật lại kiểm tra để PT4b chỉ xử lý EventId lần đầu và log `Bo qua trung lap` cho bản sao.

- **PT4a đã quan sát:** khi tạm tắt kiểm tra trùng, cùng EventId được xử lý hai lần; mã nguồn đã được khôi phục ngay sau thử nghiệm.
- **PT4b đã quan sát:** subscriber xử lý lần đầu rồi log `Bo qua trung lap` cho bản phát lại.
- Log hai lần thử: `anh/PT4a-output.txt`, `anh/PT4b-output.txt`.

### Bài cộng điểm B7 và BT3

`Analytics.Worker` tạo queue durable riêng, bind `submission.*`, và đếm hai routing key mà không sửa Grading.Worker/Notification.Api. `Submission.Api` phát `submission.received` lên cùng exchange sau khi gửi job; Notification.Api ghi từng notification thành một dòng JSON trong `notifications.jsonl`. Khi ghi file lỗi, consumer log lỗi và nack với `requeue: false` để tránh vòng lặp lỗi vô hạn.

### Câu hỏi trong bài

- **Worker chấm xong thì ai báo sinh viên?** Worker publish `submission.graded`; Notification.Api subscribe rồi gửi thông báo qua SignalR.
- **Vì sao API trả 202/Processing trước?** Chấm bài bất đồng bộ, API không chờ worker. Kết quả đến sau qua event.
- **Vì sao worker không gọi Notification.Api trực tiếp?** Pub/Sub tách publisher khỏi subscriber; có thể thêm subscriber mà không sửa worker.
- **Vì sao ack sau publish event?** Ack job trước có thể làm mất kết quả nếu worker chết trước khi publish. Publish trước rồi ack có thể tạo event trùng khi worker chết giữa hai thao tác; subscriber cần idempotency.
- **Vì sao poison message dùng `requeue: false`?** Requeue vô hạn tạo vòng lặp nóng và chặn queue; message lỗi nên đi dead-letter hoặc bị loại, kèm log/giám sát.
- **Làm sao Submission.Api đổi Processing thành Graded mà worker không gọi API?** Cho Submission.Api (hoặc một projection service) subscribe event bằng queue riêng và cập nhật kho/CSDL trạng thái; worker chỉ publish event.

## Ảnh minh chứng

Đã chụp trực tiếp từ RabbitMQ Management đang chạy: `anh/B1.png` (Overview/node), `anh/B3.png` (bindings `#`, `order.*`, `user.*`), `anh/B5.png` (Grading.Worker và Notification.Api đang kết nối), và `anh/B7-Analytics-Queues.png` (các queue Analytics). `anh/B2-RabbitMQ-Queues.png` ghi lại bảng queue thật của broker.

Ảnh code chụp trực tiếp trong VS Code: `anh/Code-requests-202.png` (requests.http cùng HTTP 202), `anh/B6.png` (requests.http cùng ca 5 HTTP 200 Graded), `anh/Code-Grading-Worker.png`, `anh/Code-Notification-Subscriber.png`, `anh/Code-Submission-Api.png`, và `anh/Code-Analytics-Worker.png`.

Ảnh cần ghép nhiều terminal (`B2.png`, `B4.png`) và ảnh phá thử (`PT1.png`, `PT3.png`, `PT4a.png`, `PT4b.png`) chưa có trong thư mục. PT2a/PT2b đã được chụp. Các log thật PubSub/PT nằm trong các tệp `.txt` cùng thư mục, nhưng không thay thế ảnh terminal mà đề yêu cầu.

### Rà soát cuối

- `dotnet build .\Bai7.slnx --no-restore`: thành công, 0 lỗi. Có cảnh báo `NU1900` vì máy không truy cập được NuGet vulnerability feed.
- Chạy lại luồng EduSubmit với RabbitMQ thật: client nhận SignalR cho bài `10301`, score `8`.
- REST đã xác nhận ca 1, 2: `200`; ca 3: `202`; ca 4: `200 Processing`; ca 5: `200 Graded`; ca 6, 7: `404`; ca 8 JSON sai: `400`.
- Git history local có ít nhất 8 commit theo các mốc B0, P3–P7, E1–E9, BT1 và tài liệu/minh chứng.

