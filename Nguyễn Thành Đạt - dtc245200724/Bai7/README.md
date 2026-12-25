# Bài 7 · Event-driven và Pub/Sub với RabbitMQ

**Nguyễn Thành Đạt · DTC245200724**

Bài 7 gồm `PubSubDemo` và `EventDrivenNotificationSystem`. MSSV mặc định nằm trong [StudentInfo.cs](Shared/StudentInfo.cs). Có thể đổi bằng `BAI7_MSSV` khi chạy. PubSubDemo ghi mã sự kiện có tiền tố `EVT-0724-`. EduSubmit cấp mã bài từ `72401` khi khởi động mới.

## Chạy Bài 7

Cần .NET 10 SDK và Docker Desktop. Tại thư mục này, tạo broker riêng (chỉ tạo một lần):

```powershell
docker run -d --name edusubmit-bai7-dtc245200724 --hostname rmq-dtc245200724 -p 127.0.0.1:5677:5672 -p 127.0.0.1:15677:15672 -v edusubmit-bai7-dtc245200724:/var/lib/rabbitmq rabbitmq:3-management
dotnet build PubSubDemo/PubSubDemo.slnx
dotnet build EventDrivenNotificationSystem/EventDrivenNotificationSystem.slnx
```

Nếu container đã được tạo, dùng `docker start edusubmit-bai7-dtc245200724`. Mở [RabbitMQ Management của Bài 7](http://localhost:15677) với `guest` / `guest`. Hai API dùng `5200` và `5300`. Các dịch vụ tìm broker cục bộ ở `5677`; có thể đặt `RabbitMQ__HostName` và `RabbitMQ__Port` để đổi. Các cổng broker riêng cho phép chạy cạnh Bài 6.

### PubSubDemo

Mỗi lệnh subscriber chạy ở một terminal. Sau khi cả ba báo đang nghe, chạy publisher ở terminal thứ tư:

```powershell
dotnet run --project PubSubDemo/src/EventSubscriber -- 'order.*'
dotnet run --project PubSubDemo/src/EventSubscriber -- 'user.*'
dotnet run --project PubSubDemo/src/EventSubscriber -- '#'
dotnet run --project PubSubDemo/src/EventPublisher
```

Publisher mặc định phát 3 sự kiện đơn hàng và 2 sự kiện người dùng lên topic exchange `demo.events`. Tab **Exchanges → demo.events → Bindings** hiển thị ba binding. Subscriber khai báo hàng đợi riêng, exclusive và tự xóa khi đóng kết nối. Có thể truyền `v2` cho publisher để kiểm tra payload 2.0 thêm trường `Priority` mà subscriber cũ vẫn đọc được.

### EduSubmit và SignalR

Chạy ba dịch vụ, mỗi lệnh trong một terminal. Chờ Notification.Api báo đang nghe RabbitMQ trước khi chạy máy khách.

```powershell
dotnet run --project EventDrivenNotificationSystem/src/Submission.Api
dotnet run --project EventDrivenNotificationSystem/src/Notification.Api
dotnet run --project EventDrivenNotificationSystem/src/Grading.Worker
dotnet run --project EventDrivenNotificationSystem/src/Submission.RealtimeClient
```

Máy khách nộp qua REST và đăng ký nhóm SignalR `submission:<id>`. Kết quả chấm được đọc ở Notification.Api, còn trạng thái trong Submission.Api giữ `Processing` theo mô hình một chiều của bài. HTTP dùng [requests.http](EventDrivenNotificationSystem/requests.http), chạy ca 3 trước ca 4–5. Kho trạng thái, bộ chống trùng và thống kê đều ở bộ nhớ. Khi khởi động lại toàn bộ bài để quay demo từ 72401, hãy bảo đảm hàng đợi của lần chạy trước đã được xử lý hết.

BT1 cộng điểm. Mở thêm một terminal chạy `dotnet run --project EventDrivenNotificationSystem/src/Analytics.Worker`. Khi nộp bài, worker này nhận `submission.received` và `submission.graded` từ hàng đợi của riêng nó. Bên chấm và Notification.Api dùng giao diện hiện có.

## Phá thử

Các cột dự đoán dưới đây được ghi theo cấu hình của bài. Xem kết quả chạy thật trong [ket-qua-kiem-thu.txt](ket-qua-kiem-thu.txt).

| Ca | Thao tác | Dự đoán | Kết quả khi kiểm thử | Giải thích | Ảnh |
| --- | --- | --- | --- | --- | --- |
| PT1 | Chạy thêm subscriber `order.#`, phát `dotnet run --project PubSubDemo/src/EventPublisher -- order.created.v2`. | `order.*` bỏ qua, `order.#` và `#` nhận. | `order.#` và `#` nhận `EVT-0724-e836b8`. `order.*` không nhận. | `*` khớp một từ, còn `#` khớp từ 0 đến nhiều từ. Routing key có ba từ. | ![PT1](anh/PT1.png) |
| PT2 | Khi đã tạo binding, dừng riêng Notification.Api, nộp 2 bài ở ca 3, đợi worker chấm. Bật lại Notification.Api rồi gọi ca 5. | Ready = 2, Consumers = 0. Bật lại nhận 2 sự kiện. | Ready = 2, Unacked = 0, Consumers = 0. Bật lại nhận 72403 và 72404, Ready về 0. | Hàng đợi notification durable và binding vẫn tồn tại trong lúc dịch vụ tắt. | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | Dừng worker. Trong terminal worker đặt `$env:BAI7_GRADED_ROUTING_KEY = 'submission.grade'`, chạy worker và nộp bằng máy khách. Sau ca thử dừng worker, chạy `Remove-Item Env:BAI7_GRADED_ROUTING_KEY` rồi bật lại. | Worker vẫn in đã phát, client hết 15 giây. | Worker phát sai key cho bài 72405, client hết 15 giây, GET kết quả trả 404. | Exchange nhận publish, nhưng key sai không khớp binding `submission.graded` của Notification.Api. | ![PT3](anh/PT3.png) |
| PT4 | Phát `-- dup` khi subscriber `order.*` chạy mặc định. Khởi động lại subscriber với `-- 'order.*' --no-dedup` và phát `-- dup` lần nữa. | Bật chống trùng xử lý một lần. Tắt thì xử lý hai lần. | Bật: xử lý `EVT-0724-a8f8cb` một lần rồi báo bỏ qua. Tắt: xử lý `EVT-0724-a7bf6e` hai lần. | Hai delivery cùng EventId. Ghi nhớ EventId giúp tránh lặp tác động. | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

## Ba câu giải thích

1. **Sự kiện khác yêu cầu thế nào, vì sao worker không gọi Notification.Api bằng HTTP?** Yêu cầu nộp bài tạo một việc cần làm. `submission.graded` báo việc chấm đã xảy ra sau khi Worker chấm. Worker phát lên exchange nên Notification.Api có thể tắt tạm thời và nhận lại từ hàng đợi của nó. Bài 72401 đi qua luồng dưới đây.
2. **Vì sao mỗi subscriber một hàng đợi riêng?** B2 ghi nhận `order.*` nhận 3, `user.*` nhận 2 và `#` nhận 5. Exchange sao một sự kiện vào tất cả hàng đợi khớp. Nếu nhiều consumer nghe chung một hàng đợi như Grading.Worker ở Bài 6, chúng chia việc. PT1 cho thấy định tuyến còn phụ thuộc số từ trong routing key.
3. **Vì sao phát trước, ACK sau?** ACK trước có thể làm broker xóa job dù worker chưa phát kết quả. Nếu publish đã được xác nhận nhưng worker dừng trước ACK, broker giao lại job và có thể phát cùng EventId lần nữa. PT4 đo được một lần xử lý khi bật chống trùng và hai lần khi tắt. Bản thực hành nhớ EventId trong tiến trình. Hệ thống cần chống trùng qua lần khởi động lại phải lưu trạng thái xử lý bền vững.

```mermaid
sequenceDiagram
    participant C as Máy khách
    participant S as Submission.Api
    participant R as RabbitMQ
    participant G as Grading.Worker
    participant N as Notification.Api
    C->>S: POST bài nộp
    S->>R: Job 72401
    S-->>C: 202 Processing
    C->>N: WatchSubmission(72401)
    R->>G: Giao job 72401
    G->>R: Publish submission.graded
    R-->>G: Publisher confirm
    G->>R: ACK job
    R->>N: Giao sự kiện cho hàng đợi thông báo
    N-->>C: SignalR SubmissionGraded
```

## Ảnh cần chụp

Lưu ảnh tự chụp vào `anh/`. Các liên kết ảnh sẽ hiển thị sau khi đặt tệp vào đúng tên. Chụp cả cửa sổ hoặc màn hình với đồng hồ, thao tác, kết quả và MSSV đọc rõ, mỗi ảnh tối đa 1 MB.

| Ảnh | Màn hình |
| --- | --- |
| ![B1](anh/B1.png) | Lệnh tạo broker và **Overview** có `rabbit@rmq-dtc245200724`. |
| ![B2](anh/B2.png) | Publisher và ba subscriber, mã EVT-0724 và log nhận theo từng mẫu. |
| ![B3](anh/B3.png) | Exchange `demo.events` có ba binding. Giữ các subscriber chạy khi chụp. |
| ![B4](anh/B4.png) | Bốn terminal EduSubmit, client nhận điểm qua SignalR. |
| ![B5](anh/B5.png) | Tab **Connections**, tên Grading.Worker và Notification.Api có MSSV. |
| ![B6](anh/B6.png) | REST Client hiện ca 4 `Processing` và ca 5 `200 Graded` cho cùng bài. |
| ![B7](anh/B7.png) | Analytics.Worker nhận cả hai sự kiện với cùng mã bài. |
| ![CD1](anh/CD1.jpg) | Ảnh chạy đúng của luồng EduSubmit từ POST 202 đến SignalR. |
