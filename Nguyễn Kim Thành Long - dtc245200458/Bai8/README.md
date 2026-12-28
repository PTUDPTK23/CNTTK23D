# Bài 8 – Vận hành hệ thống phân tán bằng Docker Compose

**Nguyễn Kim Thành Long – dtc245200458**

## Thành phần

| Thư mục | Nội dung |
|---|---|
| `OpsDemo/` | WebApi gọi BackendWorker, cấu hình phân lớp, health check, retry và chống trùng bằng Idempotency-Key |
| `EduSubmitCompose/` | EduSubmit của Bài 7 chạy với RabbitMQ, hai API, worker và máy khách SignalR |
| `anh/` | Ảnh minh chứng các bước và ca phá thử |

## Chạy hệ thống

Yêu cầu .NET 10 và Docker Desktop đang chạy. Mở terminal ở từng thư mục tương ứng.

```powershell
cd OpsDemo
dotnet build
docker compose up -d --build
docker compose ps
docker compose logs -f webapi
```

Mở `requests.http` để gửi các ca kiểm thử. Dùng `Ctrl+C` để thoát chế độ theo dõi log, sau đó chạy `docker compose down` trước khi chuyển hệ thống.

```powershell
cd ../EduSubmitCompose
dotnet build
docker compose --profile client build
docker compose up -d
docker compose ps
docker compose run --rm realtime-client
```

RabbitMQ Management ở http://localhost:15672 (guest/guest). Sau khi hoàn tất dùng `docker compose down`.

Cổng AMQP trên máy là 5673 vì cổng 5672 đã được một container khác sử dụng khi kiểm thử. Các dịch vụ trong Compose vẫn kết nối tới `rabbitmq:5672`.

## Ảnh từng bước

Ảnh toàn màn hình nằm trong `anh/`. Các ảnh hiển thị kết quả lệnh đã chạy trong VS Code và trang quản trị RabbitMQ. Nhật ký lệnh được lưu trong `kiem-thu/`. B1 hiển thị nhật ký hai tiến trình cạnh nhau. B2 và PT4 đặt kết quả kiểm tra cạnh tệp Compose. B5 dùng hai ảnh riêng cho Connections và máy khách SignalR. B6 đặt yêu cầu HTTP cạnh phản hồi thực tế.

| Bước | Nội dung | Minh chứng |
|---|---|---|
| B1 | Hai tiến trình OpsDemo và kết quả gọi API | ![B1](anh/B1.png) · [Backend](kiem-thu/B1-backend-live.txt), [WebApi](kiem-thu/B1-webapi-live.txt) |
| B2 | Hai container OpsDemo và cấu hình | ![B2](anh/B2.png) · [Kết quả](kiem-thu/B2-compose-live.txt) |
| B3 | Retry khi Backend trả 503 | ![B3](anh/B3.png) · [Log](kiem-thu/B3.txt) |
| B4 | Bốn container EduSubmit | ![B4](anh/B4.png) · [Log](kiem-thu/B4.txt) |
| B5 | Máy khách nhận điểm và kết nối RabbitMQ | ![B5](anh/B5.png) · [Máy khách](anh/B5-client.png) · [Log](kiem-thu/B5.txt), [Log máy khách](kiem-thu/B5-client-live.txt) |
| B6 | Kết quả truy vấn bài đã chấm | ![B6](anh/B6.png) · [Log](kiem-thu/B6.txt), [Phản hồi HTTP](kiem-thu/B6-http-live.txt) |

## Dự đoán trước khi phá thử

| Ca | Thao tác | Dự đoán |
|---|---|---|
| PT1 | Bật lose-reply, gửi POST không khóa rồi có khóa | Retry có thể tạo hai task khi thiếu khóa. Khi có khóa, Backend trả kết quả cũ. |
| PT2 | Dừng grading-worker, nộp ba bài rồi bật lại | API vẫn trả 202, job chờ trong hàng đợi và được chấm khi worker chạy lại. |
| PT3 | Dừng RabbitMQ, gửi POST và GET /health, bật lại | POST lỗi vì không gửi được job, /health vẫn trả 200. Sau khi RabbitMQ chạy lại, bài mới có thể được chấm. |
| PT4 | Đặt RabbitMq__HostName của worker thành localhost | Worker không kết nối được RabbitMQ vì localhost trỏ về chính container, tiến trình thoát. |

## Kết quả phá thử

Ảnh PT2a và ảnh máy khách bổ sung được chụp trong một lần thử lại. Lần thử này có ba job chờ, máy khách hết thời gian đợi và worker được bật lại sau đó.

Các lệnh và phản hồi thực tế được lưu trong [kiem-thu](kiem-thu/). Dự đoán ở trên được ghi trước khi thực hiện.

| Ca | Kết quả thực tế | Giải thích | Minh chứng |
|---|---|---|---|
| PT1 | Job 45801 tạo task 1 và 2. Job 45802 có khóa tạo task 3, lần gọi lại trả `replay: true`. | Backend đã xử lý rồi giả lập mất phản hồi bằng HTTP 500. WebApi thử lại POST. Đây là lỗi bỏ sót khi gửi; khóa cũ giúp trả kết quả cũ, bảo đảm lũy đẳng trong phạm vi kho RAM. | ![PT1a](anh/PT1a.png) ![PT1b](anh/PT1b.png) · [PT1a](kiem-thu/PT1a.txt), [PT1b](kiem-thu/PT1b.txt) |
| PT2 | Khi worker dừng, bài 45804–45806 vẫn được nhận. Hàng đợi có Ready 3, Consumers 0. Khi bật lại, worker chấm 45804, 45805, 45806 lúc 09:25:26–09:25:30. | API và RabbitMQ vẫn hoạt động. Hàng đợi bền giữ job chờ nên worker xử lý theo thứ tự sau khi khởi động. Trong lần thử trước, máy khách hết 15 giây chờ thông báo. Đây là lỗi một phần. | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) · [PT2a](kiem-thu/PT2a.txt), [Queue](kiem-thu/PT2a-queue.txt), [May khach](anh/PT2a-client.png), [Log may khach](kiem-thu/PT2a-client-live.txt), [So lieu moi](kiem-thu/PT2a-queue-live.txt), [PT2b](kiem-thu/PT2b.txt) |
| PT3 | Khi RabbitMQ dừng, POST trả 500, `/health` trả 200 Healthy. Bài 45807 vẫn Processing và truy vấn thông báo trả 404. Sau khi bật lại, bài 45808 nhận điểm 8. | RabbitMQ là phụ thuộc chung. Health chỉ kiểm tra tiến trình HTTP. Job 45807 không vào hàng đợi; các kết nối đang chạy tự khôi phục khi broker trở lại. | ![PT3a](anh/PT3a.png) ![PT3b](anh/PT3b.png) · [PT3a](kiem-thu/PT3a.txt), [PT3b](kiem-thu/PT3b.txt), [Kiểm tra](kiem-thu/PT3-check.txt) |
| PT4 | Với `RabbitMq__HostName=localhost`, worker thoát mã 139; log báo kết nối 127.0.0.1:5672 bị từ chối. Đã khôi phục `rabbitmq` và bật lại worker. | Localhost trong container trỏ về chính container đó. Tên service được DNS của Compose phân giải tới broker. Khi chạy trực tiếp trên máy, localhost dùng cổng được ánh xạ ra host. | ![PT4](anh/PT4.png) · [Log](kiem-thu/PT4-detail.txt), [Log mới](kiem-thu/PT4-live.txt) |

## Ba câu giải thích

### 1. Image và container khác nhau thế nào?

Image là gói chỉ đọc dùng để tạo container. Container là một phiên bản chạy từ image, có tiến trình và mạng riêng. Khi chạy `docker images`, image WebApi của OpsDemo có kích thước 343 MB, BackendWorker 342 MB. `docker compose ps` hiển thị hai container `opsdemo-dtc245200458-webapi-1` và `opsdemo-dtc245200458-backendworker-1` ở trạng thái healthy, với cổng host 5000 và 5100. [Kết quả lệnh](kiem-thu/GiaiThich1.txt)

### 2. Vì sao dùng rabbitmq thay cho localhost?

Trong container worker, localhost là địa chỉ của chính worker. Ở PT4, biến môi trường localhost khiến kết nối tới 127.0.0.1:5672 bị từ chối và worker thoát mã 139. Đổi lại `rabbitmq` cho phép DNS nội bộ của Compose tìm broker tại cổng 5672. [Kết quả PT4](kiem-thu/PT4-detail.txt)

### 3. Vì sao một job thành hai task? Idempotency-Key giải quyết thế nào?

Ở PT1a, job 45801 tạo task 1 và 2 vì Backend đã xử lý trước khi phản hồi 500, khiến WebApi gửi lại POST. Đó là lỗi bỏ sót khi gửi. Ở PT1b, job 45802 chỉ tạo task 3; lần gửi lại dùng khóa `dtc245200458-bai-01` và nhận `replay: true`. Backend lưu khóa cùng kết quả để lần gọi lặp không tạo task mới. [PT1a](kiem-thu/PT1a.txt), [PT1b](kiem-thu/PT1b.txt)
