# Hoàng Sơn - dtc245200599

## Bài 8 – Vận hành hệ thống phân tán

### O1 – Tạo solution OpsDemo, MSSV dùng chung

Solution `OpsDemo.slnx` có hai project `WebApi` và `BackendWorker`. Hai project cùng biên dịch `src/Shared/StudentInfo.cs`, trong đó MSSV đã đặt là `dtc245200599`.

Từ PowerShell, vào thư mục `Bai8\OpsDemo` rồi build:

```powershell
dotnet build .\OpsDemo.slnx
```

Kết quả mong đợi: `0 Warning(s), 0 Error(s)`.

### O2 – BackendWorker: một API nhỏ để WebApi gọi

Chạy từ thư mục `Bai8\OpsDemo`:

```powershell
dotnet run --project src/BackendWorker
```

Mở `http://localhost:5100/` để thấy lời chào có MSSV, hoặc `http://localhost:5100/api/work` để xem JSON. Mỗi lần gọi `/api/work`, trường `calls` tăng lên và terminal BackendWorker ghi một dòng log có MSSV.

### O3 – WebApi gọi BackendWorker qua HTTP

Chạy BackendWorker trước, rồi WebApi; mỗi dịch vụ dùng một PowerShell riêng:

```powershell
dotnet run --project src/BackendWorker
dotnet run --project src/WebApi
```

Mở `requests.http` trong VS Code và gửi ca 4. Mong đợi `200 OK` với `student` là `dtc245200599`, cùng thông tin máy WebApi, BackendWorker và thời gian gọi. Dừng BackendWorker rồi gửi lại ca 4 sẽ nhận `503`; chạy lại Backend để khôi phục.

Commit theo hướng dẫn: `Bai8 - O3: WebApi goi Backend (B1).`

### O4 – Cấu hình phân lớp

WebApi đọc `appsettings.json`, sau đó nạp biến môi trường `DEMO_`, rồi nạp lại đối số dòng lệnh để nguồn sau ghi đè nguồn trước. Ca 3 trong `requests.http` gọi `/api/config` để xem giá trị `runMode` đang có hiệu lực.

Dừng WebApi giữa mỗi lần thử:

```powershell
# appsettings.json
dotnet run --project src/WebApi

# Biến môi trường ghi đè appsettings.json
$env:DEMO_RunMode = 'bien-moi-truong'; dotnet run --project src/WebApi

# Đối số dòng lệnh ghi đè biến môi trường
dotnet run --project src/WebApi -- --RunMode=dong-lenh

Remove-Item Env:DEMO_RunMode -ErrorAction SilentlyContinue
```

Ca 3 lần lượt phải trả `appsettings.json`, `bien-moi-truong`, rồi `dong-lenh`. Log khởi động có MSSV, `RunMode` và `BackendUrl`.

### O5 – Health check

BackendWorker cung cấp `GET /health`. WebApi có hai kiểm tra: `/health` chỉ xác nhận tiến trình đang sống, còn `/health/ready` gọi `/health` của Backend để xác nhận có thể xử lý công việc. Gửi ca 1 và 2 trong `requests.http`; lúc hai dịch vụ chạy bình thường, cả hai phải trả `200 Healthy`.

Dừng BackendWorker bằng `Ctrl+C`, rồi gửi ca 1 và 2 lại: ca 1 vẫn `200 Healthy`, ca 2 trả `503 Unhealthy`. Khởi động lại BackendWorker để readiness trở lại Healthy. Đây là bước health check trước Docker; O7 dùng chế độ `--health` trong HEALTHCHECK.

### O6 – BackendWorker đầy đủ: công tắc lỗi, task, worker nền, dừng êm

BackendWorker nay có ba kiểu lỗi mô phỏng (`fail`, `slow`, `lose-reply`), API nhận task có `Idempotency-Key`, API xem danh sách task, và `DemoWorkerService` chạy nền xử lý task mỗi `TaskIntervalSeconds`. Worker ghi log có cấu trúc; khi dừng, nó xử lý nốt task còn lại và ghi log tạm biệt. Thời gian dừng tối đa của host là 8 giây.

Ca 5 trong `requests.http` bật lỗi `fail` cho hai yêu cầu tiếp theo. Gửi ca 5, rồi gửi ca 4 ba lần: hai lần đầu mong đợi `503`, lần thứ ba `200`. Terminal BackendWorker ghi log bật lỗi và từng yêu cầu. Gửi ca 11 để tắt lỗi.

Commit theo PDF: `Bai8 - O6: Backend day du, cong tac loi.`

### O7 – Dockerfile hai giai đoạn

Hai Dockerfile dùng giai đoạn `sdk:10.0` để restore và publish, sau đó chép output sang image runtime `aspnet:10.0`. Mỗi image nghe cổng 8080 nội bộ và tự kiểm tra sức khỏe bằng `dotnet <Service>.dll --health`; chế độ `--health` được thêm từ O5. `.dockerignore` loại `bin`, `obj`, `.vs` và tệp user khỏi build context.

O7 chỉ tạo Dockerfile; bước chạy container bằng Compose nằm ở O8. Chưa chạy Compose ở bước này.

Commit theo PDF: `Bai8 - O7: Dockerfile hai giai doan.`

### O8 – Compose: chạy hai container bằng một lệnh

Tệp `OpsDemo/.env.example` đặt MSSV cho tên project Compose. Tạo `.env` rồi build và chạy:

```powershell
Copy-Item .env.example .env
# Chạy tại Bai8/OpsDemo
docker compose up -d --build
docker compose ps
```

Đợi khoảng 15 giây; `webapi` và `backendworker` cần hiện `(healthy)`. Trong `OpsDemo/requests.http`, gửi ca 3: mong đợi `200 OK`, `student` là `dtc245200599`, `runMode` là `docker-compose`, `backendUrl` là `http://backendworker:8080`. Gửi ca 4 để xác nhận WebApi gọi BackendWorker; hai trường tên máy phải khác nhau. Ca 1 và 2 kiểm tra health/readiness; khi thử lỗi, dùng `docker compose stop backendworker` rồi `docker compose start backendworker`.

Ảnh minh chứng: [B1](anh/B1.png), [B2](anh/B2.png). B2 cho thấy cả hai container healthy và kết quả ca 3.

Dừng hệ thống: `docker compose down`.

Commit theo PDF: `Bai8 - O8: compose.yaml, chay 2 container (B2).`

### O9 – Timeout và retry cho HttpClient

WebApi dùng gói `Microsoft.Extensions.Http.Resilience` 10.11.1. Mỗi lần gọi Backend có timeout 2 giây; tối đa 3 lần retry sau lần gọi đầu, exponential backoff, jitter, và tổng thời gian tối đa 15 giây. Log retry có MSSV, số lần, thời gian chờ và lý do. `BackendNoRetry` vẫn dành riêng cho health check readiness.

```powershell
# Chạy tại Bai8/OpsDemo
docker compose up -d --build
docker compose logs -f webapi
```

Trong `requests.http`, gửi ca 5 rồi ca 6: kết quả ca 6 là `200`, chậm hơn 1 giây và log có `Thu lai lan 1`, `Thu lai lan 2`. Ca 7 rồi ca 8 mô phỏng Backend chậm 3 giây: retry và cuối cùng trả `200`. Ca 9 rồi ca 10 bật 10 lỗi 503: WebApi thử tối đa 4 lần rồi trả `503 Backend khong tra loi`. Ca 11 tắt lỗi. Đã kiểm tra thực tế: ca 6 `200` sau khoảng 2.2 giây, ca 8 `200` sau khoảng 2.4 giây, ca 10 `503` sau khoảng 5.6 giây.

Commit theo PDF: `Bai8 - O9: timeout + retry (B3).`

### O10 – POST /api/jobs và Idempotency-Key

WebApi nhận `POST /api/jobs` với JSON `{ "title": "..." }`, sinh `jobId` bắt đầu từ 4 số cuối MSSV rồi chuyển yêu cầu tới Backend. Nếu request có header `Idempotency-Key`, WebApi chuyển tiếp nguyên khóa đó. Backend lưu khóa và trả lại kết quả cũ nếu request bị gửi lại với cùng khóa.

Trong `OpsDemo/requests.http`, ca 12 bật lỗi mất phản hồi; ca 13 kiểm tra POST không khóa; ca 14 bật lại lỗi; ca 15 kiểm tra POST có khóa; ca 16 xem task Backend; ca 17 thử JSON lỗi; ca 18 tạo job bình thường. Với ca 13 và 15, ghi dự đoán vào ghi chú trước khi gửi. Ca 18 mong đợi `201`, `jobId` mở đầu bằng `0599` và Backend trả `taskNo`.

```powershell
# Chạy tại Bai8/OpsDemo; tắt lỗi giả lập trước nếu cần bằng ca 11
docker compose up -d --build
```

Commit theo PDF: `Bai8 - O10: POST /api/jobs, Idempotency-Key, requests.http 17 ca.`

### O11 – Dừng êm, kill ngay và quan sát

BackendWorker đã cài `StopAsync`: khi nhận SIGTERM, xử lý nốt task đang chờ, ghi log kết thúc rồi thoát; host chờ tối đa 8 giây. Từ `Bai8/OpsDemo`, chạy từng lệnh và quan sát trạng thái/log:

```powershell
docker compose stop backendworker
docker compose logs backendworker
docker compose start backendworker
docker compose kill backendworker
docker compose ps -a
docker compose start backendworker
docker stats
docker images
```

`stop` là dừng êm; log có `Worker dang dung (SIGTERM)` và `Tam biet!`. `kill` dừng tức thời, thường có exit code 137. `docker stats` cho xem CPU/RAM; `docker images` cho xem dung lượng image. Cuối phần, dùng `docker compose down`.

Commit theo PDF: `Bai8 - O11: dung em, quan sat.`

### E1 – Chép code Bài 7 sang EduSubmitCompose

`EduSubmitCompose` chứa bản sao các project trong `Bai7/EventDrivenNotificationSystem`: contracts, Submission.Api, Notification.Api, Grading.Worker, RealtimeClient và Analytics.Worker. MSSV đã đặt là `dtc245200599`. Grading.Worker đọc host RabbitMQ từ `RabbitMq__HostName`, còn hai API đọc `RabbitMq:HostName`; mặc định vẫn là `localhost` khi chạy trực tiếp.

```powershell
cd Bai8/EduSubmitCompose
dotnet build .\EventDrivenNotificationSystem.slnx
```

Build E1 thành công: `0 Warning(s), 0 Error(s)`.

Commit theo PDF: `Bai8 - E1: chep code Bai 7.`

### E2 – Health check cho Submission.Api và Notification.Api

Hai API có endpoint `/health` và chế độ `--health` để Docker healthcheck tự gọi endpoint trong container (image ASP.NET không cài curl). Trang chào của Submission.Api và Notification.Api hiện MSSV cùng tên máy. Worker và realtime client không có health endpoint HTTP.

```powershell
cd Bai8/EduSubmitCompose
dotnet build .\EventDrivenNotificationSystem.slnx
```

Build E2 thành công: `0 Warning(s), 0 Error(s)`.

Commit theo PDF: `Bai8 - E2: them /health cho 2 API.`

### E3 – Dockerfile cho bốn project

`EduSubmitCompose/docker` có Dockerfile nhiều giai đoạn cho Submission.Api, Notification.Api, Grading.Worker và Submission.RealtimeClient. Hai API dùng image `aspnet:10.0`; worker và client dùng `runtime:10.0`. `.dockerignore` bỏ `bin`, `obj`, `.vs` và tệp user khỏi build context.

Build từng image sẽ được thực hiện cùng bước E4/E5 bằng Compose; trước đó solution đã build thành công trên máy.

Commit theo PDF: `Bai8 - E3: 4 Dockerfile.`

### E4 – Compose cho EduSubmit

`EduSubmitCompose/compose.yaml` khai báo RabbitMQ, Submission.Api, Notification.Api, Grading.Worker và RealtimeClient. RabbitMQ có healthcheck thử kết nối cổng; ba dịch vụ .NET đợi RabbitMQ healthy. Các container kết nối qua tên service `rabbitmq`; hai API mở cổng máy thật 5200 và 5300, worker không mở cổng. RealtimeClient nằm trong profile `client`, chỉ chạy khi gọi rõ.

`.env.example` đặt MSSV `dtc245200599`; `.env` local đã tạo và được gitignore. Nếu cần khởi tạo lại, từ `Bai8/EduSubmitCompose` chạy:

```powershell
Copy-Item .env.example .env
docker compose config
docker compose --profile client build
docker compose up -d
docker compose ps
```

Sau đó có thể gọi `http://localhost:5200` và `http://localhost:5300`; RabbitMQ Management ở `http://localhost:15672` (`guest` / `guest`). Dùng `docker compose run --rm realtime-client` để chạy máy khách qua mạng Compose. Dừng hệ thống bằng `docker compose down`. Nếu cổng 5672/5200/5300/15672 đang bị chiếm, dừng stack Bài 7 hoặc OpsDemo trước.

Kiểm tra cấu hình E4: `docker compose config --quiet` thành công và Compose nhận đủ bốn service chạy nền (RabbitMQ, hai API, worker); realtime-client chỉ được kích hoạt theo profile.

Commit theo PDF: `Bai8 - E4: compose.yaml EduSubmit.`

### E5 – Build và chạy EduSubmit bằng Compose

Từ `Bai8/EduSubmitCompose`, build bốn image và khởi động các dịch vụ nền:

```powershell
docker compose --profile client build
docker compose up -d
docker compose ps
```

Kết quả chạy thực tế: bốn image `edusubmit/*:bai8` build thành công; `docker compose ps` có đủ bốn container mang MSSV `dtc245200599`. RabbitMQ và hai API hiện `(healthy)`, Grading.Worker đang `Up` và không mở cổng host. Các cổng được ánh xạ: 5672, 15672, 5200 và 5300.

Ảnh minh chứng E5: `anh/B4.png` (terminal `docker compose ps`).

Commit theo PDF: `Bai8 - E5: chay EduSubmit bang compose (B4).`

### E6 – Chạy máy khách trong container

Khi bốn service E5 đang chạy, dùng lệnh sau trong `Bai8/EduSubmitCompose`:

```powershell
docker compose run --rm realtime-client
```

Client kết nối `submission-api:8080` và `notification-api:8080`, nộp bài rồi chờ SignalR nhận kết quả. Lần chạy E6 vừa kiểm tra đã nhận `submission 59901`, `score=8`; Grading.Worker ghi log chấm bài và Notification.Api ghi log gửi sự kiện SignalR.

Ảnh minh chứng E6: `anh/B5.png`. RabbitMQ Management đang ở `http://localhost:15672` (`guest` / `guest`); mục Connections hiển thị các kết nối RabbitMQ mang MSSV.

Commit theo PDF: `Bai8 - E6: may khach trong container (B5).`
