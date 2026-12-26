# EduSubmit - Async Queue Submission System

Demo nộp bài qua ASP.NET Core API, RabbitMQ và các grading worker.

## Chạy thử

Từ thư mục `AsyncQueueSubmissionSystem`, khởi động RabbitMQ nếu container chưa chạy:

```powershell
docker run -d --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

Vì queue hiện có thể đã được khai báo mà chưa bật priority, hãy dừng API và tất cả worker cũ, rồi xóa queue một lần trước khi chạy phiên bản này. Lệnh xóa bỏ các message đang chờ:

```powershell
docker exec edusubmit-rabbitmq rabbitmqctl delete_queue edusubmit.grading.jobs
```

Build solution một lần:

```powershell
dotnet build .\AsyncQueueSubmissionSystem.slnx
```

Mở các terminal riêng từ thư mục solution và chạy API cùng workers:

```powershell
dotnet run --no-build --project .\src\Submission.Api
```

```powershell
$env:WORKER_NAME="W1"; dotnet run --no-build --project .\src\Grading.Worker
```

Trong terminal thứ ba:

```powershell
$env:WORKER_NAME="W2"; dotnet run --no-build --project .\src\Grading.Worker
```

Trong terminal thứ tư:

```powershell
$env:WORKER_NAME="W3"; dotnet run --no-build --project .\src\Grading.Worker
```

Notification worker dùng chung queue để minh họa competing consumers:

```powershell
$env:WORKER_NAME="N1"; dotnet run --no-build --project .\src\Notification.Worker
```

Gửi request bằng `requests.http`; cả 9 request đều có chỉ thị `@name` để REST Client nhận diện riêng. RabbitMQ Management UI mặc định ở `http://localhost:15672` (`guest` / `guest`).

## Luồng xử lý và trạng thái queue

### Vì sao API trả `202 Accepted`?

`202 Accepted` nghĩa là API đã nhận request để xử lý bất đồng bộ; không có nghĩa bài đã được chấm xong. Response chứa `submissionId`, trạng thái ban đầu `Processing` và `statusUrl`. API chỉ ghi trạng thái ban đầu vào `SubmissionStore`, rồi gọi `BasicPublishAsync` để gửi việc sang RabbitMQ.

Publisher hiện không bật publisher confirms. Vì vậy API không đợi broker xác nhận publish trước khi trả `202`; đặc biệt khi RabbitMQ đang pause, `202` không chứng minh broker đã nhận message. Muốn xác nhận broker đã nhận publish cần bật publisher confirms.

### Luồng 5 bước

```mermaid
flowchart TD
    Client["1. Client gửi POST /api/submissions"]
    API["2. API validate request, cấp submissionId, ghi Processing"]
    Publish["3. API publish GradingJobMessage"]
    Response["4. API trả 202 Accepted cùng submissionId và statusUrl"]
    Queue["RabbitMQ queue: edusubmit.grading.jobs"]
    Worker["5. Grading.Worker nhận message, chấm bài"]
    Ack["Worker gửi BasicAck"]

    Client --> API --> Publish
    Publish --> Response
    Publish --> Queue --> Worker --> Ack
```

Worker có thể nhận message ngay sau khi API publish; `202` chỉ cho biết request được nhận để xử lý, không đồng bộ hóa thời điểm chấm xong.

### Phân biệt `Ready` và `Unacked`

| Trạng thái | Ý nghĩa | Điều gì xảy ra tiếp theo |
| --- | --- | --- |
| `Ready` | Message còn trong queue, chưa được giao cho consumer. | Chờ một worker nhận message. |
| `Unacked` | Message đã giao cho worker nhưng chưa được xác nhận bằng ACK/NACK. | Khi worker ACK, message được bỏ khỏi queue; nếu channel đóng trước ACK, RabbitMQ đưa message về `Ready` để giao lại. |

Worker dùng `autoAck: false` và `prefetchCount = 1`, nên mỗi worker chỉ có tối đa một message đang `Unacked`. Xem số lượng bằng:

```powershell
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged consumers
```

Đây là trạng thái của message trong RabbitMQ, không phải trạng thái lưu trong `SubmissionStore`. Hiện API chỉ lưu `Processing` trong bộ nhớ và worker không cập nhật lại store; vì vậy GET có thể vẫn trả `Processing` ngay cả sau khi worker đã ACK message.

## Bài tập

### BT1 - Priority

`Priority` mặc định là `1` để tương thích request cũ. API kiểm tra `studentId` và `answerText` không rỗng; request thiếu một trong hai trả `400` trước khi publish. API chỉ nhận priority `1`–`3`; giá trị ngoài phạm vi trả `400`. Publisher đặt AMQP message priority, queue khai báo `x-max-priority = 3`, và Grading.Worker in priority khi nhận việc.

Trong `requests.http`, priority `3` là ca hợp lệ và priority `9` là ca kiểm tra lỗi `400`. Để quan sát thứ tự ưu tiên, dừng worker, gửi một bài priority `1` trước rồi gửi bài priority `3`, sau đó bật worker. Priority chỉ sắp xếp message còn `Ready`, không thay đổi message đã được giao cho worker.

### BT2 - Ba grading worker

Chạy W1, W2 và W3 đồng thời, sau đó gửi 10 request hợp lệ. `prefetchCount = 1` giúp RabbitMQ phân phối message cho consumer đang rảnh. Dùng log `Da cham submission #...` để điền ID thực tế; thứ tự/phân phối có thể đổi tùy thời điểm bật worker.

| Worker | Submission ID theo log | Số bài |
| --- | --- | --- |
| W1 | 1014, 1018 | 2 |
| W2 | 1002, 1005, 1008, 1011 | 4 |
| W3 | 1003, 1006, 1009, 1012 | 4 |
| Tổng | Các ID không trùng nhau | 10 |

Đây là kết quả từ ảnh log đính kèm; thứ tự bật worker và thời điểm gửi có thể làm thay đổi phân phối khi chạy lại.

### BT3 - Worker dừng trước ACK

Đặt `GRADING_DELAY_SECONDS=15` trước khi chạy worker, gửi một bài, rồi dừng worker bằng `Ctrl+C` sau khi log `Nhan #...` xuất hiện nhưng trước khi log `Da cham`. Khi worker dừng, RabbitMQ đưa delivery chưa ACK về `Ready`. Bật lại worker và xác nhận log có `GIAO LAI` (`ea.Redelivered = true`). Có thể theo dõi bằng:

```powershell
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged consumers
```

### BT4 - Notification worker nghe cùng queue

Chạy Grading.Worker và Notification.Worker cùng nghe `edusubmit.grading.jobs`, rồi gửi nhiều bài. Hai consumer **không cùng nhận mỗi message**: RabbitMQ phân phối mỗi message cho một consumer; nếu Notification.Worker nhận và ACK, Grading.Worker sẽ không chấm bài đó. Đây là competing consumers, không phải broadcast.

Kết quả chạy minh họa: Notification.Worker ghi nhật ký các submission `1013`, `1014`, `1015`, trong khi W2 chấm `1012`. Notification.Worker ACK message mà không chấm bài, nên RabbitMQ bỏ các message đó khỏi queue. GET vẫn trả `Processing`: ngoài việc notification không cập nhật trạng thái, implementation hiện tại cũng không có bước để Grading.Worker cập nhật `SubmissionStore` sau khi chấm. Một queue với nhiều consumer là chia việc, không phải broadcast.

Để cả hai dịch vụ nhận bản sao, đề xuất Grading.Worker publish sự kiện `SubmissionGraded` lên một `fanout` exchange, rồi bind queue nhật ký và queue thông báo riêng. Mỗi dịch vụ đọc queue của mình; RabbitMQ sao chép sự kiện đến cả hai queue.

## Phá thử

Request hợp lệ dùng làm đối chứng:

![POST hợp lệ trả 202 Accepted](../anh/request-success-202.png)

| Mã | Thao tác | Dự đoán | Kết quả thực tế | Giải thích | Ảnh |
| --- | --- | --- | --- | --- | --- |
| PT1 | POST thiếu `answerText` | API từ chối dữ liệu thiếu trước khi publish. | `400 Bad Request`; response báo `studentId va answerText la bat buoc`. | API kiểm tra dữ liệu trước khi tạo job. | ![PT1 - POST thiếu answerText](../anh/PT1.png) |
| PT2 | POST JSON hỏng (`{ abc`) | API trả `400`; không có message mới trong queue. | `400 Bad Request`; JSON parser báo lỗi cú pháp. | Minimal API không parse được request body. | ![PT2 - JSON hỏng](../anh/PT2.png) |
| PT3 | Dừng RabbitMQ rồi POST hợp lệ | API không thể publish; request thất bại. | `500 Internal Server Error`, `BrokerUnreachableException`. | Broker không truy cập được tại `127.0.0.1:5672`. | ![PT3 - RabbitMQ đã dừng](../anh/PT3.png) |
| PT4 | `docker pause` RabbitMQ rồi POST hợp lệ | Request có thể chờ broker hồi phục. | REST Client nhận `202 Accepted` (`submissionId: 1009`). | Publisher không bật publisher confirms nên API không đợi broker xác nhận message. | ![PT4 - POST trả 202](../anh/PT4.png) |

## Ảnh minh chứng nộp bài

### CD1 - Build và các project đang chạy

![CD1 - build, API và ba worker đang chạy](../anh/CD1.png)

Ảnh chi tiết từng terminal:

![CD1 - Docker và build](../anh/CD1-01-Docker-Build.png)

![CD1 - Submission API](../anh/CD1-02-API.png)

![CD1 - Grading.Worker W1](../anh/CD1-03-W1.png)

![CD1 - Grading.Worker W2](../anh/CD1-04-W2.png)

![CD1 - Grading.Worker W3](../anh/CD1-05-W3.png)

### CD2 - RabbitMQ Ready/Unacked

![CD2 - RabbitMQ queue](../anh/CD2.png)

### Build và API

Build solution thành công:

![Build solution thành công](../anh/build-success.png)

API chạy tại `http://localhost:5000`:

![Submission API đang chạy](../anh/api-running.png)

### RabbitMQ và ba worker

Queue `edusubmit.grading.jobs` trên RabbitMQ:

![RabbitMQ queue](../anh/rabbitmq-queues.png)

Log W1:

![Grading worker W1](../anh/worker-w1.png)

Log W2:

![Grading worker W2](../anh/worker-w2.png)

Log W3:

![Grading worker W3](../anh/worker-w3.png)


### Ảnh quá trình tạo TaskQueueDemo

Khởi động RabbitMQ:

![Docker tải và chạy RabbitMQ](../anh/docker-rabbitmq-start.png)

Tạo solution và project:

![Tạo solution TaskQueueDemo](../anh/taskqueue-project-scaffold.png)

Thêm project vào solution và thêm project reference:

![Thêm project vào solution](../anh/taskqueue-add-projects.png)

Thêm RabbitMQ.Client cho sender và worker:

![Thêm RabbitMQ.Client](../anh/taskqueue-add-rabbitmq.png)

Kiểm tra message trong queue:

![Queue TaskQueueDemo](../anh/taskqueue-queue-state.png)

Worker nhận và ACK message:

![TaskProcessor xử lý message](../anh/taskprocessor-consumes.png)

Các lệnh gửi message:

![MessageSender với nhiều trường hợp](../anh/messagesender-cases.png)

Chạy worker thứ hai:

![TaskProcessor worker thứ hai](../anh/taskprocessor-second-worker.png)

### Ảnh quá trình tạo EduSubmit

Khởi tạo solution và các project:

![Tạo solution EduSubmit](../anh/edusubmit-scaffold.png)

Worker grading nhận và xử lý bài:

![Log Grading.Worker ban đầu](../anh/edusubmit-worker-initial.png)

