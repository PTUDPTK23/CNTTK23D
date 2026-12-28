# Bài 8 – Vận hành Docker Compose

**Sinh viên:** Dương Quốc Huy — **MSSV:** dtc245200173

## 1. Cấu trúc

- `OpsDemo/` gồm WebApi và BackendWorker, chạy riêng hoặc bằng Compose.
- `EduSubmitCompose/` dùng mã Bài 7, bổ sung Dockerfile, health check và Compose.
- `anh/` chứa ảnh chụp nhật ký kiểm thử, `minh-chung/` chứa kết quả dạng văn bản.

## Ba câu hỏi đặt vấn đề đầu buổi

1. **Bài 7 phải mở 4–5 cửa sổ và bật RabbitMQ bằng tay. Sang máy khác có phải làm lại từng bước không?**
   Docker Compose mô tả các dịch vụ, mạng và cấu hình trong một tệp.
   Khi có Docker và các image cần thiết, chạy `docker compose up -d --build`
   để dựng cả hệ thống.
2. **Grading.Worker tắt 10 phút. Sinh viên nộp trong lúc đó có mất bài không? Ai biết worker đang tắt?**
   Nếu RabbitMQ còn chạy và job được gửi thành công vào hàng đợi bền dưới dạng
   thông điệp persistent, job chờ worker nhận. Có thể xem số consumer và
   messages_ready trong RabbitMQ hoặc trạng thái bằng `docker compose ps`.
3. **Mạng chập chờn, máy khách gửi lại yêu cầu nộp bài. Có thể tạo và chấm hai lần không?**
   Có thể. Máy chủ có thể đã xử lý nhưng phản hồi bị mất. Dùng cùng
   Idempotency-Key và lưu kết quả theo khóa để trả lại kết quả cũ khi gửi lại.

## Câu hỏi kiểm tra trong bài giảng

1. **Ba khác biệt giữa ứng dụng một khối và hệ phân tán?** Gọi hàm trong
   bộ nhớ có độ trễ thấp, các thành phần chung tiến trình và đồng hồ. Hệ phân
   tán gọi qua mạng, có thể lỗi một phần và đồng hồ các máy lệch nhau.
   Ví dụ worker dừng nhưng Submission.Api vẫn nhận bài vào RabbitMQ.
2. **Image và container khác nhau thế nào? Sửa Program.cs làm gì?** Image
   là gói chỉ đọc dùng để tạo container. Container là một instance của image.
   Chạy `docker compose up -d --build` để build image và tạo lại container
   khi image thay đổi.
3. **Vì sao gửi lại POST sau timeout có thể tạo hai bài? Đây là lỗi gì?**
   Máy chủ có thể đã tạo bài nhưng phản hồi bị mất, tức lỗi bỏ sót khi gửi
   (send-omission). Gửi lại thiếu khóa lũy đẳng có thể tạo bài thứ hai.
4. **Retry nên giãn cách thế nào và vì sao cần jitter?** Dùng backoff tăng
   dần, chẳng hạn 1, 2, 4 giây, giới hạn số lần và tổng thời gian.
   Jitter thêm độ ngẫu nhiên để nhiều client tránh thử lại cùng lúc.

## 2. Chuẩn bị

Mở PowerShell tại thư mục Bài 8. Kiểm tra `dotnet --version` và `docker version`.
Cần .NET 10 và Docker Desktop đang chạy. Các cổng 5000, 5100, 5200, 5300,
5672, 15672 cần trống khi chạy Compose.

```powershell
docker pull mcr.microsoft.com/dotnet/sdk:10.0
docker pull mcr.microsoft.com/dotnet/aspnet:10.0
docker pull mcr.microsoft.com/dotnet/runtime:10.0
docker pull rabbitmq:3-management
```

## 3. OpsDemo

```powershell
cd OpsDemo
dotnet build
dotnet run --no-launch-profile --project src/BackendWorker --urls http://localhost:5100
```

Mở terminal thứ hai trong `OpsDemo` và chạy

```powershell
dotnet run --no-launch-profile --project src/WebApi --urls http://localhost:5000
```

Mở `requests.http` bằng REST Client. Gửi ca 1–4 để kiểm tra health,
cấu hình và lời gọi Backend. Dừng hai tiến trình bằng Ctrl+C trước khi chạy Compose.

```powershell
docker compose up -d --build
docker compose ps
docker compose logs -f webapi
```

### Các bước O4–O11

1. Xem ca 3 để đối chiếu cấu hình từ appsettings, biến môi trường và đối số dòng lệnh.
2. Gửi ca 1, 2 rồi dừng backendworker để so sánh liveness và readiness. Bật lại bằng
   `docker compose start backendworker`.
3. Gửi lần lượt ca 5–11 để quan sát retry, timeout và lỗi kéo dài.
4. Gửi ca 18 để thử tạo job bình thường. Ca 12–16 dùng trong PT1.
5. Dùng `docker compose stop backendworker` và `docker compose logs backendworker`
   để xem dừng êm. Bật lại rồi thử `docker compose kill backendworker` và
   `docker compose ps -a` để xem dừng ngay. Bật lại nếu còn cần chạy.

Các minh chứng chạy thực tế

| Ảnh | Nội dung |
| --- | --- |
| B1 | WebApi, BackendWorker chạy riêng và kết quả gọi API |
| B2 | `docker compose ps` và cấu hình chạy trong container |
| B3 | Kết quả gọi API, thời gian và log retry của webapi |

### PT1 – Mất phản hồi

Ghi dự đoán trước khi gửi ca 13 và 15. Khi Backend xử lý xong nhưng phản hồi lỗi,
retry POST không có khóa có thể tạo hai task. Với cùng Idempotency-Key, Backend
trả lại task cũ. Gửi ca 12, 13, 16, 14, 15, 16 theo thứ tự.
Kết quả phản hồi và danh sách task được lưu trong `minh-chung/PT1.txt`.

Kết quả thực tế trong PT1 cho thấy khi không dùng khóa có hai task cùng jobId. Khi dùng cùng khóa, Backend trả lại task đã tạo.

Sau PT1, chạy `docker compose down` trong OpsDemo để giải phóng cổng.

## 4. EduSubmit Compose

```powershell
cd ../EduSubmitCompose
dotnet build
docker compose --profile client build
docker compose up -d
docker compose ps
docker compose run --rm realtime-client
```

RabbitMQ dùng tên service `rabbitmq` trong mạng Compose. Hai API cung cấp
`/health`. Máy khách chạy theo profile `client`. Trang quản trị RabbitMQ ở
http://localhost:15672. Trong `requests.http`, lấy submissionId từ ca 4 để
điền vào biến `@id`, rồi gửi ca 5–8.

| Ảnh | Nội dung |
| --- | --- |
| B4 | `docker compose ps` có bốn container, ba healthy |
| B5 | Máy khách nhận điểm qua SignalR |
| B6 | Trạng thái lượt nộp và thông báo Graded với đúng MSSV |

### PT2 – Dừng worker

Dự đoán trước khi thử. Khi worker dừng, job còn trong hàng đợi và máy khách có
thể hết thời gian chờ. Khi bật lại, worker tiếp tục xử lý job.

```powershell
docker compose stop grading-worker
docker compose run --rm --no-deps realtime-client
docker compose start grading-worker
docker compose logs grading-worker
```

PT2a ghi một lượt nộp và số thông điệp chờ khi worker dừng. PT2b ghi log chấm sau khi bật lại.

### PT3 – Dừng RabbitMQ

Dự đoán trước khi thử. API không gửi được job khi broker dừng. Sau khi
RabbitMQ hoạt động lại, một lượt nộp mới có thể được xử lý.

```powershell
docker compose stop rabbitmq
docker compose ps
docker compose start rabbitmq
docker compose ps
docker compose run --rm realtime-client
```

PT3a ghi phản hồi 503 và trạng thái container khi broker dừng. PT3b ghi kết quả máy khách sau khi bật lại.

### PT4 – Sai địa chỉ RabbitMQ

Dự đoán trước khi thử. Trong `compose.yaml`, tạm đổi
`RabbitMQ__HostName: rabbitmq` của grading-worker thành `localhost`.
Trong container, localhost trỏ về chính container đó.
Chạy `docker compose up -d`, xem `docker compose ps -a` và
`docker compose logs grading-worker`. Có thể dùng một container thử riêng với biến môi trường `RabbitMQ__HostName=localhost`; log thử được lưu trong PT4.
Đổi lại thành `rabbitmq`, chạy `docker compose up -d` và kiểm tra ps.

## 5. Bài tập mở rộng

- BT3: Grading.Worker thử kết nối RabbitMQ lại với thời gian chờ tăng dần.
  Submission.Api trả 503 khi broker không sẵn sàng. Kiểm tra bằng cách dừng
  rồi bật RabbitMQ.
- BT4: Analytics.Worker có Dockerfile và profile `analytics`. Chạy
  `docker compose --profile analytics up -d --build`, gửi lượt nộp và xem
  `docker compose logs analytics-worker`. Log nhận và chấm bài được lưu ở B7.

## 6. Minh chứng và kết quả

Ảnh cần thể hiện đường dẫn có MSSV hoặc mã commit ngắn, thao tác và kết quả.
Ảnh bên dưới chụp trực tiếp các nhật ký chạy thực tế trong VS Code. Bản văn bản đầy đủ nằm trong `minh-chung/`.
PT1–PT4 được đối chiếu với nhật ký của lần chạy thực tế.

## 7. Dừng hệ thống

Trong từng thư mục Compose, chạy `docker compose down`.
Không đưa `bin/`, `obj/`, `.vs/` lên Git.

## 8. Ảnh minh chứng

### B1

![B1](anh/B1.png)

[Nhật ký B1](minh-chung/B1.txt)

### B2

![B2](anh/B2.png)

[Nhật ký B2](minh-chung/B2.txt)

### B3

![B3](anh/B3.png)

[Nhật ký B3](minh-chung/B3.txt)

### PT1

![PT1 không khóa](anh/PT1.png)



PT1 có khóa – lệnh gửi với Idempotency-Key.

![PT1 có khóa](anh/PT1-co-khoa.png)

Ảnh hiện chưa hiển thị kết quả tạo task. Xem kết quả so sánh trong nhật ký bên dưới.

[Nhật ký PT1](minh-chung/PT1.txt)

### B4

![B4](anh/B4.png)

[Nhật ký B4](minh-chung/B4.txt)

### B5

![B5](anh/B5.png)

[Nhật ký B5](minh-chung/B5.txt)

#### RabbitMQ Connections

Ảnh bổ sung các kết nối Grading.Worker, Notification.Api và Analytics.Worker trên RabbitMQ Management.

![RabbitMQ Connections](anh/RabbitMQ-Connections.png)

### B6

![B6](anh/B6.png)

[Nhật ký B6](minh-chung/B6.txt)

### B7

![B7](anh/B7.png)

[Nhật ký B7](minh-chung/B7.txt)

### PT2a

![PT2a](anh/PT2a.png)

[Nhật ký PT2a](minh-chung/PT2a.txt)

### PT2b

![PT2b](anh/PT2b.jpg)

[Nhật ký PT2b](minh-chung/PT2b.txt)

### PT3a

![PT3a](anh/PT3a.png)

[Nhật ký PT3a](minh-chung/PT3a.txt)

### PT3b

![PT3b](anh/PT3b.png)

[Nhật ký PT3b](minh-chung/PT3b.txt)

### PT4

![PT4](anh/PT4.png)

[Nhật ký PT4](minh-chung/PT4.txt)
















