# Bài 6 – Hàng đợi RabbitMQ và Worker Service

## Chuẩn bị Docker và RabbitMQ

### Kiểm tra phiên bản Docker

Lệnh `docker --version` hiển thị Docker 29.8.2.

![Lệnh docker --version và phiên bản Docker](docs/docker-version.png)

### Chạy thử một container

Lệnh `docker run hello-world` in thông báo `Hello from Docker!`, xác nhận Docker chạy được container mẫu.

![Lệnh docker run hello-world và kết quả](docs/docker-hello-world.png)

### Tải image RabbitMQ

Lệnh `docker pull rabbitmq:3-management` tải thành công image RabbitMQ có giao diện quản trị.

![Lệnh docker pull rabbitmq:3-management và kết quả tải](docs/docker-pull-rabbitmq.png)

## TaskQueueDemo – Bước 1. Bật RabbitMQ

Chạy lệnh sau trong một cửa sổ terminal và giữ cửa sổ đó mở khi thực hành.

```powershell
docker run --name edusubmit-rabbitmq --rm -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
```

Cổng 5672 dành cho ứng dụng kết nối AMQP, cổng 15672 dành cho trang quản trị. Cả hai cổng chỉ mở trên máy này. Log xác nhận `Server startup complete` và API quản trị chấp nhận tài khoản mặc định `guest / guest`.

Mở [RabbitMQ Management](http://localhost:15672/) để xem Overview, Connections, Channels và Queues. Trong Queues, **Ready** là số thông điệp đang chờ giao, còn **Unacked** là số thông điệp đã giao nhưng worker chưa xác nhận.

![Lệnh kiểm tra container, cổng và log RabbitMQ](docs/taskqueuedemo-buoc1-kiem-tra.png)

## TaskQueueDemo – Bước 2. Tạo solution ba project

| Project | Mẫu .NET | Vai trò |
| --- | --- | --- |
| `Messaging.Contracts` | `classlib` | Chứa hợp đồng thông điệp dùng chung |
| `MessageSender` | `console` | Gửi thông điệp vào RabbitMQ |
| `TaskProcessor` | `worker` | Nhận và xử lý thông điệp dưới dạng dịch vụ nền |

`MessageSender` và `TaskProcessor` cùng tham chiếu `Messaging.Contracts` và dùng gói `RabbitMQ.Client` phiên bản `7.2.2`.

Trong thư mục `Bai6/TaskQueueDemo`, chạy `dotnet sln list` để kiểm tra danh sách project và `dotnet build TaskQueueDemo.slnx` để build. Kết quả trên .NET 10 là 0 cảnh báo và 0 lỗi.

Hai ảnh tạo solution và thêm gói được chụp khi chạy lại trong thư mục tạm. Ảnh build được chụp trong thư mục bài làm.

![Lệnh tạo solution và ba project kèm kết quả](docs/taskqueuedemo-buoc2-tao-solution-va-project.png)

![Lệnh thêm tham chiếu và cài RabbitMQ.Client kèm kết quả](docs/taskqueuedemo-buoc2-tham-chieu-va-nuget.png)

![Lệnh liệt kê project và build TaskQueueDemo kèm kết quả trong CMD](docs/taskqueuedemo-buoc2-build.png)

## TaskQueueDemo – Bước 3. Hợp đồng thông điệp dùng chung

`Messaging.Contracts` định nghĩa hằng `QueueNames.TaskQueue` có giá trị `demo.task.queue` và record `TaskMessage` gồm `TaskId`, `TaskName`, `Priority` và `CreatedAt`. Bên gửi và bên nhận cùng tham chiếu một hợp đồng, giúp tránh gõ lệch tên hàng đợi và thống nhất các trường khi chuyển thông điệp thành JSON.

Build solution thành công với 0 cảnh báo và 0 lỗi.

![Lệnh xem hợp đồng và lệnh build TaskQueueDemo kèm kết quả trong CMD](docs/taskqueuedemo-buoc3-hop-dong.png)

## TaskQueueDemo – Bước 4. Gửi việc bằng MessageSender

`MessageSender` mở một kết nối TCP tới RabbitMQ và dùng một channel để khai báo hàng đợi rồi gửi việc. Hàng đợi `demo.task.queue` có `durable: true`, `exclusive: false` và `autoDelete: false`. Khai báo lại với cùng tham số sẽ dùng lại hàng đợi hiện có.

Bên gửi chuyển mỗi `TaskMessage` thành JSON UTF-8, đặt `ContentType` là `application/json`, dùng mã việc làm `MessageId` và đặt `Persistent = true`. Exchange mặc định chuyển thông điệp đến hàng đợi có tên trùng với routing key. Bên gửi thoát sau khi gửi và không chờ worker xử lý.

Từ thư mục `TaskQueueDemo`, chạy các lệnh sau khi RabbitMQ đã sẵn sàng và chưa có worker nhận việc.

```cmd
dotnet run --project src/MessageSender -- 5
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged messages durable
```

Để chụp lại CMD, chạy MessageSender với broker thử riêng trên 127.0.0.2. Mỗi thông điệp trong lần chạy này có 107 byte. RabbitMQ báo Ready = 5, Unacked = 0 và Total = 5. Solution trong thư mục bài làm build thành công với 0 cảnh báo và 0 lỗi.

![CMD chạy MessageSender, kiểm tra hàng đợi và hiển thị kết quả](docs/taskqueuedemo-buoc4-gui-va-kiem-tra.png)

![Tab Queues của RabbitMQ hiển thị demo.task.queue với Ready 5, Unacked 0 và Total 5](docs/taskqueuedemo-buoc4-rabbitmq-queues.png)

## TaskQueueDemo – Bước 5. Dựng Worker Service

`TaskProcessor` dùng Generic Host để quản lý vòng đời của `QueueWorker`. Host đăng ký một `IConnection` dùng chung, lấy địa chỉ từ `RabbitMQ:HostName` với mặc định `localhost` và đặt khoảng thử phục hồi kết nối sau sự cố là 10 giây.

`QueueWorker` kế thừa `BackgroundService`, ghi log khi kết nối RabbitMQ và chờ tín hiệu dừng. Ở bước này worker chưa đăng ký nhận thông điệp, nên 5 việc từ bước 4 vẫn ở trạng thái Ready.

Chạy `dotnet run --project src/TaskProcessor` từ thư mục `TaskQueueDemo` khi RabbitMQ đang chạy. CMD trên bản sao kiểm tra hiển thị `Application started` và `Connected to RabbitMQ (IsOpen: True)`. Solution trong thư mục bài làm build thành công với 0 cảnh báo và 0 lỗi.

![Lệnh build và chạy TaskProcessor kèm kết quả kết nối RabbitMQ trong CMD](docs/taskqueuedemo-buoc5-worker.png)

## TaskQueueDemo – Bước 6. Consumer nhận thông điệp

Trong bản sao kiểm tra, `QueueWorker` đăng ký `ReceivedAsync` và đọc JSON từ `ea.Body.Span`. Worker nhận đủ năm việc và để RabbitMQ chờ xác nhận vì consumer dùng `autoAck: false`. Khi worker chạy, Ready = 0, Unacked = 5 và Consumers = 1. Khi dừng worker, năm việc quay về Ready.

![Lệnh chạy TaskProcessor và log nhận đủ năm việc](docs/taskqueuedemo-buoc6-nhan-viec.png)

![Lệnh kiểm tra RabbitMQ và kết quả có năm việc Unacked](docs/taskqueuedemo-buoc6-unacked.png)

## TaskQueueDemo – Bước 7. Ack, nack và prefetch

Worker gọi `BasicQosAsync` sau khi khai báo hàng đợi và trước khi đăng ký consumer. Mặc định `Worker:PrefetchCount = 1`, nên mỗi worker giữ tối đa một việc chưa xác nhận. Mỗi lệnh ack hoặc nack dùng `ea.DeliveryTag` và `multiple: false`.

| Tình huống | Cách xử lý | Kết quả chạy thử |
| --- | --- | --- |
| Việc thường | Xử lý xong rồi `BasicAckAsync` | W1 xử lý 2 việc, W2 xử lý 3 việc |
| Việc `tam-thoi` | Lần đầu nack với `requeue: true` | Việc được giao lại và được ack |
| JSON hỏng, null hoặc thiếu mã/tên việc | Nack với `requeue: false` | Thông điệp gửi bằng chế độ `hong` bị loại |

Để tái hiện, mở hai CMD chạy worker từ `TaskQueueDemo`. Chạy các lệnh gửi trong CMD thứ ba khi cả hai worker đã kết nối.

```cmd
dotnet run --project src/TaskProcessor
dotnet run --project src/TaskProcessor -- --Worker:Name=W2
dotnet run --project src/MessageSender -- 5
dotnet run --project src/MessageSender -- 1 tam-thoi
dotnet run --project src/MessageSender -- hong
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged consumers
```

Ảnh được chụp khi thử trên bản sao với broker riêng ở `127.0.0.2`. Kết thúc lượt thử, Ready = 0, Unacked = 0 và Consumers = 2.

![CMD gửi ba loại thông điệp và kiểm tra hàng đợi](docs/taskqueuedemo-buoc7-sender.png)

![Log W1 nhận lại việc lỗi tạm và ack](docs/taskqueuedemo-buoc7-w1.png)

![Log W2 loại JSON hỏng](docs/taskqueuedemo-buoc7-w2.png)

## TaskQueueDemo – Bước 8. Cấu hình và vòng đời

`appsettings.json` đặt `RabbitMQ:HostName` là `localhost`, `Worker:Name` là `W1`, `Worker:DelaySeconds` là `2` và `Worker:PrefetchCount` là `1`. Có thể ghi đè host bằng biến môi trường và ghi đè tên, độ trễ bằng đối số dòng lệnh. Ví dụ với broker cục bộ trong PowerShell:

```powershell
$env:RabbitMQ__HostName = "localhost"
dotnet run --project src/TaskProcessor -- --Worker:Name=W2 --Worker:DelaySeconds=0
```

Host dùng một connection singleton trong suốt vòng đời ứng dụng. Worker mở một channel và đóng khi Host hủy `stoppingToken`. RabbitMQ.Client thử khôi phục kết nối đã thiết lập với khoảng chờ 10 giây giữa các lần thử. Trong lượt thử trên broker riêng, worker `W8` nhận cấu hình host `127.0.0.2` và độ trễ `0`, rồi nhận và ack việc mới sau khi broker khởi động lại mà không cần chạy lại worker.

![CMD đặt biến môi trường, chạy Worker W8 và ghi log ack sau khi RabbitMQ phục hồi](docs/taskqueuedemo-buoc8-worker.png)

![CMD khởi động lại broker, kiểm tra consumer và gửi việc](docs/taskqueuedemo-buoc8-recovery.png)

### Phá thử TaskQueueDemo

Các dự đoán được ghi trước khi thử. Ba ca đầu dùng chương trình AMQP tạm trên broker riêng. Ca cuối chạy `MessageSender` của bài.

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
| --- | --- | --- | --- |
| Khai báo nhầm `demo.task.quue` | Tạo hàng đợi khác, việc trong hàng đúng vẫn chờ | `demo.task.quue` có 0 Ready, `demo.task.queue` có 2 Ready | RabbitMQ định danh hàng đợi theo tên trong vhost |
| Khai báo lại cùng tên với `durable: false` | Broker từ chối với `PRECONDITION_FAILED` | `406 PRECONDITION_FAILED`, giá trị hiện tại là `true` | Hàng đợi cùng tên phải có cấu hình tương thích |
| Khởi động lại broker với một thông điệp persistent và một thông điệp transient | Chỉ thông điệp persistent còn trong hàng đợi durable | Sau restart còn 1 Ready với nội dung `persistent` | Hàng đợi durable tồn tại qua restart và giữ thông điệp được đánh dấu persistent |
| Dừng broker rồi chạy `MessageSender` | `BrokerUnreachableException` | Sender báo `BrokerUnreachableException` | Lần mở kết nối đầu tiên thất bại khi broker không lắng nghe |

![CMD chạy bốn ca phá thử cấu hình và vòng đời RabbitMQ](docs/taskqueuedemo-buoc8-pha-thu.png)

## EduSubmit – Bước 1. Solution và hợp đồng thông điệp

`AsyncQueueSubmissionSystem` gồm `EduSubmit.Contracts`, `Submission.Api` và `Grading.Worker`. API và worker cùng tham chiếu thư viện hợp đồng và dùng `RabbitMQ.Client` 7.2.2.

Hàng đợi dùng chung là `edusubmit.grading.jobs`. Bốn record mô tả dữ liệu gửi lên API, việc chấm trong RabbitMQ, phản hồi 202 và phản hồi tra trạng thái. Việc chấm chứa câu trả lời để worker xử lý trực tiếp.

![Lệnh tạo solution và ba project](docs/edusubmit-buoc1-tao-project.png)

![Lệnh thêm tham chiếu và RabbitMQ.Client](docs/edusubmit-buoc1-goi-nuget.png)

![Lệnh liệt kê project và build solution](docs/edusubmit-buoc1-tham-chieu-build.png)

![Nội dung hợp đồng và kết quả build thư viện](docs/edusubmit-buoc1-hop-dong.png)

## EduSubmit – Bước 2. API nhận bài và tra trạng thái

`Submission.Api` chạy ở cổng 5000. POST kiểm tra dữ liệu, cấp mã bằng `Interlocked.Increment`, gửi việc qua hợp đồng publisher, lưu `Processing` trong bộ nhớ và trả 202 cùng URL tra trạng thái. GET trạng thái trả 200 cho mã đã có và 404 cho mã lạ.

Ở mốc bước 2, GET `/` trả 200, mã lạ trả 404 và dữ liệu thiếu trả 400. POST hợp lệ trả 503 cho đến khi publisher RabbitMQ được đăng ký ở bước 3.

![Lệnh thử các route API trước khi đăng ký publisher](docs/edusubmit-buoc2-api.png)

## EduSubmit – Bước 3. Gửi việc qua RabbitMQ

DI đăng ký `RabbitMqPublisher`. Mỗi lần gửi mở connection và channel, khai báo hàng đợi durable rồi gửi JSON UTF-8 dạng persistent. API chờ broker xác nhận đã nhận việc trước khi trả HTTP 202. API trả 500 khi gửi việc sang RabbitMQ thất bại.

Trên broker thử ở `127.0.0.2`, bốn lượt POST đều trả 202 với các mã 1001–1004. GET mã 1001 trả 200 `Processing`, mã 9999 trả 404 và JSON hỏng trả 400. Khi worker chưa chạy, hàng đợi có Ready = 4 và Unacked = 0.

![Lệnh chạy Submission.Api ở cổng 5000](docs/edusubmit-buoc3-api-start.png)

![Lệnh gửi bài, tra trạng thái và kiểm tra hàng đợi RabbitMQ](docs/edusubmit-buoc3-api-202.png)

## EduSubmit – Bước 4. Worker chấm bài

`Grading.Worker` là console consumer, dùng `RabbitMQ__HostName` để chọn broker và đăng ký `autoAck: false`. Worker tính điểm theo độ dài câu trả lời sau khi trim. Từ 80 ký tự được 10 điểm, từ 40 được 8, từ 12 được 6 và ngắn hơn được 3. Worker chờ 2 giây mô phỏng chấm bài rồi mới ack. Thông điệp lỗi bị từ chối bằng nack với `requeue: false`.

![Lệnh kiểm tra ngưỡng điểm, thời gian chấm và build Grading.Worker](docs/edusubmit-buoc4-worker-build.png)

## EduSubmit – Bước 5. Chạy luồng nộp và chấm bài

Bật RabbitMQ trước, chạy `dotnet run --project src/Submission.Api` rồi dùng [requests.http](requests.http) ở thư mục Bai6 để nộp bốn bài trước khi bật `dotnet run --project src/Grading.Worker`. Trong lượt thử, worker chấm lần lượt bài 1001–1004, mỗi bài 8 điểm. Sau khi chấm, hàng đợi về Ready = 0 và Unacked = 0. Ở phạm vi bước 5, API vẫn lưu `Processing` và điểm xuất hiện trong log worker.

Các ca bổ sung cho thấy thiếu `answerText` trả 400, câu trả lời ngắn được nhận với 202, và dừng broker thử nghiệm làm POST trả 500. GET mã của lần gửi thất bại trả 404.

![Lệnh chạy worker và kết quả chấm bốn bài](docs/edusubmit-buoc5-cham-bai.png)

![Lệnh kiểm tra hàng đợi đã hết việc](docs/edusubmit-buoc5-hang-doi-rong.png)

## EduSubmit – Bước 6. Poll trạng thái và nhận kết quả chấm

`POST /api/submissions` vẫn trả `202 Accepted`, trạng thái `Processing` và `statusUrl`. Client dùng URL đó để hỏi lại `GET /api/submissions/{id}` sau vài giây. Khi chấm xong, `Grading.Worker` gọi `PUT /api/submissions/{id}/result` để API cập nhật `Graded` cùng `score`; worker chỉ ack sau khi callback thành công. Nếu callback lỗi, worker nack với `requeue: true`. Kết quả được cập nhật theo mã bài nên lần giao lại không tạo một bài nộp mới.

Mỗi worker đặt `prefetchCount = 1`, vì vậy nó giữ tối đa một bài chưa ack. Có thể chạy nhiều consumer trên cùng hàng đợi. `WORKER_NAME` và `GRADING_DELAY_SECONDS` giúp phân biệt worker và tái hiện ca dừng giữa lúc chấm; mặc định tên là `W1`, thời gian chấm là 2 giây.

```powershell
$env:RabbitMQ__HostName = 'localhost'
$env:SubmissionApi__BaseUrl = 'http://localhost:5000'
$env:WORKER_NAME = 'W1'
$env:GRADING_DELAY_SECONDS = '2'
dotnet run --project src/Grading.Worker
```

Sau khi bật API và gửi một bài, GET theo `statusUrl` ban đầu trả `Processing`. Worker hoàn tất thì cùng URL trả `Graded` và điểm.

#### Luồng xử lý EduSubmit (5 bước)

```mermaid
sequenceDiagram
    participant C as Client
    participant A as Submission.Api
    participant R as RabbitMQ
    participant W as Grading.Worker

    C->>A: 1. POST /api/submissions
    A->>A: 2. Kiểm tra dữ liệu & cấp ID
    A->>R: 3. Publish job persistent & chờ confirm
    R-->>A: Broker confirm
    A-->>C: 202 Accepted + statusUrl (Processing)
    R->>W: Giao job (autoAck: false)
    W->>W: 4. Chấm bài
    W->>A: PUT /api/submissions/{id}/result
    W->>R: BasicAckAsync
    C->>A: 5. Poll GET /api/submissions/{id} (lặp đến khi Graded)
```

**Câu 1. Vì sao POST trả 202 Accepted thay vì 200 OK?** Khi RabbitMQ xác nhận đã nhận việc, API đã hoàn thành bước tiếp nhận bài. Tại thời điểm trả phản hồi, worker còn phải chấm và API chưa có điểm để trả. HTTP 202 diễn đạt đúng trạng thái đó. Nếu API chờ chấm xong rồi trả điểm ngay trong phản hồi POST, HTTP 200 sẽ phù hợp với luồng đồng bộ ấy. Trong luồng hiện tại, POST trả `Processing` và `statusUrl`. GET theo URL đó trả HTTP 200 khi tra cứu thành công, với `Processing` hoặc `Graded` tùy tiến độ.

### Kiểm tra vòng đời và chia tải

- Tắt worker, gửi ba bài: cả ba POST vẫn trả 202 và RabbitMQ có Ready = 3, Unacked = 0. Bật lại worker thì cả ba được chấm.
- Đặt W1 chấm 10 giây, gửi một bài rồi dừng W1 khi Unacked = 1. RabbitMQ trả bài về Ready = 1; W2 chấm lại cùng mã. API trả `Graded`, không sinh thêm mã bài.
- Bật ba worker với prefetch 1, gửi mười bài: ba consumer cùng nhận việc, cả mười mã khác nhau đều được chấm; cuối lượt Ready = 0, Unacked = 0.

### Bài tập và tổng kết (trang 60–64)

- **BT1 (bắt buộc):** Trường `Priority` mặc định là `1` và chỉ nhận giá trị `1..3` (ngoài khoảng trả `400 Bad Request`). Thông điệp mang theo và ghi log `priority`, nhưng không cấu hình RabbitMQ priority queue.
- **BT2 (tùy chọn – đã kiểm chứng):** Chạy ba worker với `prefetchCount = 1` và gửi 10 bài; các consumer chia nhau xử lý đủ 10 mã duy nhất, cuối lượt `Ready = 0`, `Unacked = 0`.

  Bảng phân phối quan sát từ lần chạy cục bộ (tỉ lệ chia giữa các worker có thể thay đổi tùy tốc độ xử lý):

  | Worker | Các mã bài đã xử lý | Số lượng | Trạng thái cuối hàng đợi |
  | --- | --- | --- | --- |
  | `W1` | `1001, 1004, 1007, 1010` | `4` | `Ready = 0`, `Unacked = 0` |
  | `W2` | `1002, 1005, 1008` | `3` | `Ready = 0`, `Unacked = 0` |
  | `W3` | `1003, 1006, 1009` | `3` | `Ready = 0`, `Unacked = 0` |

- **BT3 (tùy chọn – đã kiểm chứng):** Dừng worker trước khi ack khiến RabbitMQ trả thông điệp từ `Unacked` về `Ready` và giao lại cho worker khác; kết quả `Graded` được cập nhật theo đúng mã bài cũ.
**Câu 3 và BT4. Nhiều worker đọc cùng một hàng đợi thì chuyện gì xảy ra?** Với ba `Grading.Worker` trên `edusubmit.grading.jobs`, RabbitMQ giao mỗi lượt nhận của một bài cho một worker. Các worker chia nhau xử lý theo khả năng nhận việc, nên tỉ lệ 4/3/3 trong BT2 có thể thay đổi. Nếu một worker dừng trước khi ACK, bài có thể được giao lại.

Nếu `Notification.Worker` cũng đọc hàng đợi đó, nó cạnh tranh nhận việc với `Grading.Worker`. Nếu nó chỉ ghi thông báo rồi ACK, bài nó nhận có thể kẹt ở `Processing` vì dịch vụ chấm không nhận bài đó. Slide trang 62 ghi nhận 3 trong 4 bài gặp tình huống này trong lượt minh họa. Giữ hàng đợi việc chấm riêng cho `Grading.Worker`. Sau khi chấm, worker phát sự kiện `SubmissionGraded` qua fanout exchange, với hàng đợi riêng cho thông báo và hàng đợi riêng cho nhật ký. Mỗi hàng đợi được gắn vào exchange nhận một bản sao sự kiện. Phần này là phương án thiết kế theo slide.
- **So sánh Callback `PUT` và Fanout event:** Callback `PUT /api/submissions/{id}/result` cập nhật trực tiếp trạng thái vào `Submission.Api` để client poll; fanout event phù hợp khi nhiều dịch vụ cần nhận thông báo kết quả độc lập hoặc đẩy real-time.
- **So sánh REST, gRPC và Queue:** REST và gRPC phù hợp giao tiếp đồng bộ, phản hồi tức thì; hàng đợi (RabbitMQ) tách rời bên gửi và bên xử lý, chịu tải đột biến, đảm bảo độ tin cậy qua `durable` và `ack`, đồng thời dễ mở rộng số lượng worker.

### Độ tin cậy, at-least-once và sự cố worker (trang 66–69)

- **At-least-once và tính idempotent:** Thông điệp chưa được `ack` có thể được RabbitMQ giao lại sau khi worker gặp sự cố. Vì vậy, hiệu ứng xử lý (như `PUT /api/submissions/{id}/result` cập nhật theo mã bài) cần có tính **idempotent** để việc giao lại không tạo bản ghi trùng hay sai lệch dữ liệu, và không cam kết *exactly-once*.
- **Câu 2. Nếu dịch vụ chấm tắt trong lúc sinh viên nộp bài thì sao?** Khác với mô hình đồng bộ ở Bài 5 (trả `503` / không tiếp nhận bài khi dịch vụ xử lý ngừng hoạt động), ở Bài 6 `Submission.Api` vẫn có thể trả `202 Accepted` nếu RabbitMQ đã xác nhận nhận việc `durable`/`persistent`; việc nằm chờ trong hàng đợi và worker sẽ xử lý tiếp sau khi khởi động lại.

### Phá thử EduSubmit

| Thao tác | Dự đoán | Kết quả | Giải thích | Ảnh |
| --- | --- | --- | --- | --- |
| PT1. POST thiếu `answerText` | API từ chối trước khi gửi việc | HTTP 400 | API kiểm tra `answerText` trước khi gửi vào RabbitMQ. Kết quả HTTP 400 khớp lời giải BT1 ở trang 61 của slide Bài 6. Ca minh họa ở trang 59 dùng bản trước khi kiểm tra đầu vào và ghi nhận HTTP 202, lỗi ở worker và Unacked = 1. | ![PT1 - thiếu answerText trả 400](anh/PT1.png) |
| PT2. Tắt RabbitMQ rồi POST bài hợp lệ | API trả HTTP 500 và ghi lỗi kết nối | Container `Exited`, POST trả HTTP 500 và API ghi `BrokerUnreachableException` | API không gửi được việc khi RabbitMQ đã dừng. Ảnh chụp trên commit `6a35ae0`. | ![PT2 - RabbitMQ tắt, POST trả 500](anh/PT2.png) |
| PT3. Dừng W1 giữa lúc chấm rồi bật W2 | Việc chưa ACK quay lại hàng đợi và W2 nhận cùng mã bài | Bài 1003 trả HTTP 202. Khi W1 đang giữ việc: Ready = 0, Unacked = 1. Sau khi dừng W1: Ready = 1, Unacked = 0. W2 in `GIAO LAI submission 1003` rồi chấm đúng bài đó được 6 điểm. Ảnh chụp trên commit `55138f2`. | RabbitMQ giao lại thông điệp chưa ACK khi kết nối của worker đóng. Worker in `GIAO LAI` khi RabbitMQ đánh dấu thông điệp được giao lại. | ![PT3a - trước và sau khi dừng W1](anh/PT3a.png)<br>![PT3b - W2 nhận lại và chấm bài 1003](anh/PT3b.png) |
| PT4. Dừng worker, nộp ba bài rồi chạy lại worker | Ba bài nằm chờ và được chấm khi worker chạy lại | Ba bài 1005–1007 trả HTTP 202. Trước khi bật worker, `Ready=3`, `Unacked=0`. Sau khi bật worker, cả ba `Graded` với 6 điểm và hàng đợi về 0. | Broker giữ việc trong hàng đợi khi chưa có consumer. | ![PT4a - ba bài chờ khi worker tắt](anh/PT4a.png)<br>![PT4b - ba bài Graded và hàng đợi về 0](anh/PT4b.png) |

### Ảnh minh chứng chạy được

**CD1. EduSubmit chạy và chấm bài.** API nghe tại cổng 5000. POST với priority 3 trả HTTP 202 cho bài 1001 và W2 chấm đúng bài đó được 6 điểm. Ảnh chụp trên commit `aab718f`.

![CD1 - API trả 202 và W2 chấm cùng bài](anh/CD1.png)

**CD2. RabbitMQ Queues khi worker đang tắt.** Ba bài 1002–1004 trả HTTP 202. Hàng đợi có Ready = 3, Unacked = 0 và Total = 3. Ảnh chụp trên commit `aab718f`.

![CD2 - RabbitMQ hiển thị ba bài đang chờ](anh/CD2.png)

Xem [lệnh PowerShell để chụp CD1, CD2 và PT1–PT4](docs/lenh-chup-anh.md).


Trạng thái và điểm hiện lưu trong bộ nhớ của `Submission.Api`; khởi động lại API sẽ mất lịch sử tra cứu. RabbitMQ giữ các việc chưa ack trong hàng durable, nhưng lưu kết quả bền vững cần thêm kho dữ liệu ngoài phạm vi bước này. Luồng phản hồi bằng event/SignalR thuộc Bài 7.
