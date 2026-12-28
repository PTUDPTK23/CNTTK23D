# Bài 8 - DTC245200318 - Phan Đức Anh

**MSSV:** dtc245200318  
**Lớp:** CNTT K23D  
**Nội dung:** vận hành hai hệ thống .NET bằng Docker Compose.

## Cấu trúc

- OpsDemo/: hai dịch vụ WebApi và BackendWorker, cấu hình theo lớp, health check, retry timeout/backoff và idempotency key.
- EduSubmitCompose/: Submission.Api, Notification.Api, Grading.Worker, RabbitMQ và máy khách SignalR chạy theo Compose.
- anh/: ảnh chụp B1–B6, PT1a–PT4 theo hướng dẫn.
- docs/evidence/: log build và ghi chú môi trường.

## OpsDemo

MSSV dùng trong log, JSON và mã job là dtc245200318. Hai container nghe cổng 8080 bên trong; máy thật gọi WebApi qua http://localhost:5000 và BackendWorker qua http://localhost:5100.

    cd OpsDemo
    dotnet build OpsDemo.slnx -m:1
    docker compose up -d --build
    docker compose ps

Gửi 18 ca theo thứ tự trong [OpsDemo/requests.http](OpsDemo/requests.http). WebApi có /health (liveness), /health/ready (kiểm tra gọi được BackendWorker), /api/config, /api/status, /api/jobs và API bật/tắt lỗi giả lập.

RetryHandler giới hạn mỗi lần gọi BackendWorker trong 2 giây, thử tối đa 3 lần lại với exponential backoff và jitter, tổng thời gian HTTP tối đa 15 giây. Idempotency-Key được chuyển tiếp nguyên vẹn; BackendWorker lưu khóa để lần gửi lại không tạo task thứ hai. Ca 13 không có khóa minh họa khả năng trùng khi mất phản hồi.

## EduSubmitCompose

compose.yaml định nghĩa RabbitMQ Management, hai API và Grading.Worker. Chỉ Submission.RealtimeClient nằm trong profile client, nên không tự chạy cùng docker compose up.

    cd EduSubmitCompose
    dotnet build EduSubmitCompose.slnx -m:1
    docker compose --profile client build
    docker compose up -d
    docker compose ps
    docker compose run --rm realtime-client

RabbitMQ Management ở http://localhost:15672 (guest / guest); hai API ở cổng 5200 và 5300. Gửi 9 ca trong [EduSubmitCompose/requests.http](EduSubmitCompose/requests.http). Submission.Api xác nhận 202 Processing sau khi RabbitMQ nhận job; Grading.Worker chấm rồi phát topic event; Notification.Api nhận event trên queue riêng, lưu thông báo và phát SignalR. GET trạng thái ở Submission.Api vẫn là Processing theo thiết kế bài trước.

RabbitMQ có health check check_port_connectivity; các dịch vụ chờ broker khỏe trước khi chạy. Client nối bằng service name notification-api trên cổng nội bộ 8080.

## PT1–PT4: dự đoán và cách chạy

Ghi dự đoán trước khi chạy từng ca; ảnh và kết quả thực tế cần lưu ở anh/.

| Ca | Dự đoán cần kiểm tra |
| --- | --- |
| PT1a | BackendWorker đã tạo task nhưng mô phỏng mất phản hồi. WebApi retry POST không có khóa nên task có thể bị tạo hai lần. |
| PT1b | Với cùng Idempotency-Key, lần gửi lại trả task cũ; số task chỉ tăng một. |
| PT2a | Khi dừng Grading.Worker, các dịch vụ/API còn chạy; job nằm trong queue edusubmit.grading.jobs, chưa có notification. |
| PT2b | Bật Grading.Worker lại làm queue giảm; worker chấm job và Notification.Api phát event mới. |
| PT3a | Khi RabbitMQ dừng, POST không được xác nhận và API trả 503; sau khi broker khỏe, lần nộp mới được xử lý. |
| PT3b | Sau khi bật RabbitMQ, job mới nhận điểm qua notification flow. |
| PT4 | Đặt tạm RabbitMq__HostName: localhost cho grading-worker trong Compose làm worker tìm broker trong chính container nên không kết nối được; trả lại rabbitmq và recreate container để worker chạy lại. |

## Kiểm chứng trên môi trường hiện tại

Hai solution được build bằng .NET 10. Host thực hiện không có Docker CLI hoặc Docker Desktop, vì vậy không thể chạy Compose, RabbitMQ container, các ca PT1–PT4 hoặc chụp B1–B6/PT1a–PT4 thật. Chi tiết nằm trong [docs/evidence/ENVIRONMENT.md](docs/evidence/ENVIRONMENT.md). Không có ảnh kết quả giả trong anh/.

## Lệnh thường dùng

    docker compose ps
    docker compose ps -a
    docker compose logs -f webapi
    docker compose logs -f backendworker
    docker compose logs -f grading-worker
    docker compose stop grading-worker
    docker compose start grading-worker
    docker compose stop rabbitmq
    docker compose start rabbitmq
    docker compose down

Tệp .env trong từng project chỉ chứa MSSV, theo cấu trúc yêu cầu của đề. Không đưa bin/ hoặc obj/ lên GitHub.
