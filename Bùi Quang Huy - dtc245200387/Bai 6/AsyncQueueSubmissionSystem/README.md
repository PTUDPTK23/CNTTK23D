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

Gửi request bằng `requests.http`. RabbitMQ Management UI mặc định ở `http://localhost:15672` (`guest` / `guest`).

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

Kết quả chạy minh họa: Notification.Worker ghi nhật ký các submission `1013`, `1014`, `1015`, trong khi W2 chấm `1012`. Các GET cho `1013`–`1015` vẫn trả `Processing`, vì consumer notification đã ACK message mà không chấm bài. Một queue với nhiều consumer là chia việc, không phải broadcast.

Để cả hai dịch vụ nhận bản sao, đề xuất Grading.Worker publish sự kiện `SubmissionGraded` lên một `fanout` exchange, rồi bind queue nhật ký và queue thông báo riêng. Mỗi dịch vụ đọc queue của mình; RabbitMQ sao chép sự kiện đến cả hai queue.

## Phá thử

| Thao tác | Dự đoán | Kết quả thật (theo ảnh) | Giải thích |
| --- | --- | --- | --- |
| POST thiếu `answerText` | API từ chối dữ liệu thiếu trước khi publish. | `400`, không vào hàng đợi. | API kiểm tra `studentId` và `answerText` trước khi tạo job. |
| POST JSON hỏng (`{ abc`) | API trả `400`; không có message mới trong queue. | `400`, không vào hàng đợi. | Minimal API không parse được request body. |
| Dừng RabbitMQ rồi POST | API không thể publish; request thất bại. | `500 BrokerUnreachableException`. | Broker không truy cập được. |
| `docker pause` RabbitMQ rồi POST | Publish có thể chờ đến khi kết nối hồi phục hoặc request bị hủy. | Treo, hết thời gian chờ sau khoảng 40 giây. | Luồng publish chưa có timeout riêng. |
| Cho `Notification.Worker` nghe cùng queue | Các consumer cùng queue chia nhau message. | Worker lấy 3/4 bài; 3 bài còn `Processing`. | Queue phân phối message cho consumer, không broadcast. |
| Đổi tên queue ở worker | Worker không nhận được message từ queue API đang publish. | Worker chờ; Management UI có 2 queue. | Tên queue khác nhau tạo/đọc các queue khác nhau. |

## Ảnh minh chứng nộp bài

### Build và API

Build solution thành công:

![Build solution thành công](../Ảnh/build-success.png)

API chạy tại `http://localhost:5000`:

![Submission API đang chạy](../Ảnh/api-running.png)

### RabbitMQ và ba worker

Queue `edusubmit.grading.jobs` trên RabbitMQ:

![RabbitMQ queue](../Ảnh/rabbitmq-queues.png)

Log W1:

![Grading worker W1](../Ảnh/worker-w1.png)

Log W2:

![Grading worker W2](../Ảnh/worker-w2.png)

Log W3:

![Grading worker W3](../Ảnh/worker-w3.png)

### Ảnh cần bổ sung khi chạy lại

- **requests.http:** chụp REST Client cho POST `202`, GET status `200`, mã không tồn tại `404`, thiếu `answerText` `400` và JSON hỏng `400`.
- **BT3:** chụp `Ready/Unacked` trước khi dừng worker, sau đó log `GIAO LAI` khi worker chạy lại.
- **Git/PR:** chụp danh sách commit và trang PR sau khi tạo.

### Ảnh quá trình tạo TaskQueueDemo

Khởi động RabbitMQ:

![Docker tải và chạy RabbitMQ](../Ảnh/docker-rabbitmq-start.png)

Tạo solution và project:

![Tạo solution TaskQueueDemo](../Ảnh/taskqueue-project-scaffold.png)

Thêm project vào solution và thêm project reference:

![Thêm project vào solution](../Ảnh/taskqueue-add-projects.png)

Thêm RabbitMQ.Client cho sender và worker:

![Thêm RabbitMQ.Client](../Ảnh/taskqueue-add-rabbitmq.png)

Kiểm tra message trong queue:

![Queue TaskQueueDemo](../Ảnh/taskqueue-queue-state.png)

Worker nhận và ACK message:

![TaskProcessor xử lý message](../Ảnh/taskprocessor-consumes.png)

Các lệnh gửi message:

![MessageSender với nhiều trường hợp](../Ảnh/messagesender-cases.png)

Chạy worker thứ hai:

![TaskProcessor worker thứ hai](../Ảnh/taskprocessor-second-worker.png)

### Ảnh quá trình tạo EduSubmit

Khởi tạo solution và các project:

![Tạo solution EduSubmit](../Ảnh/edusubmit-scaffold.png)

Worker grading nhận và xử lý bài:

![Log Grading.Worker ban đầu](../Ảnh/edusubmit-worker-initial.png)

