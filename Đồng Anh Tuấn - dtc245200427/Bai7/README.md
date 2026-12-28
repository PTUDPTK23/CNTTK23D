# Bài 7 · Event-driven Pub/Sub

Thực hành Pub/Sub slide 21–30 và hệ thống nộp bài event-driven slide 41–53 trong cùng thư mục `Bai7`. MSSV dùng cho log, mã sự kiện và tên RabbitMQ là `dtc245200427`.

## Bước 0 · RabbitMQ và StudentInfo

RabbitMQ chạy với hostname `rmq-dtc245200427`. Mã nguồn ghi MSSV ở `src/EventContracts/EventContracts.cs`.


## Bước 1 · Hợp đồng sự kiện

`EventContracts` định nghĩa exchange `demo.events`, năm routing key và record `DemoEvent` gồm mã, loại, nội dung, phiên bản và thời gian.


## Bước 2 · Exchange topic và subscriber

Publisher và subscriber cùng khai báo exchange durable kiểu topic. Mỗi subscriber tạo hàng đợi riêng, tạm thời, exclusive và auto-delete, sau đó bind theo `order.*`, `user.*` hoặc `#`.



`*` khớp đúng một từ. `#` khớp không hoặc nhiều từ. Vì vậy `order.created.v2` không khớp `order.*`, nhưng khớp `order.#`.

## Bước 3 · Publish và ACK

Publisher gửi năm sự kiện persistent vào `demo.events`. Subscriber giải mã JSON, in routing key, chờ xử lý 500 ms rồi ACK. Khi subscriber thoát, hàng đợi tạm và binding của nó tự biến mất.

## Ảnh kết quả

Các ảnh dưới đây là ảnh chụp thủ công từ môi trường chạy thực tế.

### B1 · RabbitMQ

Ảnh này thấy Overview có node `rabbit@rmq-dtc245200427`, PowerShell xác nhận container đang chạy và đồng hồ Windows.

![RabbitMQ Overview và PowerShell xác nhận container](anh/B1.png)

Ảnh Overview riêng:

![RabbitMQ Management Overview](anh/overview.png)

### B2 · Bốn terminal

Ảnh gộp cho thấy publisher phát một lượt năm sự kiện; `order.*`, `user.*`, `#` nhận lần lượt 3, 2, 5 sự kiện. Các ảnh rời bên dưới là ảnh bổ sung.

![Bốn terminal: publisher và ba subscriber](anh/B2.png)

![Publisher phát năm sự kiện](anh/B2-publisher.png)

![Subscriber order nhận ba sự kiện](anh/B2-order.png)

![Subscriber user nhận hai sự kiện](anh/B2-user.png)

![Subscriber bắt tất cả nhận năm sự kiện](anh/B2-all.png)

### PT1 · Routing key ba cấp

Để nguyên các subscriber `order.*` và `user.*` đang chạy. Mở terminal thứ năm để chạy subscriber `order.#`, sau đó chạy Publisher với routing key `order.created.v2`:

```powershell
dotnet run --project src/EventSubscriber -- "order.#"
dotnet run --project src/EventPublisher -- "order.created.v2"
```

Kết quả mong đợi: publisher phát một sự kiện; `order.#` nhận; `order.*` không nhận vì khóa có ba cấp; `user.*` không nhận. ![Publisher phát order.created.v2: order.# nhận, order.* không nhận](anh/PT1.png)

### B3 · Bindings trong RabbitMQ Management

Giữ ba terminal subscriber `order.*`, `user.*`, `#` đang chạy. Trong RabbitMQ Management mở **Exchanges → demo.events**, kéo tới **Bindings**. Chụp khi thấy exchange `demo.events`, đủ ba binding `order.*`, `user.*`, `#` và node `rabbit@rmq-dtc245200427`; lưu thành `anh/B3.png`.

![Exchange demo.events với ba binding](anh/B3.png)

### Kiểm tra hàng đợi tự xóa

Sau khi chụp B3, dừng riêng terminal `user.*` bằng `Ctrl+C`, mở tab **Queues and Streams** hoặc **Queues**, bấm làm mới. Hàng đợi `demo.subscriber.user.star` và binding tương ứng phải biến mất; `order.star` và `hash` vẫn còn nếu hai subscriber kia đang chạy. Có thể chụp thêm ảnh này thành `anh/B4.png`.

![Hàng đợi user đã tự xóa, còn order và hash](anh/B4.png)


### PT4a · Idempotent khi RabbitMQ giao lặp

Subscriber lưu `EventId` đã xử lý trong `ConcurrentDictionary`. Chạy subscriber `order.*`, rồi Publisher phát cùng một `EventId` hai lần:

```powershell
dotnet run --project src/EventSubscriber -- "order.*"
dotnet run --project src/EventPublisher -- dup
```

Kết quả: Publisher in cùng mã sự kiện hai lần; subscriber xử lý lần đầu và in `Bo qua trung lap` cho bản giao lặp, sau đó ACK cả hai. ![PT4a: cùng EventId được phát hai lần nhưng subscriber chỉ xử lý một lần](anh/PT4a.png)

### PT4b · Thử khi tắt khử trùng

Tạm comment khối `TryAdd` trong `src/EventSubscriber/Program.cs`, khởi động lại subscriber `order.*`, rồi chạy lại `dotnet run --project src/EventPublisher -- dup`. Cùng `EventId` sẽ được xử lý hai lần. ![PT4b: khi tắt TryAdd, cùng EventId được xử lý hai lần](anh/PT4b.png)
## Hệ thống nộp bài · slides 41–53

### B1 · Contract và MSSV

`src/EduSubmit.Contracts` định nghĩa queue job, topic exchange, routing key `submission.graded`, event chấm điểm và notification DTO. `SubmissionIdBase` lấy bốn số cuối MSSV rồi nhân 100 cộng 1, nên mã đầu tiên của MSSV `dtc245200427` là `42701`. Mốc này đã commit theo slide: `Bai7 - B1: contract su kien + MSSV`.

### B2–B7 · Các service

- `Submission.Api` chạy ở `http://localhost:5200`, POST tạo mã submission từ `42701`, đẩy job vào queue durable `edusubmit.grading.jobs`, trả `202 Processing`. GET trạng thái vẫn là `Processing`; API không biết Notification.Api.
- `Grading.Worker` đọc job, chờ 2 giây, phát `SubmissionGradedEvent` lên topic exchange `edusubmit.submission.events` với key `submission.graded`, rồi ACK job.
- `Notification.Api` chạy ở `http://localhost:5300`. BackgroundService giữ queue durable `edusubmit.notifications.submission-graded`, cập nhật store trong bộ nhớ và gửi SignalR tới group `submission:{id}`.
- `Submission.RealtimeClient` đăng ký callback và kết nối SignalR trước khi POST, sau đó xin vào group của submission vừa nhận và chờ tối đa 15 giây.

Mở bốn terminal riêng trong `D:\CODE\Bai7`:

```powershell
dotnet run --project src/Submission.Api
dotnet run --project src/Notification.Api
dotnet run --project src/Grading.Worker
dotnet run --project src/Submission.RealtimeClient
```

### HTTP và RabbitMQ Management

`requests.http` có tám ca: hai health GET, POST tạo bài, GET trạng thái Processing, GET notification Graded, hai ID không tồn tại trả 404 và JSON sai trả 400. Thay `42701` bằng ID vừa tạo nếu cần.

Trong RabbitMQ Management, tab **Connections** phải thấy `Submission.Api-dtc245200427`, `Grading.Worker-dtc245200427`, `Notification.Api-dtc245200427`. Exchange `edusubmit.submission.events` là topic và binding `submission.graded` đi tới queue durable `edusubmit.notifications.submission-graded`.

### Ảnh cần chụp thủ công

- Slide 49: bốn cửa sổ, client nhận SignalR khoảng 2 giây sau khi nộp. Lưu `anh/RT-B4.png`.
- Slide 50: Connections, exchange binding và queue durable. Lưu `anh/RT-B5.png`.
- Slide 51: tám ca trong `requests.http`, gồm `200 Graded` từ Notification.Api và lỗi 400/404. Lưu `anh/RT-B6.png`.
- PT2a: tắt Notification.Api, nộp hai bài, xác nhận queue Ready 2 / Consumers 0. Lưu `anh/PT2a.png`.
- PT2b: bật lại Notification.Api, thấy hai event được nhận và gửi SignalR. Lưu `anh/PT2b.png`.
- PT3: chạy worker với `--bad-route`, client timeout và Notification.Api không nhận event. Sau khi chụp, dừng worker rồi chạy lại không có cờ để phục hồi key đúng. Lưu `anh/PT3.png`.

Không có ảnh nào được chụp tự động; các ảnh trên để trống chờ bạn chụp.
### Chạy lại

```powershell
# Terminal 1
$env:RabbitMq__HostName = "localhost"
docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200427 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management

# Terminal 2
cd D:\CODE\Bai7
dotnet build PubSubDemo.slnx
dotnet run --project src/EventSubscriber -- "order.*"

# Terminal 3
dotnet run --project src/EventSubscriber -- "user.*"

# Terminal 4
dotnet run --project src/EventSubscriber -- "#"

# Terminal 5
dotnet run --project src/EventPublisher
```








