# Bài 6 — RabbitMQ, Worker Service và EduSubmit

Thực hành Phần 2 (TaskQueueDemo) và Phần 3 (EduSubmit) trên .NET 8 với RabbitMQ.Client 7.2.2. Tất cả file của bài nằm trong thư mục cá nhân này.

## 1. Chuẩn bị và build

Khởi động RabbitMQ bằng Docker:

```powershell
docker run -d --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

Hoặc dùng dịch vụ RabbitMQ cài trên Windows. Management UI: `http://localhost:15672`, đăng nhập local `guest` / `guest`; AMQP dùng cổng `5672`. Không mở tài khoản guest ra Internet.

Từ thư mục này:

```powershell
dotnet restore TaskQueueDemo.sln
dotnet build TaskQueueDemo.sln
```

RabbitMQ host/user/password/port đọc từ `appsettings.json`, biến môi trường hoặc tham số cấu hình. Ví dụ: `RabbitMQ__HostName`, `RabbitMQ__Port`, `RabbitMQ__UserName`, `RabbitMQ__Password`.

## 2. Phần 2 — TaskQueueDemo (8 bước)

Solution gồm `Messaging.Contracts`, `MessageSender` và `TaskProcessor`.

1. **Khởi động và kiểm tra broker.** Xác nhận RabbitMQ đang chạy; mở management UI và dùng các cổng 5672/15672.
2. **Tạo solution và project.** Ba project dùng .NET 8; producer và consumer dùng RabbitMQ.Client 7.2.2.
3. **Tạo hợp đồng message.** Queue `demo.task.queue`; `TaskMessage` gồm `TaskId`, `TaskName`, `Priority` (1–3) và `CreatedAt`.
4. **Publish message bền vững.** Dừng worker, chạy `dotnet run --project src/MessageSender -- 5`. Producer khai báo queue durable, serialize JSON UTF-8, đặt `ContentType=application/json`, `MessageId`, `Persistent=true`, publish qua default exchange (`""`) với routing key là tên queue. Kết quả quan sát: `Ready=5`, `Unacked=0`.
5. **Tạo Worker Host.** `TaskProcessor` đăng ký một RabbitMQ connection singleton, bật automatic recovery và giữ channel riêng cho worker.
6. **Consume với ACK thủ công.** Worker dùng `AsyncEventingBasicConsumer`, `ReceivedAsync`, `autoAck=false`, `BasicQos` và `PrefetchCount=1`.
7. **ACK/NACK đúng thời điểm.** Xử lý xong thì ACK; lỗi tạm thời thì NACK `requeue=true` một lần rồi xử lý ở lần giao lại; JSON/hợp đồng sai thì NACK `requeue=false`.
8. **Cấu hình, shutdown và giao lại.** Cấu hình dùng appsettings/environment/CLI. Ctrl+C dừng graceful; nếu tiến trình chết trước ACK, broker đưa delivery về Ready để worker khác xử lý. `PrefetchCount=1` giới hạn mỗi worker có tối đa một delivery chưa ACK. Giao hàng là at-least-once, nên ứng dụng thật cần idempotency và giới hạn retry/DLQ.

Chạy producer và consumer:

```powershell
dotnet run --project src/MessageSender -- 5
dotnet run --project src/TaskProcessor
```

Các tình huống bổ sung:

```powershell
dotnet run --project src/MessageSender -- 3 "bai uu tien" 3
dotnet run --project src/MessageSender -- 1 tam-thoi
dotnet run --project src/MessageSender -- hong
```

`Priority` hiện được gửi và log, chưa cấu hình RabbitMQ priority queue nên không thay đổi thứ tự trong broker.

## 3. Câu hỏi và bài tập Phần 2

### Câu 1 — Vì sao POST trả 202 Accepted, không phải 200 OK?

API chỉ xác nhận đã kiểm tra đầu vào và đưa job vào queue; tại thời điểm trả lời, worker chưa chấm xong và chưa có kết quả cuối. `202 Accepted` diễn đạt chính xác việc xử lý bất đồng bộ đã được chấp nhận nhưng còn đang tiếp diễn. `200 OK` thường ngụ ý request đã được xử lý hoàn tất ngay trong request. Response trả `submissionId`, trạng thái `Processing` và URL để kiểm tra trạng thái; worker xử lý nền sau đó.

### Câu 2 — Ý nghĩa Ready và Unacked

- **Ready:** message đang chờ trong queue, chưa được giao cho consumer.
- **Unacked:** broker đã giao message cho consumer nhưng chưa nhận ACK/NACK.
- Khi publish 5 job và chưa chạy worker: `Ready=5`, `Unacked=0`.
- Khi worker đang xử lý một job với prefetch 1: job đó nằm ở `Unacked`; các job còn lại nằm ở `Ready`.
- ACK làm broker xóa message đã xử lý. Nếu consumer/channel mất trước ACK, broker đưa message chưa xác nhận về Ready để giao lại.

### Câu 3 — Ba worker cùng đọc một queue và Notification.Worker

Nhiều worker cùng subscribe một queue là **competing consumers**: broker chia mỗi message cho một consumer phù hợp, không broadcast cùng message tới mọi worker. Thí nghiệm 10 bài: G1 chấm 3, G2 chấm 4, G3 chấm 3; mỗi ID chỉ xuất hiện ở một worker.

| # | SubmissionId | Worker | Priority | Kết quả |
|---:|---|---|---:|---|
| 1 | `ad82866e6ca24fd5a514a4388d4ab168` | G2 | 1 | 4/10, ACK |
| 2 | `d95a99e848904c8c8adf21d220827312` | G1 | 2 | 4/10, ACK |
| 3 | `f47c16613a7947ce86b3e42b78947ee7` | G3 | 3 | 4/10, ACK |
| 4 | `8d1de4aff7444bcab598d0e175063bd6` | G2 | 1 | 4/10, ACK |
| 5 | `40b01bf0199d4af1932df09b2b65c862` | G1 | 2 | 4/10, ACK |
| 6 | `aae778cee74545c4b4664837bf575380` | G3 | 3 | 4/10, ACK |
| 7 | `7f111ca539cd467f9968fba06a5b0fca` | G2 | 1 | 4/10, ACK |
| 8 | `8b97e1b56f0c4042aa93adf3ca351354` | G1 | 2 | 4/10, ACK |
| 9 | `48f46665cc1b4352916a762ec7e5d6bf` | G3 | 3 | 4/10, ACK |
| 10 | `cc02856d6cfd45c880ecea103b96562a` | G2 | 1 | 4/10, ACK |

Kết quả chia việc phụ thuộc thời điểm và tải, không bảo đảm chia đều. Nếu `Notification.Worker` cần nhận **mọi** sự kiện chứ không chỉ chia sẻ việc với worker khác, không cho nó dùng chung queue competing-consumer. Dùng fanout exchange và một queue riêng cho mỗi subscriber/worker; như vậy mỗi queue nhận một bản sao sự kiện.

### BT1 — Priority (bắt buộc)

Request/job có `Priority`, mặc định là 1. API chỉ chấp nhận 1–3, giá trị khác trả 400; worker log priority khi chấm. Priority là metadata cho bài này, chưa phải ưu tiên xếp hàng ở RabbitMQ.

### BT3 — Worker dừng trước ACK

Đã gửi một job khi worker đang xử lý, quan sát `Ready=0`, `Unacked=1`; sau khi dừng cưỡng bức worker trước ACK, broker chuyển job về `Ready=1`, `Unacked=0`. Khởi động worker lại, cùng `SubmissionId` được log với cờ giao lại và được ACK; queue trở về `Ready=0`, `Unacked=0`. Ảnh CD1/CD2 bên dưới ghi lại trạng thái runtime ổn định sau kiểm thử, không phải thời điểm `Unacked=1`.

### BT4 — Muốn mọi subscriber nhận cùng một notification

Một queue dùng chung phân phối message cho một consumer tại một thời điểm. Để `Notification.Worker` và các subscriber độc lập đều nhận một bản sao, publish vào fanout exchange và tạo/bind một queue riêng cho từng subscriber.

## 4. Phần 3 — EduSubmit

- `EduSubmit.Contracts`: hợp đồng request, trạng thái, grading job và queue `edusubmit.grading.jobs`.
- `Submission.Api`: POST `/submissions` kiểm tra `answerText`/priority, publish persistent job rồi trả `202 Accepted` cùng ID và status URL. RabbitMQ không khả dụng thì trả 503, không báo thành công giả. GET `/submissions/{id}` trả trạng thái.
- `Grading.Worker`: competing consumer, mô phỏng chấm trong hai giây, log worker/ID/priority/điểm rồi ACK.

Chạy API và ba worker ở các terminal riêng:

```powershell
$env:ASPNETCORE_URLS = "http://localhost:5080"
dotnet run --project src/Submission.Api
dotnet run --project src/Grading.Worker -- --Worker:Name=G1
dotnet run --project src/Grading.Worker -- --Worker:Name=G2
dotnet run --project src/Grading.Worker -- --Worker:Name=G3
```

Status hiện là `Processing` trong bộ nhớ của API; bài này chưa có callback lưu điểm từ worker về API. Status mất khi API restart. Queue và grading job vẫn được RabbitMQ xử lý độc lập.

Chín request mẫu, gồm valid POST, priority, status, 404, thiếu `answerText`, JSON sai và broker unavailable, nằm trong [`requests.http`](./requests.http).

## 5. Bảng phá thử có minh chứng

| Mã | Phá thử | Kết quả thực tế | Ảnh |
|---|---|---|---|
| PT1 | POST không có `answerText` | HTTP 400; không publish message | ![PT1: thiếu answerText, HTTP 400](anh/PT1.png) |
| PT2 | POST `priority=4` | HTTP 400; yêu cầu priority 1–3 | ![PT2: priority không hợp lệ, HTTP 400](anh/PT2.png) |
| PT3 | POST JSON sai cú pháp | HTTP 400; không publish message | ![PT3: malformed JSON, HTTP 400](anh/PT3.png) |
| PT4 | API chạy với RabbitMQ port không khả dụng | HTTP 503; không trả 202 | ![PT4: RabbitMQ unavailable, HTTP 503](anh/PT4.png) |

PT1–PT3 kiểm tra trên API thật. PT4 dùng API riêng với `$env:RabbitMQ__Port=5673` để không dừng broker đang phục vụ; cách chạy nằm ở phần kiểm thử phía dưới.

## 6. Ảnh chạy được

| Mã | Nội dung |
|---|---|
| CD1 | Chi tiết queue grading cho thấy 3 consumers, `Ready=0`, `Unacked=0`; xem [`Bai6/anh/CD1.png`](Bai6/anh/CD1.png). |
| CD2 | RabbitMQ Management — Queues cho thấy `demo.task.queue` có `Ready=5`, `Unacked=0` và grading queue đã rỗng; xem [`Bai6/anh/CD2.png`](Bai6/anh/CD2.png). |

## 7. Kiểm tra phá thử PT1–PT4

Chạy API bình thường cho PT1–PT3. Với PT4, dùng một terminal riêng:

```powershell
$env:ASPNETCORE_URLS = "http://localhost:5080"
$env:RabbitMQ__Port = "5673"
dotnet run --project src/Submission.Api
```

Port 5673 không có broker; gửi request hợp lệ ở PT4 trong `requests.http`, API phải trả 503. Không cần dừng broker dùng chung.
