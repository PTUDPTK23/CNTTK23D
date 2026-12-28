# Bài 8 — Vận hành hệ thống phân tán với Docker Compose

Sinh viên: **Tạ Hoàng Anh — dtc245200117**.

## Tiến độ

Đã hoàn thành Bước 0, O1–O11 của OpsDemo và E1–E7 của EduSubmit theo hướng dẫn. B1–B3 đã được chụp trong phiên làm việc; ảnh cần lưu vào thư mục anh. B4–B6 đang chờ chụp. Chưa thực hiện phần phá thử.

## Bước 0 — Kiểm tra máy và image

Máy có .NET 10, Docker Desktop và REST Client. Đã tải đủ `mcr.microsoft.com/dotnet/sdk:10.0`, `mcr.microsoft.com/dotnet/aspnet:10.0`, `mcr.microsoft.com/dotnet/runtime:10.0`, `rabbitmq:3-management`. Dữ liệu Docker lưu ở `E:\DockerData\DockerDesktopWSL`.

## O1 — Solution OpsDemo và MSSV dùng chung

- `OpsDemo/OpsDemo.slnx` gồm đúng hai project web .NET 10: WebApi và BackendWorker.
- Hai project cùng biên dịch `src/Shared/StudentInfo.cs`: MSSV `dtc245200117`, IdBase `11700`, tiền tố log `[dtc245200117]`.
- Launch profile HTTP: WebApi cổng 5000, BackendWorker cổng 5100, không tự mở trình duyệt.
- WebApi có BackendUrl `http://localhost:5100`, RunMode `appsettings.json`. BackendWorker có TaskIntervalSeconds `5` để dùng ở bước sau.
- Có `.gitignore` để bỏ qua bin/obj.

| Ca | Kết quả |
| --- | --- |
| O1-1 | Build thành công, 0 Warning(s), 0 Error(s) |
| O1-2 | Solution gồm hai Project: src/WebApi và src/BackendWorker |

## O2 — BackendWorker

`GET /` trả câu chào có MSSV và tên máy. `GET /api/work` tăng bộ đếm bằng Interlocked, ghi log có cấu trúc và trả student, backend, processId, calls.

| Ca | Kết quả kiểm tra |
| --- | --- |
| O2-1 | Câu chào có `[dtc245200117]`, máy `LAPTOP-2JC3BLB7` |
| O2-2 | Hai lần gọi /api/work có calls lần lượt 1 và 2 |
| O2-3 | Log có `[dtc245200117] Nhan GET /api/work lan ...` |

## O3 — WebApi gọi Backend qua HTTP

WebApi dùng HttpClient có tên Backend, lấy BaseAddress từ BackendUrl và timeout 5 giây. `GET /api/status` gọi Backend /api/work, đo elapsedMs; HttpRequestException hoặc TaskCanceledException được chuyển thành 503.

| Ca | Kết quả kiểm tra |
| --- | --- |
| O3-1 | HTTP 200, student `dtc245200117`, có webapi, elapsedMs và backend; lượt đầu đo 52 ms |
| O3-2 | webapi và backend.backend cùng là `LAPTOP-2JC3BLB7` |
| O3-3 | Tắt Backend: HTTP 503, title `Backend khong tra loi`, detail `Sau 4110 ms. Loi: HttpRequestException` |
| Khôi phục | Bật lại Backend: HTTP 200, elapsedMs 21 |

Kiểm tra tự động dùng cổng tạm 15000/15100 do cổng 5000 đang có ứng dụng khác sử dụng. Cổng mặc định trong project và requests.http vẫn là 5000/5100 theo hướng dẫn. Các tiến trình kiểm tra tạm đã được dừng.

## Chạy tay và chụp B1

Mở hai terminal tại `Bai8\OpsDemo`. Dừng ứng dụng khác đang giữ cổng 5000/5100 trước khi chạy.

Terminal 1:

```powershell
dotnet run --project src/BackendWorker
```

Terminal 2:

```powershell
dotnet run --project src/WebApi
```

Mở `OpsDemo/requests.http`, bấm **Send Request** ở ca 4. Mong đợi HTTP 200 và student `dtc245200117`.

Theo trang 10: chụp **một ảnh** thấy cả hai terminal đang chạy BackendWorker và WebApi, cùng phản hồi ca 4 (200, đúng MSSV). Giữ đồng hồ trên thanh tác vụ, lưu tại `anh/B1.png`. Hiện chưa có ảnh B1.

Thử O3-3: Ctrl+C tại terminal BackendWorker, gửi lại ca 4 để thấy 503; chạy lại BackendWorker và gửi lại để thấy 200 trước khi chụp B1.

## O4 — Cấu hình phân lớp

WebApi nạp biến môi trường tiền tố `DEMO_`, rồi nạp lại đối số dòng lệnh để dòng lệnh có ưu tiên cao nhất. `/api/config` và log khởi động hiển thị cấu hình thực tế.

| Ca | Kết quả chạy |
| --- | --- |
| O4-1 | Không biến môi trường: runMode = appsettings.json |
| O4-2 | DEMO_RunMode=bien-moi-truong: runMode = bien-moi-truong |
| O4-3 | Giữ biến và thêm --RunMode=dong-lenh: runMode = dong-lenh |
| O4-4 | Log khởi động có MSSV, RunMode, BackendUrl và tên máy |

Build: 0 cảnh báo, 0 lỗi. Kiểm tra trên cổng tạm 15000; biến môi trường chỉ đặt trong tiến trình kiểm tra, không thay đổi biến người dùng.

## O5 — Liveness và readiness

Hai project có `/health` và chế độ `--health` tự gọi localhost:8080/health, thoát 0/1 để Docker kiểm tra ở O7. WebApi có `/health/ready` dùng BackendNoRetry, timeout 2 giây, gọi Backend `/health` một lần.

| Ca | Kết quả chạy |
| --- | --- |
| O5-1 | Backend /health: 200 Healthy |
| O5-2 | WebApi /health và /health/ready: cùng 200 Healthy khi Backend chạy |
| O5-3 | Tắt Backend: /health vẫn 200 Healthy; /health/ready trả 503 Unhealthy |
| Khôi phục | Bật lại Backend: /health/ready trở về 200 Healthy |

Build: 0 cảnh báo, 0 lỗi. Kiểm tra trên cổng tạm 15000/15100, cấu hình mặc định vẫn 5000/5100.

## O6 — Backend đầy đủ, công tắc lỗi và dịch vụ nền

Backend có TaskStore, FaultSwitch, DemoWorkerService, các API `/api/tasks`, `/admin/fault`; xử lý task định kỳ 5 giây. Cùng Idempotency-Key trả lại task cũ. StopAsync xử lý nốt task và ghi log dừng; ShutdownTimeout 8 giây. Trạng thái task, khóa lũy đẳng và công tắc lỗi nằm trong RAM.

| Ca | Kết quả chạy |
| --- | --- |
| O6-1 | Log Worker bat dau có MSSV, PID và tên máy |
| O6-2 | Bật fail count=2, gọi WebApi /api/status ba lần: 503, 503, 200 |
| O6-3 | Log BAT loi gia lap: fail x 2 lan (delay 3000 ms) |
| Slow | delayMs=250, /api/work trả 200 sau khoảng 269 ms |
| Lũy đẳng | Cùng khóa: lần đầu 201, lần sau 200 replay=true; chỉ có 1 task |
| Lose-reply | Đã tạo task nhưng trả 500; gửi lại cùng khóa trả 200 replay=true, tổng chỉ tăng thành 2 task |
| Dịch vụ nền | Cả 2 task được đánh dấu done=true và log Xu ly 2 task |
| Tắt lỗi | DELETE /admin/fault trả 204; gọi tiếp /api/work trả 200 |

Build: 0 cảnh báo, 0 lỗi. Kiểm tra dùng cổng tạm 15000/15100. Nhánh StopAsync đã triển khai; kiểm tra SIGTERM trong Docker sẽ thực hiện ở O11 theo hướng dẫn.

## O7 — Dockerfile hai giai đoạn

Mỗi project có Dockerfile, build context là `OpsDemo`. Giai đoạn build dùng SDK 10.0: chép Shared và csproj trước để restore, sau đó chép code và publish Release. Giai đoạn chạy dùng ASP.NET 10.0, chỉ lấy kết quả publish, nghe cổng 8080. HEALTHCHECK gọi `dotnet <Project>.dll --health` mỗi 10 giây, không cần curl. `.dockerignore` loại bin, obj, .vs và *.user khỏi build context.

Đã đối chiếu hai Dockerfile với trang 20–21 và kiểm tra các đường dẫn nguồn, DLL, chế độ --health. Theo tài liệu, O7 chưa build/chạy Docker; compose.yaml và kiểm tra container thuộc O8. O4–O7 không yêu cầu ảnh B riêng. Ảnh B1 của O3 vẫn chờ chụp.

## O8 — Chạy OpsDemo bằng Docker Compose

`.env` chứa MSSV `dtc245200117`. Compose build hai image, WebApi mở cổng 5000, BackendWorker mở 5100; bên trong đều là 8080. WebApi dùng BackendUrl `http://backendworker:8080`, RunMode `docker-compose` và chờ Backend healthy trước khi khởi động. `.env` của bài chỉ chứa MSSV nên được đưa vào Git.

| Ca | Kết quả thực tế |
| --- | --- |
| O8-1 | Build thành công; Backend Healthy trước WebApi Started |
| O8-2 | Hai container opsdemo-dtc245200117-backendworker-1 và opsdemo-dtc245200117-webapi-1 đều healthy |
| O8-3 | /api/config: student dtc245200117, runMode docker-compose, backendUrl http://backendworker:8080 |
| O8-4 | Tên máy WebApi 7c41ec0ca17b khác Backend 8a10105351ea; Backend PID=1 |
| O8-5 | Stop Backend: /health 200 Healthy, /health/ready 503 Unhealthy; WebApi vẫn healthy |
| O8-6 | Start Backend: /health/ready trở về 200 Healthy |

**Chờ chụp B2** tại `anh/B2.png`: một ảnh thấy `docker compose ps` có hai container healthy mang MSSV và response ca 3 có runMode docker-compose. Mở terminal tại OpsDemo, chạy `docker compose ps`; trong requests.http gửi ca 3. Giữ đồng hồ trên thanh tác vụ.

## O9 — Timeout và retry

WebApi dùng Microsoft.Extensions.Http.Resilience 10.11.1: AttemptTimeout 2 giây, TotalRequestTimeout 15 giây, tối đa 3 lần retry ngoài lần đầu, exponential backoff với Delay 1 giây và jitter. OnRetry ghi log có MSSV, số lượt, delay và lý do. BackendNoRetry của readiness vẫn độc lập, không retry.

| Ca | Kết quả thực tế |
| --- | --- |
| O9-1 | fail count=2: người dùng nhận 200 sau 1492 ms, calls=3 |
| O9-2 | Log có Thu lai lan 1, Thu lai lan 2 và delay không cố định |
| O9-3 | slow 3000 ms một lượt: 200 sau 2668 ms, log TimeoutRejectedException |
| O9-4 | fail count=10: 503 sau 2966 ms, log đủ lần retry 1, 2, 3 |
| O9-5 | DELETE /admin/fault trả 204 |

Build .NET: 0 cảnh báo, 0 lỗi. Đã build lại container và kiểm tra qua cổng 5000/5100. Thời gian có jitter nên khác số mẫu trong tài liệu.

**Chờ chụp B3** tại `anh/B3.png`: chạy `docker compose logs -f webapi`, gửi ca 5 rồi ca 6. Một ảnh cần thấy response ca 6 trả 200, elapsedMs > 1000, và log Thu lai lan 1, Thu lai lan 2 có `[dtc245200117]`. Giữ đồng hồ trên thanh tác vụ. Sau đó gửi ca 11 để tắt lỗi.

## O10 — POST /api/jobs và bộ request đầy đủ

WebApi sinh jobId từ StudentInfo.IdBase, gửi JSON BackendTask qua client có retry, chuyển tiếp Idempotency-Key nếu có và trả mã HTTP Backend cùng thông tin phản hồi. requests.http có 18 ca; khóa mẫu đã đổi thành `dtc245200117-bai-01`.

| Ca | Kết quả thực tế |
| --- | --- |
| O10-1 / ca 18 | 201, student dtc245200117, jobId 11701; Backend taskNo=1, jobId=11701, replay=false; elapsedMs=92 |
| O10-2 / ca 16 | 200, count=1; task chuyển từ done=false sang done=true sau lượt xử lý nền |
| O10-3 / ca 17 | JSON hỏng trả 400 |

Build: 0 cảnh báo, 0 lỗi; đã build lại image và chạy kiểm tra bằng Compose. Chưa gửi ca 12–15: các ca này dành cho phần phá thử PT1, cần ghi dự đoán trước khi thực hiện. Mã job và bộ nhớ task đặt lại khi tiến trình tương ứng khởi động lại.

## O11 — Dừng êm, giết ngay và quan sát

Đã thực hiện trên hai container OpsDemo, không thao tác phần EduSubmit.

| Ca | Kết quả thực tế |
| --- | --- |
| O11-1 | docker compose stop backendworker: Exited (0); StopAsync xử lý nốt 1 task, log `Worker dang dung (SIGTERM)... xu ly not 1 task, da xu ly 1 task. Tam biet!` |
| O11-2 | docker compose kill backendworker: Exited (137) |
| O11-3 | docker stats --no-stream: Backend 23.89 MiB, WebApi 33.97 MiB tại thời điểm đo |
| O11-4 | Image WebApi 343351881 bytes (~343 MB), Backend 341903133 bytes (~342 MB); SDK 1302612972 bytes (~1.3 GB) |
| Khôi phục | Start Backend; cả hai container trở về healthy |

SIGTERM cho ứng dụng cơ hội gọi StopAsync, xử lý nốt và ghi log trước khi thoát. SIGKILL kết thúc ngay, không bảo đảm xử lý nốt hay ghi log. Bộ nhớ task không bền, mất khi Backend khởi động lại.

Các lệnh quan sát, chạy trong `Bai8\OpsDemo`:

```powershell
docker compose ps
docker compose ps -a
docker compose logs -f webapi
docker compose logs backendworker
docker stats --no-stream
docker images
```

Lặp lại phép thử O11 khi cần:

```powershell
docker compose stop backendworker
docker compose logs backendworker
docker compose start backendworker
# Chờ Backend khởi động rồi mới thực hiện lần thử tiếp theo.
docker compose kill backendworker
docker compose ps -a
docker compose start backendworker
```

OpsDemo đã down khi chuyển sang E5 của EduSubmit. Phần phá thử PT1 (ca 12–15) chưa thực hiện; khi làm PT1 cần up lại OpsDemo. Phần 3 EduSubmit được ghi ở mục bên dưới.

## Phần 3 — EduSubmit trong Docker Compose: E1–E7

### E1 — Chép code Bài 7

Đã chép `src`, `EventDrivenNotificationSystem.slnx` và `.gitignore` từ Bài 7 vào `EduSubmitCompose`, bỏ bin/obj và nhật ký runtime. Giữ cả Analytics.Worker của bài tập cộng điểm Bài 7 trong solution; Compose ở E4 chỉ khai báo các dịch vụ bắt buộc trong hướng dẫn.

Đã xác nhận MSSV `dtc245200117`; Grading.Worker đọc đúng biến `RabbitMq__HostName`, hai API đọc cấu hình `RabbitMq:HostName`. Build E1: 0 Warning(s), 0 Error(s).

### E2 — Health check cho hai API

Submission.Api và Notification.Api có chế độ `--health` gọi localhost:8080/health với timeout 3 giây và trả mã 0/1; thêm AddHealthChecks, MapHealthChecks và return 0 sau app.Run. Trang chào Submission.Api ghi Bài 8, MSSV và tên máy; Notification.Api thêm trường machine.

Build E2: 0 Warning(s), 0 Error(s). Worker và máy khách giữ nguyên nghiệp vụ Bài 7. Ở thời điểm E2 chỉ build; health runtime đã được xác nhận ở E5 và E7 bên dưới.

### E3 — Bốn Dockerfile

Tạo `EduSubmitCompose/docker/Submission.Api.Dockerfile`, `Notification.Api.Dockerfile`, `Grading.Worker.Dockerfile`, `Submission.RealtimeClient.Dockerfile`. Build context là EduSubmitCompose; cả bốn chép EduSubmit.Contracts trước khi restore và dùng SDK 10.0 để publish. Hai API chạy ASP.NET 10.0, nghe cổng 8080 và có HEALTHCHECK với start-period 15 giây. Worker và client chạy .NET Runtime 10.0, không có health check HTTP. `.dockerignore` loại bin/obj, tệp IDE và nhật ký notifications.jsonl.

Ở E3 đã kiểm tra các đường dẫn csproj, DLL, image nền và lệnh health. Bốn image đã được build thành công ở E5.

### E4 — Compose EduSubmit

`.env` chứa MSSV `dtc245200117`, khớp StudentInfo.cs. Compose có project name `edusubmit-dtc245200117`, RabbitMQ hostname `rmq-dtc245200117`; các cổng host là 5672/15672 cho RabbitMQ, 5200 cho Submission.Api, 5300 cho Notification.Api.

RabbitMQ kiểm tra bằng check_port_connectivity. Submission.Api, Notification.Api và Grading.Worker chờ RabbitMQ healthy, nhận RabbitMq__HostName=rabbitmq. Worker không mở cổng host. Realtime client thuộc profile client, nhận hai URL nội bộ http://submission-api:8080 và http://notification-api:8080.

Ở E4, `docker compose config --quiet` và cấu hình có profile client đều hợp lệ; đã kiểm tra đủ năm service, phụ thuộc, hostname và hai URL. Build/up được kiểm tra ở E5, RealtimeClient ở E6.

E1–E4 không có ảnh B bắt buộc riêng. Code được commit từng bước theo luật.md, đúng tên trong PDF; ảnh đã chụp chờ lệnh riêng trước khi commit. Chưa push. Tên commit:

```text
Bai8 - E1: chep code Bai 7
Bai8 - E2: them /health cho 2 API
Bai8 - E3: 4 Dockerfile
Bai8 - E4: compose.yaml EduSubmit
```

### E5 — Build và chạy EduSubmit bằng Compose

Đã down OpsDemo, dừng RabbitMQ chạy tay `edusubmit-rabbitmq` để nhường cổng 5672/15672 (giữ container cũ cùng dữ liệu), sau đó chạy trong EduSubmitCompose:

```powershell
docker compose --profile client build
docker compose up -d
docker compose ps
```

| Ca | Kết quả thực tế |
| --- | --- |
| E5-1 | Build thành công cả bốn image edusubmit/submission-api:bai8, notification-api:bai8, grading-worker:bai8, realtime-client:bai8 |
| E5-2 | Bốn container edusubmit-dtc245200117-* running; RabbitMQ và hai API healthy, worker Up; các cổng 5672, 15672, 5200, 5300 đúng cấu hình |
| Kiểm tra thêm | Hai API /health đều trả 200 Healthy |

**Chờ chụp B4** tại `anh/B4.png`: terminal `docker compose ps` thấy bốn container mang MSSV, ba healthy và cột PORTS. Có thể phóng to terminal, giảm cỡ chữ để bảng dễ đọc; giữ đồng hồ trên thanh tác vụ.

### E6 — Máy khách chạy trong container

Đã chạy:

```powershell
docker compose run --rm realtime-client
```

| Ca | Kết quả thực tế |
| --- | --- |
| E6-1 | Kết nối http://notification-api:8080/hubs/submissions; log container nộp submission 11701 lúc 09:29:11, Processing; vào nhóm submission:11701; nhận SignalR score=8 lúc 09:29:13 |
| E6-2 | Trang quản trị RabbitMQ/API quản trị xác nhận node rabbit@rmq-dtc245200117 |
| E6-3 | Connections có Grading.Worker-dtc245200117 và Notification.Api-dtc245200117 |

Giờ trong container có thể khác giờ Windows; khoảng thời gian của lượt này là 2 giây. Client chạy xong tự xóa container nhờ --rm.

**Chờ chụp B5** tại `anh/B5.png`: chạy lại lệnh client trong terminal; bên cạnh mở http://localhost:15672 (guest/guest), tab Connections, thấy hai tên kết nối có MSSV và node rabbit@rmq-dtc245200117 ở góc phải. Chụp cùng log client đã nhận điểm và đồng hồ máy. Mã bài sẽ tăng theo số lần gửi.

### E7 — requests.http EduSubmit

Đã tạo `EduSubmitCompose/requests.http` gồm 9 ca theo trang 42–43, sửa MSSV ở ca 4 và ca 9. `@id = 11702` khớp lượt chạy kiểm tra; mỗi lần gửi ca 4 cần đổi @id theo mã mới, lưu rồi gửi ca 5–8.

| Ca kiểm tra | Kết quả thực tế |
| --- | --- |
| E7-1 / ca 1–2 | Cả hai API trả 200 Healthy |
| E7-2 / ca 3 | 200, student dtc245200117; machine e4c6f6c8b261 khớp hostname container Notification.Api |
| E7-3 / ca 4 | 202, submissionId 11702, status Processing |
| E7-4 / ca 5 | 200, submissionId 11702, studentId dtc245200117, score 8, status Graded |
| E7-5 / ca 6 | 200, submissionId 11702, status Processing, đúng thiết kế Bài 7 |
| E7-6 / ca 7 | 404 |
| E7-7 / ca 8 | JSON hỏng trả 400 |

Ca 9 dành cho PT3, chưa chạy. Giữ hệ thống EduSubmit đang chạy, các phần phá thử chưa thực hiện.

**Chờ chụp B6** tại `anh/B6.png`: VS Code mở `EduSubmitCompose/requests.http` bên trái, response ca 5 bên phải; cần thấy 200 OK, status Graded, studentId dtc245200117 và mã bài khớp @id. Nếu gửi thêm ca 4, đổi @id và chờ khoảng 2 giây trước khi gửi ca 5. Giữ đồng hồ trên thanh tác vụ.

Các commit E5–E7 dùng đúng tên PDF; phần code/kết quả được commit theo bước, phần ảnh B4–B6 chờ lệnh commit riêng. Chưa push.
