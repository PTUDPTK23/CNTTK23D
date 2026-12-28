# Bài 6 – Hàng đợi RabbitMQ và Worker

Tài liệu chung cho hai project thực hành: TaskQueueDemo và AsyncQueueSubmissionSystem.

## TaskQueueDemo

Các lệnh trong phần này chạy từ thư mục `TaskQueueDemo/`.

### Bước 1: Bật RabbitMQ

Chạy trong PowerShell và để cửa sổ này mở trong lúc thực hành:

```powershell
docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

- AMQP: `localhost:5672`
- Trang quản trị: <http://localhost:15672> (tài khoản mặc định `guest` / `guest`)
- Kiểm tra container ở cửa sổ khác: `docker ps --filter name=edusubmit-rabbitmq`

Ảnh RabbitMQ `rabbitmq:3-management` đã được tải ở bước chuẩn bị trang 28.

### Bước 2: Tạo solution

Solution gồm `Messaging.Contracts`, `MessageSender` và `TaskProcessor` trong `src/`.
Build từ thư mục `TaskQueueDemo`:

```powershell
dotnet build TaskQueueDemo.slnx
```

### Bước 3: Hợp đồng thông điệp

`QueueNames.TaskQueue` và record `TaskMessage` nằm trong `Messaging.Contracts` để hai
project dùng cùng tên queue và cùng cấu trúc JSON.

### Bước 4: Gửi thông điệp

```powershell
dotnet run --project src/MessageSender -- 5
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged durable
```

Khi chưa bật worker, `demo.task.queue` có `messages_ready=5` và
`messages_unacknowledged=0`. Sender khai báo queue durable, gửi JSON UTF-8 qua default
exchange với routing key là tên queue; message được đánh dấu persistent.

### Bước 5: Worker Service

`TaskProcessor` dùng `BackgroundService`. Host tạo một connection singleton với tự
phục hồi kết nối; mỗi worker tạo channel riêng.

### Bước 6: Consumer

`QueueWorker` đăng ký `AsyncEventingBasicConsumer` với `autoAck: false`. RabbitMQ đẩy
message tới callback; worker giải mã JSON rồi chấm giả lập trong 2 giây.

### Bước 7: ACK, NACK và prefetch

- Thành công: `BasicAckAsync` sau khi xử lý.
- Lỗi tạm: `BasicNackAsync(requeue: true)`; message `tam-thoi` được giao lại một lần.
- JSON hỏng: `BasicNackAsync(requeue: false)`; message `hong` bị loại.
- `Worker:PrefetchCount` mặc định là 1 để mỗi worker chỉ cầm một message chưa ACK.

### Bước 8: Cấu hình và vòng đời

Địa chỉ broker, tên worker, thời gian xử lý và prefetch đọc từ `appsettings.json`.
Có thể ghi đè bằng biến môi trường hoặc tham số dòng lệnh:

```powershell
$env:RabbitMQ__HostName = "localhost"
$env:Worker__Name = "W2"
dotnet run --project src/TaskProcessor -- --Worker:Name=W2
```

Khi dừng tiến trình bằng `Ctrl+C`, Host hủy token và đóng channel; message chưa ACK
được RabbitMQ đưa lại vào queue.

### Ảnh minh chứng

#### Bước 1: RabbitMQ và Docker

![Docker Hello World](TaskQueueDemo/screenshots/b1-docker-hello-world-1.png)

![Docker Hello World lần 2](TaskQueueDemo/screenshots/b1-docker-hello-world-2.png)

![Log kết nối RabbitMQ](TaskQueueDemo/screenshots/b1-rabbitmq-logs.png)

#### Bước 4: Gửi thông điệp

![MessageSender gửi 5 công việc và queue có 5 message](TaskQueueDemo/screenshots/b4-message-sender-ready-5.png)

#### Bước 5: Worker Service

![Worker Service kết nối RabbitMQ](TaskQueueDemo/screenshots/b5-worker-service.png)

#### Bước 6: Consumer

![Consumer xử lý message chưa ACK](TaskQueueDemo/screenshots/b6-consumer-unacked.png)

#### Bước 7: ACK, NACK và prefetch

![Lần chạy minh họa lỗi JSON](TaskQueueDemo/screenshots/b7-ack-nack-stacktrace.png)

![Gửi message tam-thoi](TaskQueueDemo/screenshots/b7-send-transient.png)

![Gửi JSON không hợp lệ](TaskQueueDemo/screenshots/b7-send-invalid-json.png)

![Kết quả ACK, NACK và giao lại message](TaskQueueDemo/screenshots/b7-ack-nack-final.png)

#### Bước 8: Cấu hình worker thứ hai

![Lần chạy đầu bị khóa file do worker còn chạy](TaskQueueDemo/screenshots/b8-first-build-locked.png)

![Worker W2 khởi động với prefetch bằng 1](TaskQueueDemo/screenshots/b8-worker-w2.png)

#### Kết quả kiểm tra tổng thể

![Build thành công, tám commit và queue rỗng](TaskQueueDemo/screenshots/final-build-commits-queue.png)

## AsyncQueueSubmissionSystem

Các lệnh trong phần này chạy từ thư mục `AsyncQueueSubmissionSystem/`.

Demo luồng nộp bài bất đồng bộ bằng ASP.NET Core Minimal API, RabbitMQ và một
worker console. API nhận bài và trả `202 Accepted`; Grading.Worker lấy job từ queue,
chấm giả lập trong hai giây rồi mới ACK.

### Chạy theo ba cửa sổ terminal

#### Cửa sổ 1: RabbitMQ

```powershell
docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

#### Cửa sổ 2: Submission.Api

```powershell
dotnet run --project src/Submission.Api --urls http://localhost:5000
```

#### Cửa sổ 3: Grading.Worker

```powershell
dotnet run --project src/Grading.Worker
```

Gửi bốn request trong [`requests.http`](AsyncQueueSubmissionSystem/requests.http) khi worker chưa chạy để thấy
hàng đợi giữ các job. Sau đó bật worker và quan sát bốn dòng `Da cham submission`;
RabbitMQ queue còn `Ready = 0`, `Unacked = 0`.

Để chạy trình diễn tuần tự và in cả kết quả nộp, queue, worker và truy vấn trạng thái
trên một terminal:

```powershell
.\scripts\demo-steps-5-6.ps1
```

### Cấu trúc

- `EduSubmit.Contracts`: tên queue và bốn record dùng chung giữa API và worker.
- `Submission.Api`: tạo submission, publish job và trả `202` cùng `statusUrl`.
- `Grading.Worker`: consume job với `autoAck: false`, chấm xong rồi ACK.

### Giải thích câu 3: nhiều worker cùng đọc hàng đợi

RabbitMQ dùng mô hình competing consumers khi nhiều worker đăng ký consume cùng một
queue: mỗi message được giao cho một consumer để xử lý, không tự nhân bản thành một
bản cho từng worker. Broker phân phối các message còn sẵn cho những consumer đang
nhận việc; consumer chỉ hoàn tất message sau khi gửi ACK. Nếu worker lỗi và NACK với
`requeue: true`, message có thể được đưa lại vào queue để một consumer xử lý tiếp.

Prefetch giới hạn số message chưa ACK mà một consumer được giữ cùng lúc. Prefetch
thấp giúp tránh dồn nhiều việc chưa xử lý vào một worker; trong `TaskQueueDemo`,
`Worker:PrefetchCount` mặc định là 1. `Grading.Worker` hiện chưa gọi `BasicQosAsync`,
nên project Async chưa đặt giới hạn prefetch tường minh.

Nếu bổ sung `Notification.Worker`, không nên để nó cùng consume
`edusubmit.grading.jobs` khi cả grading và notification đều cần nhận mọi submission:
hai worker sẽ cạnh tranh, khiến mỗi message chỉ tới một trong hai. Thiết kế phù hợp
là publish một sự kiện submission qua exchange rồi định tuyến vào hai queue riêng,
ví dụ `edusubmit.grading.jobs` và `edusubmit.notification.jobs`; mỗi worker consume
queue của mình. Như vậy cả hai tác vụ đều nhận được sự kiện và ACK độc lập. Hiện
`Notification.Worker`, exchange và queue notification chưa được triển khai trong
project này.

### Bước 6: Kiểm tra trạng thái

POST trả `statusUrl`, sau đó máy khách dùng `GET /api/submissions/{submissionId}` để
hỏi trạng thái. Trong bài này, API và worker giao tiếp một chiều qua RabbitMQ nên
GET vẫn trả `Processing` cả sau khi worker đã chấm xong. `SubmissionStore` giữ trạng
thái trong `ConcurrentDictionary` của tiến trình API; luồng worker gọi ngược API để
cập nhật kết quả chưa thuộc phần thực hành này.

Các request GET mẫu nằm ở cuối [`requests.http`](AsyncQueueSubmissionSystem/requests.http). Mã submission bắt
đầu từ `1001` sau mỗi lần khởi động API; mã không tồn tại trả `404`.

### Bảng phá thử

| Ca | Thao tác và kết quả cần quan sát | Ảnh |
| --- | --- | --- |
| PT1 | POST thiếu `answerText`: API trả `202`; worker báo lỗi và giữ message chưa ACK, queue hiện `Unacked = 1`. Dừng worker sẽ giải phóng message về queue. | ![PT1: POST thiếu answerText, worker lỗi và message chưa ACK](anh/PT1.png) |
| PT2 | Dừng RabbitMQ rồi POST: API trả `500` với lỗi kết nối broker (`BrokerUnreachableException`). | ![PT2: POST khi RabbitMQ đã dừng](anh/PT2.png) |
| PT3 | Dừng `Grading.Worker` giữa lúc chấm: queue đổi từ `Unacked = 1` sang `Ready = 1`; bật worker lại, console in `GIAO LAI` và queue trở về `Ready = 0`. | Trước: ![PT3a: worker dừng khi message chưa ACK](anh/PT3a.png)<br>Sau: ![PT3b: worker mới nhận lại message](anh/PT3b.png) |
| PT4 | Khi worker dừng, gửi ba bài để queue có `Ready = 3`; bật worker và quan sát queue về `Ready = 0`. | Trước: ![PT4a: ba message đang chờ](anh/PT4a.png)<br>Sau: ![PT4b: worker xử lý xong ba message](anh/PT4b.png) |

Ảnh phải là ảnh chụp terminal thật, lưu trong `anh/` theo tên ở bảng. Cần thấy
thao tác, kết quả, đường dẫn project có mã sinh viên và mã commit ngắn; nội dung ảnh
phải khớp với kết quả thực tế của ca.

Chạy lần lượt bốn ca và giữ mỗi kết quả trên terminal để chụp:

```powershell
dotnet build AsyncQueueSubmissionSystem.slnx
.\scripts\run-chaos-tests.ps1
```

Script tạm dừng giữa các ca để có thể chụp từng kết quả trước khi tiếp tục.

### Ảnh minh chứng AsyncQueueSubmissionSystem

#### Chạy được: CD1 và CD2

| Mã | Nội dung cần thấy | Ảnh |
| --- | --- | --- |
| CD1 | Terminal có đường dẫn project và mã commit; `Submission.Api` và `Grading.Worker` đang chạy, worker kết nối RabbitMQ thành công. | API: ![CD1: Submission.Api đang chạy](anh/CD1.png)<br>Worker: ![CD1: Grading.Worker đang nghe RabbitMQ](anh/CD1-worker.png) |
| CD2 | RabbitMQ Management tại `http://localhost:15672`, tab **Queues**, hàng `edusubmit.grading.jobs` và các cột **Ready**/**Unacked** nhìn thấy rõ. Có thể chụp lúc worker dừng và queue có message Ready. | ![CD2: RabbitMQ Queues hiển thị Ready và Unacked](anh/CD2.png) |

Lưu ảnh chụp terminal và RabbitMQ thật trong `Bai6/anh/` đúng tên `CD1.png`
và `CD2.png`. Ảnh cần thể hiện đường dẫn project có mã sinh viên và mã commit
ngắn để đối chiếu.

#### Bước 1: EduSubmit.Contracts

![Build EduSubmit.Contracts thành công](AsyncQueueSubmissionSystem/screenshots/async-e1-contracts-build.png)

#### Bước 2: Submission.Api

![Build Submission.Api thành công](AsyncQueueSubmissionSystem/screenshots/async-e2-api-build.png)

#### Bước 3: RabbitMQ publisher

![POST 202 Accepted; queue Ready 2, Unacked 0 khi worker chưa chạy](AsyncQueueSubmissionSystem/screenshots/async-e3-publisher-ready-2.png)

#### Bước 4: Grading.Worker

![Worker chấm submission và ACK; queue Ready 0, Unacked 0](AsyncQueueSubmissionSystem/screenshots/async-e4-worker-ack.png)

#### Bước 5–6: Chạy toàn luồng và kiểm tra trạng thái

![Bốn POST 202, worker chấm bốn bài, queue rỗng và GET vẫn trả Processing](AsyncQueueSubmissionSystem/screenshots/async-e5-e6-full-demo.png)

