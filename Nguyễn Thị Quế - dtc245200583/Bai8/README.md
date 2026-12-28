# Bai8 - Dtc245200683 - Nguyễn thị Quế

## Thông tin

- MSSV: `dtc245200683`
- SDK thực tế: `.NET 8.0.427`
- Máy kiểm thử: `ADMIN-PC`
- Thư mục: `Bai8-Dtc245200683-Nguyễn thị Quế`

## Kết quả đã xác minh

- `OpsDemo` build 0 Warning, 0 Error.
- BackendWorker và WebApi chạy native trên cổng 5100 và 5000.
- `/health`, `/health/ready`, `/api/config`, `/api/status` trả 200.
- Retry che được 2 lỗi 503: elapsedMs ~2400 ms.
- POST có Idempotency-Key trả `replay=true`, không tạo task trùng.
- POST không có key tạo hai task cho cùng job.
- `EduSubmitCompose` build 0 Warning, 0 Error.
- Submission.Api, Notification.Api, Grading.Worker chạy native với RabbitMQ local.
- Realtime client nhận score=8 cho submission 68302.
- Notification API trả status `Graded`, student `dtc245200683`.

## Docker

Docker Desktop không cài được vì Windows build 19044, nên đã dùng Docker Engine trong WSL2
để chạy Compose thật. Các tệp sau được tạo theo hướng dẫn và chỉnh sang .NET 8:

- `OpsDemo/compose.yaml`
- `OpsDemo/src/WebApi/Dockerfile`
- `OpsDemo/src/BackendWorker/Dockerfile`
- `EduSubmitCompose/compose.yaml`
- `EduSubmitCompose/docker/*.Dockerfile`

Chạy Compose:

```powershell
cd OpsDemo
docker compose up -d --build
docker compose ps

cd ..\EduSubmitCompose
docker compose --profile client build
docker compose up -d
docker compose ps
```

Đã xác minh:

- `OpsDemo`: `docker compose up -d --build` và `docker compose ps` thành công.
- `EduSubmitCompose`: build 4 image chính + realtime-client thành công.
- `docker compose up -d` tạo RabbitMQ, Submission.Api, Notification.Api và Grading.Worker.
- `docker compose ps` thấy 4 container Up; Submission.Api, Notification.Api và RabbitMQ healthy.
- `docker compose run --rm realtime-client` nhận submission `68301`, score `8`.

## Ảnh minh chứng

Các ảnh trong `anh/` là minh chứng native thực tế. Các ảnh Docker/container sẽ được cập nhật
theo kết quả `docker compose ps` và các ca phá thử thật.

## Trả lời PT1–PT4

### PT1 - Backend làm xong nhưng mất phản hồi

**Dự đoán**

- `lose-reply` thuộc dạng **send-omission**: Backend đã xử lý xong nhưng trả 500.
- WebApi dùng `StandardResilienceHandler`, nên POST cũng có thể bị thử lại.
- Không có `Idempotency-Key`: mỗi lần retry được Backend xem là yêu cầu mới, có thể tạo task trùng.
- Có `Idempotency-Key`: Backend nhận ra cùng khóa và trả lại kết quả cũ, không tạo task mới.

**Kết quả thật đã kiểm thử native**

- POST không khóa, job `68303`: API trả `jobId=68303`, `idempotencyKey=""`; danh sách task có **task #3 và #4**, cả hai cùng `jobId=68303`.
- POST có khóa `dtc245200683-bai-01`, job `68302`: API trả `backend.replay=true`; danh sách task chỉ có **một task #2** cho job này.

**Giải thích**

- `lose-reply` làm Backend tạo task rồi mới trả 500; WebApi thấy lỗi và retry.
- Không khóa thì retry tạo thêm task cho cùng job, nên có hai task.
- `Idempotency-Key` là khóa lũy đẳng: cùng khóa sẽ trả lại kết quả cũ (`replay=true`), không tạo task mới.
- Đây là lỗi **send-omission**, không phải lỗi “không xử lý”.

### PT2 - Dừng Grading.Worker

**Dự đoán**

- Submission.Api, Notification.Api và RabbitMQ vẫn chạy.
- Người dùng vẫn nộp bài và nhận `202 Processing`.
- Job không mất vì queue `edusubmit.grading.jobs` được khai báo durable và message được đánh dấu persistent.
- Queue sẽ có `Ready > 0`, `Consumers = 0`.
- Khi Worker được bật lại, Worker lấy job và chấm theo thứ tự hàng đợi.

**Kết quả thật**

- Máy này không có Docker CLI nên không thể chạy `docker compose stop grading-worker` hoặc chụp bảng Queue thật.
- Chạy native đã xác minh được luồng nộp bài và Worker nhận/chấm job; phần dừng/bật Worker bằng Docker chưa được xác minh.

**Giải thích**

- Chỉ Worker bị dừng, nên đây là **lỗi một phần**.
- Submission.Api vẫn trả `202 Processing`, không phải “hệ thống sập”.
- Queue bền giữ job chờ Worker, nên bài nộp không mất.
- Khi Worker trở lại, job còn lại được xử lý; kết quả đi qua sự kiện sang Notification.Api.

### PT3 - Dừng RabbitMQ

**Dự đoán**

- `/health` của Submission.Api vẫn trả 200 vì `/health` chỉ kiểm tra tiến trình còn sống, không kiểm tra RabbitMQ.
- POST nộp bài khi RabbitMQ tắt sẽ thất bại, vì RabbitMQ là phụ thuộc chung của Submission.Api, Notification.Api và Grading.Worker.
- Khi RabbitMQ bật lại, nộp bài mới phải thành công.
- `RabbitMQ.Client` trong project đặt `AutomaticRecoveryEnabled` mặc định là `true`, nhưng app không có vòng retry riêng.

**Kết quả thật**

- Máy này không có Docker CLI nên không thể chạy `docker compose stop rabbitmq` hoặc chụp `docker compose ps` thật.
- RabbitMQ local đã chạy và luồng native nộp/chấm thành công; phần dừng/bật RabbitMQ bằng Docker chưa được xác minh.

**Giải thích**

- `/health` chỉ là liveness, không phải readiness, nên không phản ánh RabbitMQ tắt.
- Submission.Api tạo connection mới cho mỗi publish, nên sau khi RabbitMQ quay lại, request mới có thể kết nối lại.
- Notification.Api và Grading.Worker dùng connection dài hạn; RabbitMQ.Client mặc định có automatic recovery, nhưng code không có retry rõ ràng nếu lần kết nối đầu tiên thất bại.
- Bài nộp lúc RabbitMQ tắt không được gửi vào queue; bài nộp sau khi RabbitMQ quay lại mới được xử lý.

### PT4 - Đặt localhost cho Worker

**Dự đoán**

- Trong container, `localhost` là chính container `grading-worker`, không phải máy thật và không phải container RabbitMQ.
- Worker không tìm thấy RabbitMQ, nên container Worker thoát/restart theo tình trạng lỗi.
- `RabbitMq__HostName: rabbitmq` mới đúng vì `rabbitmq` là tên service trong mạng Compose.

**Kết quả thật**

- Không thể xác minh container vì Docker CLI không tồn tại.
- `compose.yaml` hiện đang đặt đúng `RabbitMq__HostName: rabbitmq`.

**Giải thích**

- Bài 7 dùng `localhost` chạy được vì RabbitMQ và Worker cùng máy thật/native.
- Trong Docker Compose, mỗi container là một máy riêng; `localhost` của Worker chỉ là Worker container.
- Tên service `rabbitmq` được Docker DNS dịch ra địa chỉ container RabbitMQ.
