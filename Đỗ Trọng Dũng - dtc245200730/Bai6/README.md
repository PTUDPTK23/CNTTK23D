# Bài 6 – Xử lý bất đồng bộ với hàng đợi RabbitMQ và Worker Service

Sinh viên: **Đỗ Trọng Dũng – dtc245200730**

| Solution | Project | Vai trò |
|---|---|---|
| `TaskQueueDemo` | `Messaging.Contracts`, `MessageSender`, `TaskProcessor` | Ví dụ cơ bản: gửi việc vào hàng đợi `demo.task.queue`, Worker Service nhận, ack/nack |
| `AsyncQueueSubmissionSystem` | `EduSubmit.Contracts`, `Submission.Api` (cổng 5000), `Grading.Worker` | EduSubmit: API nhận bài trả 202 ngay, worker chấm ở nền qua hàng đợi `edusubmit.grading.jobs` |

RabbitMQ chạy trong **WSL Ubuntu**, cài trực tiếp bằng `apt` (không qua Docker): cổng AMQP 5672, trang quản trị http://localhost:15672 (guest / guest).

---

## Phần 1 – TaskQueueDemo

### Bước 1: bật RabbitMQ, mở trang quản trị

Slide dùng `docker run ... rabbitmq:3-management`. Cài RabbitMQ trong Ubuntu WSL có sẵn, cùng cổng và cùng trang quản trị:

```powershell
wsl -d Ubuntu -u root -- apt-get install -y rabbitmq-server
wsl -d Ubuntu -u root -- rabbitmq-plugins enable rabbitmq_management
wsl -d Ubuntu -u root -- systemctl start rabbitmq-server    # tắt: systemctl stop rabbitmq-server
```

![Bật RabbitMQ trong WSL](anh/tq-buoc1-rabbitmq.png)

Terminal cho thấy dịch vụ `rabbitmq-server` đang `active` trong Ubuntu WSL và lắng nghe trên cổng 5672 (AMQP) và 15672 (trang quản trị). Chrome trên Windows truy cập được trang quản trị tại `localhost:15672`. Giải thích: RabbitMQ là **broker** (bưu điện) đứng giữa bên gửi và bên nhận. WSL 2 tự chuyển cổng của Ubuntu ra `localhost` của Windows nên ứng dụng .NET chạy trên Windows nối `localhost:5672` như khi dùng Docker.

### Bước 2: solution ba project, bên nhận tạo bằng mẫu `worker`

![Solution và kết quả build](anh/tq-buoc2-solution.png)

```powershell
dotnet new sln -n TaskQueueDemo --format slnx
dotnet new classlib -n Messaging.Contracts -o src/Messaging.Contracts
dotnet new console -n MessageSender -o src/MessageSender
dotnet new worker -n TaskProcessor -o src/TaskProcessor
dotnet sln add src/Messaging.Contracts src/MessageSender src/TaskProcessor
dotnet add src/MessageSender reference src/Messaging.Contracts
dotnet add src/TaskProcessor reference src/Messaging.Contracts
dotnet add src/MessageSender package RabbitMQ.Client --version 7.2.2
dotnet add src/TaskProcessor package RabbitMQ.Client --version 7.2.2
```

Thấy: 3 project, build 0 lỗi. Giải thích: `Messaging.Contracts` là thư viện hợp đồng dùng chung (giống tệp `.proto` ở Bài 5), `MessageSender` là bên gửi (console), `TaskProcessor` là bên nhận tạo bằng mẫu `worker` (Worker Service: chạy nền lâu dài, không có cổng HTTP). Cả hai bên cùng tham chiếu hợp đồng và cùng dùng gói `RabbitMQ.Client` 7.2.2.

### Bước 3: hợp đồng dùng chung – một hằng số tên hàng đợi, một record thông điệp

![Hợp đồng dùng chung](anh/tq-buoc3-hopdong.png)

```csharp
public static class QueueNames { public const string TaskQueue = "demo.task.queue"; }
public sealed record TaskMessage(string TaskId, string TaskName, int Priority, DateTimeOffset CreatedAt);
```

Giải thích: hai bên không gọi nhau trực tiếp, điểm hẹn duy nhất là **tên hàng đợi** và **hình dạng thông điệp**. Gõ sai tên hàng đợi không báo lỗi gì (khai báo một tên lạ là tạo hàng đợi mới), nên tên được đặt thành hằng số để trình biên dịch bắt lỗi gõ sai.

### Bước 4: `MessageSender` – connection, channel, khai báo hàng đợi, publish

![Gửi 5 việc, Ready bằng 5](anh/tq-buoc4-sender.png)

```text
Da gui TASK-0005: Cham bai 5
Xong. Da dua 5 cong viec vao 'demo.task.queue' tai localhost. Khong cho ai xu ly!

rabbitmqctl list_queues name messages_ready messages_unacknowledged durable
demo.task.queue  5  0  true
```

Thấy: gửi 5 việc khi **chưa có bên nhận**, kích thước từng thông điệp được ghi trong log, tab Queues hiện `demo.task.queue` Ready = 5, Unacked = 0. Giải thích: connection là một đường dây TCP tới broker (đắt, mở một lần), channel là cuộc hội thoại trên đường dây đó (rẻ). `QueueDeclareAsync` là idempotent nên bên gửi hay bên nhận chạy trước đều được. Gửi qua default exchange `""` với `routingKey` = tên hàng đợi là gửi thẳng vào một hàng đợi. `Persistent = true` ghi thông điệp xuống đĩa. Gửi xong là thoát, không chờ ai xử lý: đây là "put không chặn", việc nằm chờ trong hàng đợi.

### Bước 5: Worker Service – Host quản lý vòng đời, connection là singleton

![Cấu hình Worker Service](anh/tq-buoc5-host.png)

Host khởi động `QueueWorker` qua `AddHostedService`, hủy `stoppingToken` khi dừng. Receiver dùng một connection do DI quản lý và một channel của riêng worker. Worker chạy nền, không mở cổng HTTP.

### Bước 6: nhận việc trong `BackgroundService`

![Hai worker chia 5 việc](anh/tq-buoc6-consumer.png)

`AsyncEventingBasicConsumer` đăng ký qua `BasicConsumeAsync`. RabbitMQ gọi `ReceivedAsync` khi có việc. Worker đọc JSON trực tiếp trong callback, xử lý xong mới xác nhận. `autoAck: false` giữ thông điệp ở Unacked cho đến lúc có xác nhận.


### Bước 7: ack, nack và prefetch

![ACK, NACK và giao lại](anh/tq-buoc7-ack-nack.png)

Worker đặt prefetch bằng 1. Khi đang làm một việc, worker phải xác nhận việc đó trước khi nhận thêm. Chạy hai worker với tên khác nhau để quan sát chúng chia việc.

- Thành công: `BasicAckAsync`, RabbitMQ bỏ thông điệp khỏi hàng đợi.
- Lỗi tạm: gửi `1 tam-thoi`. Lần nhận đầu worker gửi nack với `requeue: true`. Khi nhận lại có cờ `Redelivered`, worker xử lý và ack.
- JSON hỏng: gửi `hong`. Worker gửi nack với `requeue: false` để thông điệp hỏng không quay lại hàng đợi.

### Bước 8: cấu hình và vòng đời

![Cấu hình và chạy thử ưu tiên 3](anh/tq-buoc8-config.png)

Cấu hình mặc định trong `TaskProcessor/appsettings.json`. Có thể đặt `RabbitMQ__HostName` hoặc `RabbitMQ__VirtualHost` trong môi trường. Mỗi worker giữ một connection và một channel, có tự phục hồi sau khi đã kết nối thành công. Dừng bằng Ctrl+C để đóng channel và trả việc chưa xác nhận về hàng đợi.

Chạy từ thư mục `Bai6/TaskQueueDemo`.

```powershell
dotnet run --project src/MessageSender -- 5
dotnet run --project src/TaskProcessor                             # Cửa sổ W1
dotnet run --project src/TaskProcessor -- --Worker:Name=W2         # Cửa sổ W2
dotnet run --project src/MessageSender -- 1 tam-thoi
dotnet run --project src/MessageSender -- hong
dotnet run --project src/MessageSender -- 3 gap 3
```

Ở bài luyện tập, việc ưu tiên 3 dùng thời gian xử lý 1 giây. Khi dừng worker, log ghi số việc xong và số lần nack.


### Kết quả chạy TaskQueueDemo

Gửi 5 việc khi chưa có worker: `Ready=5`, `Unacked=0`. W1 và W2 chia nhau xử lý đủ năm việc. Ảnh Bước 6 ghi mã việc và tên worker. Sau đó gửi thêm một việc lỗi tạm, một thông điệp hỏng và ba việc ưu tiên 3. Log ghi 9 việc hoàn thành, một lần giao lại và một lần từ chối thông điệp hỏng. Hàng đợi cuối buổi có `Ready=0`, `Unacked=0`.

| Thao tác | Dự đoán | Kết quả chạy | Giải thích |
|---|---|---|---|
| Đổi sang `autoAck: true`, tắt worker giữa lúc làm | Broker bỏ việc ngay khi giao | Trước và sau khi tắt đều `Ready=0, Unacked=0`. Log có nhận việc nhưng chưa có dòng xong | Broker đã tự xác nhận trước khi worker hoàn tất |
| Bỏ lệnh `BasicAckAsync` trong bản thử, tắt worker sau khi làm | Việc còn Unacked đến lúc ngắt kết nối | `Ready=0, Unacked=1` đổi thành `Ready=1, Unacked=0` | Kết nối đóng thì RabbitMQ trả việc chưa xác nhận về hàng đợi |
| Đổi tên queue phía worker thành `demo.task.queue.sai` | Việc chờ ở queue cũ, worker nghe queue rỗng | Queue đúng `Ready=1`; queue sai `Ready=0`, có 1 consumer | Khai báo một tên mới tạo một hàng đợi riêng |
| Khai báo lại queue cũ với `durable: false` | Broker từ chối vì thuộc tính khác | `406 PRECONDITION_FAILED`; việc vẫn ở queue cũ, `Ready=1` | Khai báo lại cùng tên phải dùng các thuộc tính tương thích |

Bốn ca trên dùng bản sao tạm của worker trong một virtual host thử nghiệm.

## Phần 2 – EduSubmit xếp hàng chấm bài

### Bước 1–3. Solution, hợp đồng và API

![Solution và hợp đồng EduSubmit](anh/edu-buoc1-hopdong.png)

`AsyncQueueSubmissionSystem.slnx` chứa thư viện hợp đồng, Web API và chương trình chấm bài. `POST /api/submissions` kiểm tra MSSV, mã bài tập và `priority` (từ 1 đến 3). API cấp mã, gửi `GradingJobMessage` vào `edusubmit.grading.jobs`, đợi RabbitMQ xác nhận đã nhận thông điệp rồi trả `202 Accepted` với `Location` và `statusUrl`. Mỗi lần POST mở một connection và một channel cho lần gửi đó.

### Bước 4–6. Worker chấm điểm và GET trạng thái

`Grading.Worker` nghe cùng queue, prefetch 1, chấm mô phỏng 2 giây. Điểm dựa trên độ dài câu trả lời (mốc 12, 40 và 80 ký tự). Sau khi chấm, worker xác nhận và in `Da cham submission`. `GET /api/submissions/{id}` đọc trạng thái lưu trong bộ nhớ của API. Theo luồng một chiều của giáo trình, kết quả chấm chỉ xuất hiện ở log worker. GET vẫn trả `Processing` đến khi API dừng, lúc đó bộ nhớ trạng thái được xóa.

Chạy từ thư mục `Bai6/AsyncQueueSubmissionSystem`.

```powershell
dotnet build
dotnet run --project src/Submission.Api
# Một terminal riêng sau khi đã thử nộp khi worker tắt
dotnet run --project src/Grading.Worker
```

Gửi các ca từ `../requests.http`. Chạy ca có tên `submitDefault` trước khi hỏi trạng thái. API mặc định tại `http://localhost:5000`. Trang RabbitMQ Queues tại `http://localhost:15672/#/queues`. Mỗi terminal có thể đặt `WORKER_NAME` và `GRADING_DELAY_SECONDS` riêng.

### Bước 7. Chạy thử và phá thử

Ảnh CD1, CD2, PT1, PT2 được chụp lại ngày 20/12/2026 trên commit `c36a38a`: toàn màn hình Windows, gồm ba cửa sổ PowerShell (API, worker, gửi bài) và trang Queues của RabbitMQ. Các ảnh còn lại chụp ngày 18/12/2026. Ảnh solution EduSubmit, PT3b và PT4b là ảnh toàn màn hình của một lần chạy riêng trong Ubuntu WSL. Mã `0188728` trong ảnh ngày 18/12 là commit thêm ảnh, sau đó được gộp vào `b535e27`; phần code không đổi. Các mã bài bắt đầu lại từ 1001 mỗi lần khởi động API. Kết quả trạng thái hàng đợi đọc bằng `rabbitmqctl list_queues`.

| Ca chạy đúng | Thao tác | Kết quả | Ảnh |
|---|---|---|---|
| CD1 | Để worker tắt, nộp 4 bài 1001–1004 (bài 1004 có `priority=3`) | Cả 4 lượt trả 202 (49–144 ms). `Ready=4, Unacked=0`. GET bài 1001 trả 200/Processing | ![CD1, nhận 4 bài khi worker tắt](anh/CD1.png) |
| CD2 | Bật worker và đợi chấm 4 bài | Worker chấm đủ 1001–1004, mỗi bài 2 giây, bài 1004 in `priority=3`. Hàng đợi về `Ready=0, Unacked=0` | ![CD2, worker chấm 4 bài](anh/CD2.png) |

| Ca | Thao tác | Dự đoán | Kết quả và giải thích | Ảnh |
|---|---|---|---|---|
| PT1 | Để worker chạy, POST thiếu `answerText` | HTTP 202, worker báo lỗi, giữ 1 việc Unacked | HTTP 202, bài #1007. Worker báo thiếu `AnswerText` và giữ việc chưa ack. `Ready=0, Unacked=1` | ![PT1, thiếu AnswerText và giữ một việc Unacked](anh/PT1.png) |
| PT2 | Tắt worker, chạy `rabbitmqctl stop_app`, POST một bài, rồi `rabbitmqctl start_app` | HTTP 500 vì broker không nhận thông điệp | HTTP 500 với `BrokerUnreachableException`, API ghi lỗi kết nối. Trang quản trị báo `could not connect to server`, số Ready/Unacked trên trang là số cũ trước khi tắt. Broker hoạt động lại sau `start_app` | ![PT2, broker tắt và API trả 500](anh/PT2.png) |
| PT3 | Tăng `GRADING_DELAY_SECONDS` cho W1 (3600 giây ở ảnh PT3a), nộp bài, tắt W1 khi đang chấm, rồi bật W2 | `Unacked=1` về `Ready=1`, W2 nhận lại và chấm | #1005 có `Ready=0, Unacked=1` khi W1 giữ. Khi W1 tắt thì `Ready=1, Unacked=0`. W2 in `GIAO LAI`, chấm xong đưa hai số về 0 | ![PT3a, W1 đang chấm](anh/PT3a.png)<br>![PT3b, W2 nhận lại bài](anh/PT3b.png) |
| PT4 | Tắt worker, nộp 3 bài rồi bật lại | API nhận cả 3 bài, hàng đợi từ Ready 3 về 0 khi worker chấm | #1006–#1008 đều trả 202 (50–75 ms) trong ảnh PT4a, `Ready=3, Unacked=0`. Worker chấm đủ 3 bài và `Ready=0, Unacked=0` | ![PT4a, 3 bài chờ trong queue](anh/PT4a.png)<br>![PT4b, worker xử lý hết hàng đợi](anh/PT4b.png) |

JSON hỏng và `priority=9` trả 400 trước khi gửi vào queue. GET mã 999999 trả 404. PT1 chạy sau cùng. Việc thiếu `AnswerText` được giữ lại có chủ đích để quan sát lỗi theo đề bài. Do prefetch bằng 1, worker đang giữ việc lỗi sẽ không nhận thêm việc.

### Bước 8. Trả lời ba câu hỏi và bài nâng cao

1. **Máy khách phải chờ bao lâu?** Với cuộc gọi gRPC đồng bộ ở Bài 5, máy khách chờ khoảng thời gian chấm 2 giây cộng thêm thời gian gọi. Ở Bài 6, lượt POST hợp lệ trong ảnh CD1 và PT4a trả 202 trong khoảng 49–144 ms. API chờ xác nhận gửi từ RabbitMQ. Hai giây chấm vẫn diễn ra ở tiến trình nền.
2. **Worker tắt trong lúc sinh viên nộp bài thì sao?** Nếu RabbitMQ vẫn hoạt động, API có thể chấp nhận bài và broker giữ thông điệp bền trên queue bền. Khi worker khởi động lại, RabbitMQ giao những việc có trạng thái Ready. Nếu RabbitMQ tắt, ca PT2 cho thấy API không thể nhận bài và trả 500.
3. **Ba worker chấm mười bài thế nào?** Mỗi lần giao, broker chọn một consumer. Prefetch 1 giúp từng worker chỉ giữ một bài chưa xác nhận. Nếu worker chết trước khi ack, bài có thể được giao lại. Tác vụ có tác dụng phụ trong hệ thống thật cần chống xử lý trùng theo mã bài.

Luồng xử lý gồm năm bước.

1. Máy khách POST bài nộp vào `Submission.Api`.
2. API cấp mã, tạo thông điệp JSON và publish qua default exchange với routing key bằng tên queue.
3. RabbitMQ nhận việc, API trả 202 kèm URL trạng thái.
4. RabbitMQ chuyển một việc từ Ready sang Unacked khi giao cho `Grading.Worker`.
5. Worker chấm rồi ack. RabbitMQ bỏ việc khỏi hàng đợi.

**BT2.** Ba worker chấm 10 bài trong 8,27 giây tính từ lúc bắt đầu khởi động worker đầu tiên. Mỗi mã xuất hiện đúng một lần trong log chấm.

| Worker | Mã bài chấm | Số lượng |
|---|---|---:|
| W1 | 1009, 1012, 1015, 1018 | 4 |
| W2 | 1010, 1013, 1016 | 3 |
| W3 | 1011, 1014, 1017 | 3 |

**BT3.** Ca PT3 kiểm tra việc RabbitMQ giao lại bài khi worker đang chấm bị tắt trước khi ack.

**BT4.** Nếu một `Notification.Worker` cùng nghe queue chấm, nó sẽ cạnh tranh nhận thông điệp với `Grading.Worker`. Bài do worker thông báo nhận và ack sẽ rời queue, nên worker chấm không còn nhận được bài đó. Giữ queue chấm riêng. Sau khi chấm, phát sự kiện `SubmissionGraded` qua exchange `fanout`, rồi nối mỗi dịch vụ quan tâm với một queue riêng.

**Tài liệu kỹ thuật.** [RabbitMQ .NET Client API Guide](https://www.rabbitmq.com/client-libraries/dotnet-api-guide).
