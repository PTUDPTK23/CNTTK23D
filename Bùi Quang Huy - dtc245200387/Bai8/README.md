# Bài 8 – Bùi Quang Huy - DTC245200387

## Phá thử

| Ca | Thao tác | Dự đoán | Kết quả thấy | Ảnh | Giải thích |
|---|---|---|---|---|---|
| PT1 | OpsDemo lose-reply: POST không khóa, rồi có Idempotency-Key | Không khóa sẽ tạo 2 task cho cùng 1 job; có khóa chỉ tạo 1 task và trả về kết quả cũ | Không khóa: job `38701` có `2` task (`taskNo` 1, 2). Có khóa: job `38702` có `1` task (`taskNo` 3, `replay: true`) | ![](anh/PT1a.png) ![](anh/PT1b.png) | Lỗi bỏ sót khi gửi: `BackendWorker` đã xử lý tạo task rồi mới giả lập trả `500`. `WebApi` tự thử lại cả `POST`. Khi không có khóa, Backend không nhận ra yêu cầu bị gửi lại nên tạo thêm task #2 cho job `38701`. Khi gửi kèm `Idempotency-Key: dtc245200387-bai-01`, Backend phát hiện trùng khóa nên không tạo task mới mà trả lại kết quả của task #3 (`replay: true`). |
| PT2 | Dừng grading-worker, nộp 3 bài (--no-deps), rồi start lại | API vẫn trả 202, job nằm chờ trong hàng đợi (`Ready` tăng, `Consumers` = 0); khi bật lại worker sẽ chấm lần lượt các bài tồn | API trả `202` (`Processing`); `Ready` `4`, `Consumers` `0` (trên hàng đợi `edusubmit.grading.jobs`); chấm lại các bài `38703, 38704, 38705, 38706` (`score=8`) | ![](anh/PT2a.png) ![](anh/PT2b.png) | Đây là lỗi một phần: `Submission.Api`, `Notification.Api` và `RabbitMQ` vẫn chạy bình thường. Các bài nộp vẫn được đẩy vào hàng đợi bền `edusubmit.grading.jobs` nên không bị mất; khi khởi động lại `grading-worker`, worker lấy lần lượt từng job từ `38703` đến `38706` để chấm theo đúng thứ tự. |
| PT3 | Dừng rabbitmq: gửi ca 9 và ca 1; start lại, nộp bài mới | Ca 9 lỗi 500 vì mất RabbitMQ, ca 1 (`/health`) vẫn trả 200; bật lại RabbitMQ thì bài mới được chấm bình thường | Ca 9: `500 Internal Server Error`; ca 1: `200 Healthy`; bài lúc tắt: lỗi `500`, không vào được hàng đợi; bài mới: `submission 38710` nộp `Processing` và chấm xong sau 2s (`score=8`) | ![](anh/PT3a.png) ![](anh/PT3b.png) | RabbitMQ là thành phần phụ thuộc chung. Endpoint `/health` chỉ kiểm tra tiến trình web còn phản hồi nên ca 1 vẫn trả `200 Healthy`, trong khi ca 9 phải mở kết nối tới RabbitMQ nên trả `500` và bài không vào được hàng đợi. Sau khi bật lại RabbitMQ, `Grading.Worker` và `Notification.Api` tự kết nối lại: **có** (bài `38710` được chấm và nhận thông báo SignalR bình thường). |
| PT4 | RabbitMq__HostName: localhost cho grading-worker | Worker không tìm thấy RabbitMQ ở `localhost` trong container nên báo lỗi kết nối và tự thoát (`Exited`) | Worker: `Exited (139)`; log: `BrokerUnreachableException` (`ConnectFailureException: Connection failed, host 127.0.0.1:5672` — `Connection refused`) | ![](anh/PT4.png) | Trong Docker, `localhost` (`127.0.0.1`) chỉ trỏ vào chính container `grading-worker` chứ không có RabbitMQ chạy bên trong. Bài 7 chạy trực tiếp trên máy thật nên mọi dịch vụ đều dùng chung `localhost` của máy host; còn trong Compose phải dùng tên service `rabbitmq` để mạng nội bộ phân giải đúng địa chỉ container RabbitMQ. |

## Ba câu giải thích

**1. Image và container khác nhau thế nào?**
Image là gói chỉ đọc chứa mã đã biên dịch, thư viện và runtime (giống như `class`), còn container là một bản thể/tiến trình đang chạy được tạo ra từ image đó (giống như đối tượng tạo bằng `new`).

Kết quả `docker images` trên máy:

```text
IMAGE                                       ID             DISK USAGE   CONTENT SIZE   EXTRA
edusubmit/grading-worker:bai8               9f43b2d95d6c        302MB         84.7MB        
edusubmit/notification-api:bai8             8b1059092c40        342MB         97.8MB        
edusubmit/realtime-client:bai8              71aaaa002b65        303MB           85MB        
edusubmit/submission-api:bai8               441d70c89b18        342MB         97.8MB        
mcr.microsoft.com/dotnet/aspnet:10.0        482bca7e7729        342MB         97.7MB        
mcr.microsoft.com/dotnet/runtime:10.0       5248d1fe87c7        301MB         84.5MB        
mcr.microsoft.com/dotnet/sdk:10.0           20ea3ff66cb4        1.3GB          357MB        
opsdemo-dtc245200387-backendworker:latest   97e2549ec44c        342MB         97.7MB        
opsdemo-dtc245200387-webapi:latest          6e991e3bb4f9        343MB         98.1MB        
rabbitmq:3-management                       e582c0bc7766        392MB          118MB        
```

Kết quả `docker compose ps` trên máy:

```text
NAME                                        IMAGE                             COMMAND                    SERVICE            CREATED              STATUS                   PORTS
edusubmit-dtc245200387-grading-worker-1     edusubmit/grading-worker:bai8     "dotnet Grading.Work..."   grading-worker     About a minute ago   Up 14 seconds
edusubmit-dtc245200387-notification-api-1   edusubmit/notification-api:bai8   "dotnet Notification..."   notification-api   About a minute ago   Up 14 seconds (healthy)  0.0.0.0:5300->8080/tcp, [::]:5300->8080/tcp
edusubmit-dtc245200387-rabbitmq-1           rabbitmq:3-management             "docker-entrypoint.s..."   rabbitmq           About a minute ago   Up 26 seconds (healthy)  0.0.0.0:5672->5672/tcp, [::]:5672->5672/tcp, 0.0.0.0:15672->15672/tcp, [::]:15672->15672/tcp
edusubmit-dtc245200387-submission-api-1     edusubmit/submission-api:bai8     "dotnet Submission.A..."   submission-api     About a minute ago   Up 14 seconds (healthy)  0.0.0.0:5200->8080/tcp, [::]:5200->8080/tcp
```

**2. Vì sao phải viết `RabbitMq__HostName: rabbitmq` mà không phải localhost?**
Trong container, `localhost` là chính container đó chứ không phải máy host hay container khác. Tên service `rabbitmq` được DNS nội bộ của Docker Compose phân giải tới đúng container RabbitMQ. Ở PT4, khi đặt `localhost`, worker bị dừng với trạng thái `Exited (139)` và log báo lỗi `BrokerUnreachableException` (`ConnectFailureException: Connection failed, host 127.0.0.1:5672` — `SocketException (111): Connection refused` tại `/src/Grading.Worker/Program.cs:line 18`).

![](anh/PT4.png)

**3. Ở PT1, một job thành hai task là dạng lỗi gì? Idempotency-Key sửa thế nào?**
Đây là lỗi bỏ sót khi gửi (send-omission): `BackendWorker` đã tạo xong task nhưng phản hồi bị mất (`500`), nên `WebApi` gửi lại yêu cầu. Trên máy em, job `38701` có `2` task (số `1` và `2`). Khi gửi kèm khóa `dtc245200387-bai-01`, Backend nhận ra khóa đã tồn tại và trả lại kết quả cũ (`replay: true`), nên job `38702` chỉ có `1` task (số `3`).
