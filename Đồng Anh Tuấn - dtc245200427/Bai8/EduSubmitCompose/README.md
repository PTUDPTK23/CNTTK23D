# EduSubmitCompose – Bài 8, slide 39–48

MSSV: dtc245200427

Mã nguồn nghiệp vụ lấy từ Bài 7 của bạn. Bài 8 bổ sung Dockerfile, Compose, health check và hướng dẫn thử. Không có ảnh minh chứng tạo sẵn. Bạn tự chụp trên máy khi chạy.

## 1. Chuẩn bị

Mở Docker Desktop. Trong PowerShell chuyển đến thư mục này.

```powershell
cd D:\CODE\Bai8\EduSubmitCompose
docker version
dotnet build EventDrivenNotificationSystem.slnx
```

MSSV trong `.env` và `src/EduSubmit.Contracts/StudentInfo.cs` phải giống nhau. Nếu cổng 5672 hoặc 15672 đang được dùng bởi RabbitMQ bài trước, kiểm tra bằng `docker ps`. Chỉ dừng container của chính bạn khi không còn dùng. Nếu OpsDemo còn chạy, vào thư mục OpsDemo và chạy `docker compose down` khi đã chụp xong ảnh của phần đó.

## 2. Build và chạy Compose

```powershell
docker compose --profile client build
docker compose up -d
docker compose ps -a
```

Profile client giúp build đủ 4 image ứng dụng. Sau khoảng 15–30 giây, `docker compose ps` cần thấy 4 container chạy, 3 healthy. Grading.Worker không có HTTP health check.

**Tự chụp B4.png** khi thấy tên container có MSSV, trạng thái và cổng.

## 3. SignalR

```powershell
docker compose run --rm --no-deps realtime-client
docker compose logs grading-worker notification-api
```

Mở http://localhost:15672 trong trình duyệt. Đăng nhập guest / guest. Xem Connections, Queues và Exchanges. Node có MSSV trong tên.

**Tự chụp B5.png** ghép cửa sổ có kết quả SignalR với trang Connections thấy tên kết nối có MSSV.

## 4. HTTP

Mở requests.http trong VS Code. Nếu dùng REST Client, bấm Send Request ở từng ca. Chạy ca 4, lấy submissionId trả về và sửa biến @id trước khi chạy ca 5–6. Chờ worker chấm khoảng 2 giây.

**Tự chụp B6.png** thấy requests.http và ca 5 trả 200, Graded, studentId đúng MSSV.

## 5. PT2 – Dừng worker

Viết dự đoán trước khi chạy. Dùng riêng stack của bài này.

```powershell
docker compose stop grading-worker
docker compose run --rm --no-deps realtime-client
```

Máy khách hết thời gian chờ. Gửi thêm hai bài bằng ca 4. Mở Queues ở RabbitMQ Management, xem edusubmit.grading.jobs có Ready 3, Consumers 0 nếu hàng đợi ban đầu rỗng.

**Tự chụp PT2a.png** trang Queues.

```powershell
docker compose start grading-worker
docker compose logs grading-worker
```

**Tự chụp PT2b.png** log chấm các mã theo thứ tự.

## 6. PT3 – Dừng RabbitMQ của Compose

```powershell
docker compose stop rabbitmq
```

Chạy ca 9 và ca 1 trong requests.http. Kết quả mong đợi lần lượt 500 và 200. API vẫn sống khi RabbitMQ dừng.

**Tự chụp PT3a.png** hai kết quả. Sau đó

```powershell
docker compose start rabbitmq
docker compose ps
docker compose run --rm --no-deps realtime-client
```

**Tự chụp PT3b.png** khi nhận lại điểm bài mới.

## 7. PT4 – Sai tên máy chủ khi khởi động

File compose.pt4.yaml chỉ dùng cho thí nghiệm. Chạy

```powershell
docker compose -f compose.yaml -f compose.pt4.yaml up -d --no-deps --force-recreate grading-worker
docker compose ps -a
docker compose logs grading-worker
```

**Tự chụp PT4.png** thấy dòng localhost trong compose.pt4.yaml, worker Exited và log lỗi kết nối. Sau khi chụp, khôi phục cấu hình bình thường

```powershell
docker compose up -d --no-deps --force-recreate grading-worker
docker compose ps
```

## 8. Kết thúc

```powershell
docker compose down
```

Lưu ảnh thật vào thư mục anh của bài. Trước mỗi thí nghiệm, ghi dự đoán, sau đó ghi kết quả và giải thích bằng lời của bạn.

Các gói NuGet cần thiết nằm trong offline-feed. NuGet.Config và Dockerfile dùng nguồn cục bộ này. Đã kiểm tra dotnet build và cả 4 image Docker thành công.
