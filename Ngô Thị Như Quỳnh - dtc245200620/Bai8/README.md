# Bài 8 – Vận hành bằng Docker Compose

Ngô Thị Như Quỳnh · dtc245200620

## 1. OpsDemo

Chạy thử bằng hai tiến trình từ thư mục OpsDemo, mỗi lệnh ở một cửa sổ. Nếu Compose đang chiếm cổng mặc định thì dừng nó trước hoặc truyền hai cổng khác như ảnh B1.

```powershell
dotnet run --project src/BackendWorker
dotnet run --project src/WebApi
```

Gửi ca 4 trong requests.http để kiểm tra WebApi gọi BackendWorker. Ca 3 cho biết cấu hình đang có hiệu lực. Có thể thử `$env:RunMode = 'env'` rồi chạy WebApi với `-- --RunMode=cli`. Dòng lệnh có ưu tiên cao hơn biến môi trường, appsettings.Development.json và appsettings.json.

Sau khi dừng hai tiến trình, chạy Compose.

```powershell
docker compose up -d --build --wait
docker compose ps
docker compose logs --tail 40 webapi
```

WebApi ở cổng 5000, BackendWorker ở 5100. WebApi gọi `http://backendworker:8080` trong mạng Compose. `/health` kiểm tra tiến trình, còn `/health/ready` kiểm tra cả kết nối đến Backend. Có 18 ca trong requests.http. Ca 5 → 6 thử retry, ca 7 → 8 thử timeout, ca 9 → 10 thử lỗi kéo dài. Ca 11 tắt lỗi trước khi thử POST thường. Ca 12 → 16 dành cho PT1. Nếu chạy lại PT1, dùng khóa mới cho ca 15.

Dùng `docker compose stop backendworker` và xem log SIGTERM. Dùng `docker compose kill backendworker` và `docker compose ps -a` để thấy mã thoát 137. Chạy lại bằng `docker compose start backendworker`. Dùng `docker stats --no-stream` hoặc `docker images` để xem tài nguyên và image.

## 2. EduSubmitCompose

Mở terminal tại EduSubmitCompose.

```powershell
docker compose --profile client build
docker compose up -d --wait
docker compose ps
docker compose run --rm realtime-client
```

Có 4 container chạy, trong đó RabbitMQ và hai API có health check. Máy khách thuộc profile client và chỉ chạy khi gọi lệnh run. REST dùng cổng 5200 và 5300, RabbitMQ Management dùng cổng 15672. Nếu cổng đang bận, có thể đổi `SUBMISSION_PORT`, `NOTIFICATION_PORT`, `MANAGEMENT_PORT` hoặc `AMQP_PORT` trong .env và đổi URL kiểm thử tương ứng. Gửi ca 4 trước ca 5 và 6 trong requests.http. Ca 9 dành cho PT3.

## 3. Minh chứng

| Ảnh | Kết quả |
|---|---|
| [B1](anh/B1.png) | Hai tiến trình .NET, GET /api/status trả 200. Khi chạy đồng thời với Compose, dùng cổng 15000 và 15100. |
| [B2](anh/B2.png) | Hai container healthy, runMode là docker-compose. |
| [B3](anh/B3.png) | Sau hai lần retry, ca 6 trả 200 sau 1593 ms. |
| [B4](anh/B4.png) | Bốn container Up, ba healthy. |
| [B5](anh/B5.png) | Client nhận điểm 8 qua SignalR cho bài 62008. Cùng ảnh có tab Connections của RabbitMQ Management với tên node và kết nối theo MSSV. |
| [B6](anh/B6.png) | VS Code hiển thị requests.http cạnh phản hồi HTTP 200 của ca 5, lấy bằng PowerShell. Bài 62009 có trạng thái Graded, đúng MSSV và điểm 8. |

## 4. Phá thử

| Ca | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | Bật lose-reply, POST không khóa rồi thử lại với khóa. | Mất phản hồi làm WebApi gửi lại. Không khóa có hai task, có khóa có một. | Job 62001 tạo task 1 và 2, HTTP 201. Job 62002 chỉ tạo task 3, HTTP 200 và replay=true. | Backend đã làm xong nhưng giả lập bỏ sót phản hồi gửi. Retry POST lặp hiệu ứng khi thiếu khóa. Với khóa, Backend trả kết quả đã lưu. | [PT1a](anh/PT1a.png), [PT1b](anh/PT1b.png) |
| PT2 | Stop grading-worker, gửi ba POST rồi start lại. | API nhận ba bài, hàng đợi giữ ba job. Worker chấm khi bật lại. | Ba bài 62003, 62004, 62005 đều nhận 202. Queue có Ready 3 và Consumers 0. Worker chấm đủ ba bài theo thứ tự khi khởi động lại. | Worker dừng là lỗi một phần. Hàng đợi durable giữ job và worker xử lý lần lượt. | [PT2a](anh/PT2a.png), [PT2b](anh/PT2b.png) |
| PT3 | Stop rabbitmq, gửi ca 9 và ca 1, rồi start RabbitMQ và chạy client. | Nộp bài lỗi 500, API còn sống. Hai consumer tự nối lại khi RabbitMQ chạy lại. | POST trả 500, /health trả 200. Sau khi start RabbitMQ, bài 62007 nhận điểm 8 qua SignalR. | RabbitMQ là phụ thuộc chung. /health chỉ hỏi tiến trình API. Các kết nối consumer tự phục hồi sau khi broker quay lại. | [PT3a](anh/PT3a.png), [PT3b](anh/PT3b.png) |
| PT4 | Chạy riêng worker với RabbitMQ__HostName=localhost. | Worker gọi chính container của nó và thoát. | Lỗi kết nối broker, container exited với mã 139. Khởi động lại worker mặc định sau phép thử. | Localhost là loopback của worker. Tên service rabbitmq mới trỏ đến container broker trong mạng Compose. | [PT4](anh/PT4.png) |

## 5. Ba câu giải thích

1. Image là bản đóng gói dùng để tạo container. Container là một instance đang chạy hoặc đã dừng từ image đó. Kết quả trên máy em:

   ```text
   docker images
   opsdemo-dtc245200620-webapi:latest          343MB
   opsdemo-dtc245200620-backendworker:latest   342MB

   docker compose ps
   opsdemo-dtc245200620-webapi-1          Up (healthy)   127.0.0.1:5000->8080/tcp
   opsdemo-dtc245200620-backendworker-1   Up (healthy)   127.0.0.1:5100->8080/tcp
   ```

2. Trong Compose, worker dùng `RabbitMQ__HostName=rabbitmq` để phân giải theo tên service. Ở PT4, đặt localhost khiến worker gọi vào chính nó, không có broker trên cổng 5672 nên container thoát.
3. PT1 mô phỏng bỏ sót phản hồi ở phía gửi. Job 62001 không có khóa nên hai lần Backend nhận cùng job tạo hai task. Job 62002 có khóa `dtc245200620-bai-01`, Backend nhận lại cùng khóa thì trả task số 3 đã lưu, nên tổng số task của job này vẫn là một. Kho khóa của OpsDemo nằm trong bộ nhớ.
