# Bài 7 – Event-driven và Pub/Sub

**DƯƠNG QUỐC HUY - DTC245200173** · CNTT K23D

## Chạy trên Windows

Cần .NET 10 và Docker Desktop. Từ thư mục Bai7, chạy RabbitMQ với tên máy theo MSSV.

```powershell
docker run -d --name edusubmit-bai7 --hostname rmq-dtc245200173 -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
```

Nếu container đã có, dùng `docker start edusubmit-bai7`. Mở [RabbitMQ Management](http://localhost:15672) và xem Overview. Node là `rabbit@rmq-dtc245200173`. Tên hiển thị của cụm đã được đổi thành **DƯƠNG QUỐC HUY - DTC245200173** sau khi chụp B1.

![B1 – Overview và tên máy](anh/B1.png)

## Phần 1 – PubSubDemo

Trong `PubSubDemo`, chạy `dotnet build`. Mở ba terminal cho ba subscriber. Khi cả ba đã đăng ký, chạy publisher ở terminal thứ tư.

```powershell
dotnet run --project src/EventSubscriber -- "order.*"
dotnet run --project src/EventSubscriber -- "user.*"
dotnet run --project src/EventSubscriber -- "#"
dotnet run --project src/EventPublisher
```

Kết quả [B2](minh-chung/B2.txt) cho thấy publisher phát 5 sự kiện. `order.*` nhận 3, `user.*` nhận 2 và `#` nhận 5.

![B3 – Ba binding của demo.events](anh/B3.png)

[Nhật ký B4](minh-chung/B4.txt)

### Kiểm tra phiên bản sự kiện

Giữ subscriber `order.*` và chạy lệnh sau trong thư mục `PubSubDemo`.

```powershell
dotnet run --project src/EventPublisher -- v2
```

Chế độ `v2` thêm trường Priority. Subscriber cũ vẫn đọc được các trường đã biết. Đối chiếu EventId giữa publisher và subscriber để xác nhận cùng sự kiện.

### Kiểm tra mẫu routing key

```powershell
dotnet run --project src/EventPublisher -- order.created.v2
```

Chạy subscriber với `order.*`, `order.#` và `#` trước khi phát. Chỉ hai mẫu sau khớp khóa ba phần. Xem kết quả PT1 bên dưới.

## Phần 2 – EduSubmit 7.3

Trong `EventDrivenNotificationSystem`, chạy `dotnet build` rồi mở một terminal cho mỗi lệnh. Đợi ba dịch vụ sẵn sàng trước khi chạy client.

```powershell
dotnet run --project src/Submission.Api
dotnet run --project src/Notification.Api
dotnet run --project src/Grading.Worker
dotnet run --project src/Submission.RealtimeClient
```

[Nhật ký B6](minh-chung/B6.txt) ghi số bài của Analytics.Worker. [B7](minh-chung/B7.txt) ghi client nhận điểm qua SignalR cho bài 17304 lúc 09:22:32.

![B5 – Tên kết nối của worker và dịch vụ thông báo](anh/B5.png)

Mở [requests.http](EventDrivenNotificationSystem/requests.http) bằng REST Client. Với API mới khởi động, bài đầu tiên có ID 17301. Đổi `@id` theo mã trả về nếu đã nộp bài trước đó. Chạy ca 4 và 5 cho cùng ID sau khi worker chấm xong.

## Phá thử

Mỗi ca ghi dự đoán trước khi chạy, kết quả quan sát và giải thích. Có thể chạy lại theo hướng dẫn sau.

### PT1 – Routing key nhiều cấp

Trong `PubSubDemo`, mở ba terminal chạy subscriber với `order.*`, `order.#` và `#`. Ở terminal thứ tư chạy `dotnet run --project src/EventPublisher -- order.created.v2`. So sánh EventId ở hai bên nhận.

### PT2 – Dừng dịch vụ thông báo

Giữ Submission.Api và Grading.Worker chạy. Dừng Notification.Api bằng Ctrl+C, nộp hai bài qua POST trong requests.http. Trong RabbitMQ Management, mở queue `edusubmit.notifications.submission-graded` và xem Ready cùng Consumers. Chạy lại Notification.Api rồi kiểm tra hai kết quả qua endpoint notifications.

### PT3 – Khóa phát không khớp

Trong bản thử của Grading.Worker, đổi khóa phát từ `submission.graded` thành `submission.grade`. Chạy worker và client với hai API đang hoạt động. Quan sát client chờ 15 giây. Khôi phục khóa đúng và build lại worker sau khi thử.

### PT4 – Sự kiện trùng

Trong `PubSubDemo`, chạy subscriber `order.*` rồi phát hai bản cùng EventId. Dừng subscriber trước khi đổi chế độ.

```powershell
dotnet run --project src/EventPublisher -- dup
```

Chạy subscriber với `dotnet run --project src/EventSubscriber -- "order.*" --allow-duplicates`, sau đó phát lại bằng lệnh trên. So sánh số lần xử lý với lần bật chống trùng.

### Kết quả các ca phá thử

| Ca | Thao tác | Dự đoán trước khi chạy | Kết quả | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | Phát `order.created.v2` | `order.*` bỏ qua, `order.#` và `#` nhận | EVT-0173-814139 đến `order.#`; mẫu `#` cũng khớp | `*` khớp một từ, `#` khớp từ 0 đến nhiều từ sau `order` | |
| PT2 | Tắt Notification.Api, nộp 2 bài, bật lại | Ready tăng lên 2, sau đó nhận đủ 2 sự kiện | 17302 và 17303 chờ với Ready=2, Consumers=0. Cả hai nhận điểm 6 khi bật lại | Queue bền vẫn còn binding khi dịch vụ dừng | ![PT2a](anh/PT2a.png) |
| PT3 | Đổi khóa thành `submission.grade` | Worker vẫn phát, client hết 15 giây | Bài 17305 được chấm 8 điểm, client hết 15 giây | Khóa thiếu chữ d nên không khớp binding. Đã khôi phục `submission.graded` | |
| PT4 | Phát `dup` với hai chế độ chống trùng | Có TryAdd xử lý một lần, bỏ qua TryAdd xử lý hai lần | EVT-0173-701799 bị bỏ qua lần hai. EVT-0173-ef92b5 được xử lý hai lần | `TryAdd` nhận diện EventId đã xử lý. Chế độ `--allow-duplicates` bỏ qua kiểm tra | |

## Ảnh phá thử

### PT1 – Routing key nhiều cấp

Ảnh hiển thị đường dẫn, commit và phần đầu nhật ký PT1. Phần kết quả đầy đủ nằm trong [PT1.txt](minh-chung/PT1.txt).

![PT1 – Đường dẫn, commit và nhật ký](anh/PT1.png)

### PT2 – Dừng dịch vụ thông báo

Ảnh hiển thị hai thông báo chờ và kết quả sau khi bật lại dịch vụ. Ảnh hàng đợi RabbitMQ nằm ở [PT2a](anh/PT2a.png).

![PT2 – Kết quả dừng và bật lại](anh/PT2b.png)

### PT3 – Khóa phát không khớp

Ảnh hiển thị worker phát khóa sai và client hết thời gian chờ. Ảnh này chưa thấy dòng commit; có thể chụp lại với phần đầu terminal nếu cần.

![PT3 – Worker và client](anh/PT3.png)
## Minh chứng hiện có

| Minh chứng | Nội dung | Tệp |
| --- | --- | --- |
| B1 | RabbitMQ Overview, tên node trước khi đổi tên cụm | [B1](anh/B1.png) |
| B3 | Exchange và các binding | [B3](anh/B3.png) |
| B5 | Kết nối của các dịch vụ | [B5](anh/B5.png) |
| PT2a | Hàng đợi khi Notification.Api dừng | [PT2a](anh/PT2a.png) |

### Nhật ký kiểm thử

| Ca | Kết quả thực tế |
| --- | --- |
| B2 – Ba subscriber | [Nhật ký](minh-chung/B2.txt) |
| B4 – Phiên bản v2 | [Nhật ký](minh-chung/B4.txt) |
| B6 – Analytics | [Nhật ký](minh-chung/B6.txt) |
| B7 – SignalR | [Nhật ký](minh-chung/B7.txt) |
| PT1 – Routing key | [Nhật ký](minh-chung/PT1.txt) |
| PT2 – Dừng và bật lại | [Nhật ký](minh-chung/PT2.txt) |
| PT3 – Khóa sai | [Nhật ký lần thử trước](minh-chung/PT3.txt) |
| PT4 – Trùng sự kiện | [Nhật ký](minh-chung/PT4.txt) |
| HTTP – 9 ca | [Nhật ký](minh-chung/HTTP.txt) |

Nhật ký là đầu ra văn bản để đối chiếu. Ảnh PT1–PT4 nằm ở mục Ảnh phá thử và Ảnh terminal bổ sung. Ảnh B4 và B7 nằm ở cuối README.

## Ba câu giải thích

### 1. Sự kiện khác yêu cầu thế nào? Vì sao worker không gọi Notification.Api bằng HTTP?

Yêu cầu giao việc cho một bên xử lý. Sự kiện báo một việc đã xảy ra. Khi worker phát `submission.graded`, mỗi dịch vụ quan tâm tự đăng ký nhận. Thêm Analytics.Worker không cần sửa Grading.Worker. Trong PT2, thông báo vẫn nằm chờ khi Notification.Api tắt.

```text
08:33:01  Client POST → Submission.Api trả 202, ID 17301
          edusubmit.grading.jobs → Grading.Worker
08:33:03  Worker chấm 8 điểm → submission.graded → edusubmit.submission.events
          → Notification.Api → SignalR nhóm submission:17301 → client
          → Analytics.Worker ghi nhận 1 bài đã chấm
```

### 2. Vì sao mỗi subscriber cần hàng đợi riêng?

Bài 6 có nhiều worker chia việc trên cùng một hàng đợi. Mỗi job được giao cho một worker tại một thời điểm. Bài 7 cần một bản sao cho từng bên quan tâm. B2 cho thấy cả `order.*` và `#` nhận `EVT-0173-56601f`. Tổng số lượt nhận là 3 + 2 + 5 = 10 từ 5 sự kiện. PT1 cho thấy khóa ba cấp `order.created.v2` chỉ khớp `order.#` và `#`.

### 3. Vì sao phát trước, ACK sau?

Nếu ACK trước rồi worker dừng đột ngột, job đã bị xóa và kết quả có thể chưa được phát. Phát trước rồi ACK cho phép RabbitMQ giao lại job khi worker mất kết nối. Điều này có thể tạo bản sao. Trong PT4, subscriber dùng `TryAdd` để chỉ xử lý lần đầu, vẫn ACK bản trùng. Bộ nhớ này tồn tại trong một lần chạy. Hệ thống thật cần lưu ID bền vững cùng kết quả xử lý.

## BT1 – Analytics.Worker

Chạy `dotnet run --project src/Analytics.Worker` trước khi nộp bài. Dịch vụ có hàng đợi riêng, bind `submission.received` và `submission.graded`. Với bài 17301, số đếm chuyển từ 1 nhận, 0 chấm lúc 08:33:01 sang 1 nhận, 1 chấm lúc 08:33:03.

## Kiểm tra HTTP

Chạy `dotnet build` lần lượt trong `PubSubDemo` và `EventDrivenNotificationSystem`. Hai solution build thành công, 0 lỗi. Các ca 1–9 lần lượt trả 200, 200, 202, 200, 200, 404, 404, 400, 200. Ca 4 đọc `Processing` từ Submission.Api. Ca 5 đọc `Graded`, điểm 8 từ Notification.Api. Hai nơi lưu trạng thái riêng trong RAM.

## Đối chiếu ảnh minh chứng

Đã lưu ảnh B2, B4, B7, PT4a và PT4b trong thư mục anh. B7 là ảnh cộng điểm. B6 có nhật ký HTTP và ảnh requests.http cùng phản hồi ca 5. Ảnh PT3 cần thể hiện rõ dòng routing key đã sửa và đường dẫn hoặc mã commit.

| Ảnh | Nội dung cần thấy |
| --- | --- |
| B2 | Publisher và ba subscriber trên cùng màn hình, có EventId và MSSV |
| B4 | Submission.Api, Notification.Api, Grading.Worker và client nhận SignalR |
| B6 | requests.http bên trái và phản hồi ca 5 bên phải |
| PT4a | Subscriber bỏ qua EventId trùng |
| PT4b | Subscriber xử lý cùng EventId hai lần khi tắt chống trùng |
| B7 | Analytics.Worker nhận submission.received và submission.graded |

Có thể xem nhật ký đã chạy bằng `./hien-thi-kiem-thu.ps1 -Ca PT4a` và `-Ca PT4b`. Nhật ký hỗ trợ đối chiếu kết quả. Khi chụp minh chứng, dùng bố cục và chương trình đang chạy theo đề, giữ rõ MSSV và đường dẫn.

## Ảnh terminal bổ sung

### B2 – Nhật ký publisher và ba subscriber

![B2 – Nhật ký trong terminal](anh/B2-terminal.png)

### B4 – Nhật ký phát sự kiện v2

![Nhật ký v2 trong terminal](anh/B4-v2.png)

Ảnh này ghi nhật ký publisher/subscriber v2. Ảnh chạy EduSubmit xem ở mục B4 – Chạy EduSubmit.

### PT4a – Bỏ qua sự kiện trùng

![PT4a – dedup=True](anh/PT4a.png)

### PT4b – Xử lý sự kiện trùng hai lần

![PT4b – dedup=False](anh/PT4b.png)

### Client nhận điểm qua SignalR

![Kết quả client SignalR](anh/SignalR-terminal.png)

Ảnh này ghi kết quả client SignalR. Xem thêm ảnh Analytics và SignalR ở mục B7 bên dưới.

## B4 – Chạy EduSubmit

### Toàn bộ luồng chạy

![B4 – Hai API, worker và client nhận điểm qua SignalR](anh/B4-full.png)

Ảnh tổng hợp bốn terminal và các ảnh chi tiết của từng dịch vụ được đặt bên dưới.

### Hai API

![Submission.Api và Notification.Api](anh/B4-apis.png)

### Worker chấm bài

![Grading.Worker nhận và chấm bài](anh/B4-worker.png)

### Client nhận điểm

![Submission.RealtimeClient nhận điểm qua SignalR](anh/B4-client.png)

Ảnh B4 tổng thể hiển thị bốn terminal. Các ảnh chi tiết giúp đọc rõ kết quả từng dịch vụ.


### B7 – Analytics và SignalR

![B7 – Analytics nhận sự kiện và client nhận điểm qua SignalR](anh/B7-analytics.png)


### B6 – Kiểm tra HTTP ca 5

![B6 – requests.http và phản hồi 200 Graded, score 8](anh/B6-http.png)
