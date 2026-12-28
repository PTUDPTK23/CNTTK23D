# Bài 8 — Vận hành hệ thống phân tán với Docker Compose

Sinh viên: **Tạ Hoàng Anh — dtc245200117**.

## Tiến độ

Đã hoàn thành Bước 0, O1–O11 của OpsDemo, E1–E7 của EduSubmit, PT1–PT4 và cả BT3/BT4 trong B7. Ảnh B1–B7, PT1a–PT4 đã lưu trong `anh/` và được commit trong commit minh chứng cuối. Code được commit theo từng bước. Hiện EduSubmit chạy với RabbitMQ, Submission.Api, Notification.Api, Grading.Worker và Analytics.Worker.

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

Theo trang 10: ảnh `anh/B1.png` ghi hai terminal chạy BackendWorker và WebApi cùng phản hồi ca 4 (200, đúng MSSV).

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

Đã đối chiếu hai Dockerfile với trang 20–21 và kiểm tra các đường dẫn nguồn, DLL, chế độ --health. Theo tài liệu, O7 chưa build/chạy Docker; compose.yaml và kiểm tra container thuộc O8. O4–O7 không yêu cầu ảnh B riêng. Ảnh B1 đã lưu trong `anh/`.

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

Ảnh `anh/B2.png` ghi `docker compose ps` với hai container healthy mang MSSV và response ca 3 có runMode docker-compose.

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

Ảnh `anh/B3.png` ghi response ca 6 trả 200, elapsedMs > 1000 và log Thu lai lan 1, Thu lai lan 2 có `[dtc245200117]`.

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

OpsDemo đã down khi chuyển sang E5 của EduSubmit. Phần phá thử PT1 (ca 12–15) được thực hiện sau đó; kết quả và giải thích ở Phần 4 bên dưới.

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

E1–E4 không có ảnh B bắt buộc riêng. Code được commit từng bước theo luật.md, đúng tên trong PDF; ảnh B1–B7 và PT1–PT4 được commit sau các commit code theo từng bước. Tên commit:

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

Ảnh `anh/B4.png` ghi trạng thái ban đầu của E5: bốn container mang MSSV, RabbitMQ và hai API healthy, cột PORTS nhìn thấy. B7 bổ sung Analytics.Worker sau đó; Compose hiện có năm service chạy liên tục và realtime-client theo profile.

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

Ảnh `anh/B5.png` ghi client nhận điểm qua SignalR cùng RabbitMQ Management tab Connections, thấy hai tên kết nối có MSSV và node rabbit@rmq-dtc245200117.

### E7 — requests.http EduSubmit

Đã tạo `EduSubmitCompose/requests.http` gồm 9 ca theo trang 42–43, sửa MSSV ở ca 4 và ca 9. B7 bổ sung ca 10 để kiểm tra 503 khi RabbitMQ dừng. Giá trị hiện tại `@id = 11706` khớp ảnh B6; mỗi lần gửi ca 4 cần đổi @id theo mã mới, lưu rồi gửi ca 5–8.

| Ca kiểm tra | Kết quả thực tế |
| --- | --- |
| E7-1 / ca 1–2 | Cả hai API trả 200 Healthy |
| E7-2 / ca 3 | 200, student dtc245200117; machine e4c6f6c8b261 khớp hostname container Notification.Api |
| E7-3 / ca 4 | 202, submissionId 11706, status Processing |
| E7-4 / ca 5 | 200, submissionId 11706, studentId dtc245200117, score 8, status Graded |
| E7-5 / ca 6 | Ca kiểm tra riêng trả 200 Processing trước khi grading event được nhận; đúng thiết kế Bài 7 |
| E7-6 / ca 7 | 404 |
| E7-7 / ca 8 | JSON hỏng trả 400 |

Ở thời điểm E7, ca 9 dành cho PT3 chưa chạy. Sau đó ca 9 đã được dùng trong PT3; ca 10 được thêm cho BT3.

Ảnh `anh/B6.png` ghi response ca 5: 200 OK, status Graded, studentId dtc245200117, submissionId 11706 khớp @id tại lượt chụp.

Các commit E5–E7 dùng đúng tên PDF; code được commit theo bước. Ảnh B4–B6 đã lưu trong `anh/` và được commit cùng bộ ảnh minh chứng cuối.

## Phần 4 — Phá thử

### PT1 — OpsDemo: Backend làm xong nhưng mất phản hồi

Dự đoán ghi trước khi gửi ca 12–16:

| Ca | Dự đoán | Vì sao |
| --- | --- | --- |
| PT1a: ca 12 → 13 → 16 | Backend tạo task rồi trả 500 ở lần đầu. WebApi retry POST và nhận 201 ở lần sau. Danh sách dự kiến có 2 task cùng JobId cho yêu cầu không khóa. | lose-reply là lỗi bỏ sót khi gửi phản hồi (send-omission được mô phỏng bằng HTTP 500); WebApi không biết việc đã làm và gửi lại. Không có khóa để Backend nhận ra yêu cầu trùng. |
| PT1b: ca 14 → 15 → 16 | Backend tạo task rồi trả 500. Lần retry cùng Idempotency-Key trả 200 và replay=true. Chỉ thêm 1 task cho JobId của ca 15, tổng dự kiến 3 task nếu bắt đầu từ kho trống. | Backend lưu kết quả theo Idempotency-Key, trả kết quả cũ thay vì tạo task mới: xử lý lũy đẳng. |

Số lượng trên là dự đoán khi chưa có task từ lượt chạy trước. Cần đếm số task theo từng JobId thực tế, không chỉ nhìn tổng count. Bộ nhớ task và khóa nằm trong RAM nên mất khi Backend khởi động lại.

Kết quả thật của lượt chụp sau khi khởi động lại hai container OpsDemo:

| Ảnh | Kết quả quan sát |
| --- | --- |
| PT1a | Ca 13 trả 201 cho jobId 11701, idempotencyKey rỗng, elapsedMs 326, backend.taskNo 2, replay=false. Log retry lần 1 sau 211 ms vì HTTP 500. Danh sách task có taskNo 1 và 2 cùng jobId 11701, tổng count=2. |
| PT1b | Ca 15 trả 200 cho jobId 11702, khóa dtc245200117-bai-01, elapsedMs 930, backend.taskNo 3, replay=true. Log retry lần 1 sau 922 ms vì HTTP 500. Ca 16 có tổng count=3: job 11701 vẫn có hai task; job 11702 chỉ có một taskNo 3. |

Kết quả khớp dự đoán. lose-reply mô phỏng lỗi bỏ sót khi gửi phản hồi (send-omission): Backend đã thêm task nhưng trả HTTP 500 để giả lập việc mất phản hồi thành công. WebApi gặp 500 nên retry POST. Ở PT1a không có khóa, Backend coi lần retry là một yêu cầu mới nên cùng job 11701 tạo hai task. Ở PT1b, lần retry mang lại cùng Idempotency-Key, Backend tìm thấy kết quả cũ và trả replay=true, không tạo task thứ hai cho job 11702. Vì vậy retry giúp vượt lỗi tạm thời, còn Idempotency-Key làm thao tác tạo task lũy đẳng, tránh làm công việc trùng. Kho khóa trong ví dụ chỉ ở RAM nên không giữ được khả năng chống trùng sau khi Backend khởi động lại.

- `anh/PT1a.png`: response ca 13 và danh sách task ca 16, có thể kèm log WebApi.
- `anh/PT1b.png`: response ca 15 và danh sách task ca 16.

Khi xem response ca 16 trong REST Client, cần giữ response ca 13/15 bằng tab riêng để chụp cả hai; ảnh có MSSV và đồng hồ trên thanh tác vụ.

### PT2 — EduSubmit: dừng Grading.Worker

Dự đoán ghi trước khi dừng worker và nộp bài:

| Thao tác | Dự đoán | Vì sao |
| --- | --- | --- |
| Stop grading-worker; chạy realtime-client với --no-deps | Submission.Api và Notification.Api vẫn chạy. Client kết nối SignalR, nộp bài nhận Processing nhưng hết 15 giây chưa nhận điểm. | Worker dừng nên chưa có thành phần lấy job để chấm và phát submission.graded. --no-deps ngăn Compose tự bật worker trở lại. |
| Gửi thêm ca 4 hai lần | Nếu queue ban đầu trống và không có worker khác, edusubmit.grading.jobs dự kiến Ready=3, Consumers=0. | Một job từ client và hai job từ REST được giữ trong hàng đợi bền, chờ consumer. |
| Start grading-worker | Worker xử lý ba job đang chờ, ghi mã bài/giờ và phát sự kiện. Ready về 0 sau khi xử lý, Notification.Api nhận kết quả. | Đây là lỗi một phần: API và broker còn chạy, hàng đợi tách việc nhận bài khỏi việc chấm. Client đã hết thời gian chờ không tự quay lại nhận thông báo trong lần chạy đó. |

Kết quả thật:

| Ảnh | Kết quả quan sát |
| --- | --- |
| PT2a | Đã stop grading-worker và chạy client với --no-deps. Client nộp bài 11708 lúc 09:46:48, nhận Processing nhưng hết 15 giây chưa có thông báo. Gửi ca 4 thêm hai lần; bài cuối có mã 11710. Queue edusubmit.grading.jobs có Ready=3, Unacked=0, Consumers=0; node rabbit@rmq-dtc245200117. |
| PT2b | Sau start grading-worker, log chấm lần lượt 11708 lúc 09:50:31, 11709 lúc 09:50:33, 11710 lúc 09:50:35; cả ba score=8 và đã phát submission.graded. Queue trên trang quản trị trở về Ready=0, Unacked=0, Total=0. |

Kết quả khớp dự đoán. Đây là lỗi một phần: worker dừng nhưng Submission.Api, Notification.Api và RabbitMQ vẫn chạy; người dùng vẫn nộp bài được và nhận Processing, chỉ chưa có điểm trong thời gian client chờ. Ba job không mất vì nằm trong hàng đợi bền, chưa có consumer lấy và ACK. Khi worker chạy lại, nó xử lý các bài 11708, 11709, 11710 theo thứ tự nhận trong lượt thử, mỗi bài cách nhau khoảng 2 giây rồi phát sự kiện kết quả. Hàng đợi tách việc nhận bài khỏi tốc độ và thời gian hoạt động của worker. Lần client của bài 11708 đã hết hạn và kết thúc nên không tự quay lại nhận điểm; có thể tra kết quả bằng Notification.Api sau khi worker chấm.

- `anh/PT2a.png`: terminal client hết thời gian chờ cùng RabbitMQ tab Queues, hàng edusubmit.grading.jobs có Ready và Consumers.
- `anh/PT2b.png`: log grading-worker sau khi start lại, thấy mã bài và giờ chấm.

### PT3 — EduSubmit: dừng RabbitMQ

Dự đoán ghi trước khi dừng RabbitMQ và gửi ca 9, ca 1. Dự đoán/kiểm tra ở PT3 phản ánh code lúc đó, trước khi làm BT3 ở B7; B7 sau này bổ sung xử lý Failed/503.

| Thao tác | Dự đoán | Vì sao |
| --- | --- | --- |
| Stop rabbitmq; gửi ca 9 | Nộp bài không thành công vì publisher không kết nối được broker. Với code hiện tại chưa bắt lỗi publish, dự kiến API trả 500 thay vì 202. | RabbitMQ là phụ thuộc chung để chuyển job và sự kiện. Không gửi được job thì worker không có bài mới để chấm. |
| Gửi ca 1 và xem compose ps | Submission.Api dự kiến vẫn Up, /health trả 200 Healthy dù không nộp bài được. Cần quan sát trạng thái thực tế của worker và Notification.Api. | /health hiện chỉ kiểm tra tiến trình API, không kiểm tra kết nối RabbitMQ hay khả năng publish. depends_on không bảo đảm phụ thuộc luôn hoạt động sau startup. |
| Start rabbitmq; chờ 25–30 giây rồi nộp bài mới | Publisher mở kết nối mới mỗi lần gửi nên bài mới có thể thành công khi broker nhận kết nối trở lại. Worker/subscriber có tự phục hồi hay thoát phải đối chiếu log và kết quả thật. | Khả năng reconnect phụ thuộc vòng đời tiến trình và cơ chế phục hồi kết nối RabbitMQ.Client; chưa thêm restart policy của bài tập nâng cao. |
| Ca 6 với mã của lượt nộp thất bại | Nếu SubmissionStore đã cấp mã trước khi publish lỗi, trạng thái có thể vẫn Processing dù job chưa vào queue. | API tạo Processing trước await PublishAsync, chưa đánh dấu Failed khi publish thất bại. |

Kết quả thật:

| Ảnh/kiểm tra | Kết quả quan sát |
| --- | --- |
| PT3a | Sau stop rabbitmq, ca 9 trả HTTP 500 Internal Server Error, body rỗng. Ca 1 gọi /health vẫn trả 200 Healthy. compose ps còn grading-worker Up, hai API Up healthy; RabbitMQ dừng nên không xuất hiện trong bảng ps mặc định. |
| PT3b | Sau start rabbitmq và chờ phục hồi, client kết nối SignalR bằng tên service; nộp bài 11712 lúc 09:56:03, nhận Processing; nhận SignalR score=8 lúc 09:56:05. Không cần khởi động lại worker hay hai API trong lượt này. |

Đây là kết quả phá thử PT3 trước khi làm BT3. Sau BT3, khi RabbitMQ tắt, Submission.Api trả 503 và đánh dấu submission Failed thay vì để 500/body rỗng.`r`n`r`nKiểm tra thêm tương đương ca 6: GET /api/submissions/11711 trả 200 với submissionId=11711, status=Processing. Đây là mã đã được cấp trước bài thành công 11712; đối chiếu với thứ tự cấp mã và code CreateProcessingSubmission trước PublishAsync cho thấy trạng thái vẫn được giữ sau lượt publish thất bại. Processing trong API không chứng minh job đã vào RabbitMQ; cần xử lý Failed/503 rõ ràng ở bài tập nâng cao, chưa sửa trong PT3.
Kết quả phù hợp dự đoán lỗi publish: RabbitMQ là phụ thuộc chung cho job và sự kiện, broker dừng khiến POST thất bại mặc dù tiến trình Submission.Api vẫn trả lời health check. /health hiện chỉ kiểm tra liveness, không xác nhận publish được hay broker sẵn sàng. Worker và Notification.Api vẫn Up và luồng bài mới 11712 phục hồi sau khi broker bật lại; lượt quan sát này cho thấy các kết nối/consumer đã phục hồi đủ để chấm và đẩy điểm, không phải phụ thuộc được Compose tự restart. Publisher của Submission.Api tạo kết nối mới cho mỗi lần gửi.

- `anh/PT3a.png`: response ca 9, ca 1 và bảng docker compose ps.
- `anh/PT3b.png`: kết quả nộp bài mới sau khi bật lại RabbitMQ.

### PT4 — EduSubmit: đặt localhost cho worker

Dự đoán ghi trước khi đổi cấu hình:

| Thao tác | Dự đoán | Vì sao |
| --- | --- | --- |
| Đổi riêng grading-worker: RabbitMq__HostName từ rabbitmq thành localhost, rồi compose up -d | Worker không kết nối được RabbitMQ, log có lỗi kết nối và container có thể Exited. Hai API cùng RabbitMQ vẫn chạy. | localhost trong container worker là chính container đó, không phải máy Windows hoặc container RabbitMQ. Worker không có broker ở cổng 5672 của chính nó. |
| Khôi phục rabbitmq rồi compose up -d | Compose tạo lại worker theo cấu hình đúng, worker Up và nghe job trở lại. | Tên service rabbitmq được phân giải tới container broker trong mạng Compose. Bài 7 chạy trên Windows dùng localhost được vì broker đã publish cổng 5672 ra máy thật. |

Kết quả thật: ảnh PT4.png ghi RabbitMq__HostName: localhost trong khối grading-worker và container edusubmit-dtc245200117-grading-worker-1 Exited (139). RabbitMQ, Submission.Api và Notification.Api vẫn Up healthy. Đối chiếu log có BrokerUnreachableException, ConnectFailureException với host 127.0.0.1:5672 và SocketException (111): Connection refused.

Kết quả khớp dự đoán lỗi địa chỉ. localhost trong container worker trỏ về chính worker; ở đó không có RabbitMQ nghe cổng 5672. Bài 7 chạy worker trên Windows dùng localhost được vì Docker publish cổng broker ra máy thật. Trong mạng Compose phải dùng tên service rabbitmq để tới container broker.

Đã khôi phục riêng RabbitMq__HostName của grading-worker về rabbitmq, chạy docker compose up -d: worker được tạo lại, Up và log `[dtc245200117] Grading.Worker dang nghe job va se phat event submission.graded.`. Xác nhận cấu hình bài nộp không còn localhost ở khối worker.

Kết thúc Phần 4: sau khi xác nhận worker đã phục hồi với hostname rabbitmq, đã chạy docker compose down cho EduSubmitCompose và OpsDemo theo hướng dẫn. Các kết quả Up/healthy trong bảng phía trên là trạng thái tại lúc kiểm tra, trước khi down. Ảnh PT1a, PT1b, PT2a, PT2b, PT3a, PT3b và PT4 đã lưu trong `anh/` và được commit trong commit minh chứng cuối.

## Phần 5 — Bài tập B7

Đã làm cả hai gợi ý BT3 và BT4 ở trang 45.

### BT3 — RabbitMQ chưa sẵn sàng hoặc bị tắt

- `Grading.Worker` thử kết nối lại vô hạn với khoảng chờ tăng theo 1, 2, 4, 8 giây và jitter ngẫu nhiên; sau 8 giây giữ mức chờ đó. Khi RabbitMQ tắt rồi worker được khởi động lại, log lượt thử ghi khoảng 1.2, 2.2, 4.0 và 9.9 giây; worker kết nối và bắt đầu nghe queue sau khi broker bật lại.
- Các service trong Compose đặt `restart: on-failure`.
- `Submission.Api` bắt lỗi publish, lưu trạng thái `Failed` cùng lý do, trả HTTP 503 và thông tin lỗi. GET `/api/submissions/{id}` cũng trả `status` và `reason`.
- Thực tế: khi RabbitMQ dừng, lần POST tạo submission 11703 trả 503; GET `/api/submissions/11703` trả `Failed` với lý do `None of the specified endpoints were reachable`. Sau khi RabbitMQ bật lại, Grading.Worker kết nối lại.

### BT4 — Analytics.Worker

- Thêm `docker/Analytics.Worker.Dockerfile` và service `analytics-worker` vào Compose, dùng project có sẵn trong solution, không sửa nghiệp vụ Grading.Worker.
- Analytics.Worker tạo queue `edusubmit.analytics.submission-events` và binding vào exchange `edusubmit.submission.events` cho cả `submission.received` và `submission.graded`.
- Thực tế: submission 11704 được chấm score 8; log Analytics.Worker nhận cả hai loại event. `rabbitmqctl list_bindings` xác nhận hai binding tới queue Analytics.

Ảnh `anh/B7.png` đã lưu. Ảnh thấy kết quả bài 11703 Failed cùng lý do RabbitMQ không reachable, worker retry rồi kết nối lại, Analytics nhận submission.received/submission.graded và hai binding tới `edusubmit.analytics.submission-events`.

Tại thời điểm kiểm tra B7, analytics-worker, grading-worker, hai API và RabbitMQ đều Up; RabbitMQ cùng hai API healthy. B7 đã được commit trong commit code; ảnh B7 được commit cùng bộ ảnh minh chứng cuối.

## Ba câu giải thích theo rubric

### 1. Docker image và container khác nhau thế nào?

Image là gói mẫu gồm ứng dụng và runtime để tạo container; container là một instance đang chạy hoặc đã dừng được tạo từ image. Kết quả lệnh trên máy:

```text
docker images (các image Bài 8)
edusubmit/analytics-worker:bai8      302MB
edusubmit/grading-worker:bai8        302MB
edusubmit/notification-api:bai8      342MB
edusubmit/realtime-client:bai8       303MB
edusubmit/submission-api:bai8        342MB
opsdemo-dtc245200117-backendworker   342MB
opsdemo-dtc245200117-webapi          343MB
rabbitmq:3-management                392MB

docker compose ps (EduSubmit)
edusubmit-dtc245200117-analytics-worker-1          analytics-worker   Up
edusubmit-dtc245200117-grading-worker-1            grading-worker     Up
edusubmit-dtc245200117-notification-api-1          notification-api   Up (healthy)  0.0.0.0:5300->8080/tcp
edusubmit-dtc245200117-rabbitmq-1                  rabbitmq           Up (healthy)  0.0.0.0:5672, 0.0.0.0:15672
edusubmit-dtc245200117-submission-api-1            submission-api     Up (healthy)  0.0.0.0:5200->8080/tcp
```

Image chỉ là artifact đã build; `docker compose ps` cho thấy các container được tạo từ image cùng trạng thái/cổng runtime. Xóa container không đồng nghĩa xóa image; có thể tạo lại container từ image.

### 2. Vì sao Compose dùng `RabbitMq__HostName: rabbitmq`, không dùng `localhost`?

Trong container, `localhost` trỏ về chính container đó. Compose cung cấp DNS nội bộ theo tên service, nên `rabbitmq` phân giải tới container broker. Bằng chứng PT4: khi grading-worker dùng localhost, log báo kết nối `127.0.0.1:5672` bị từ chối và container Exited (139); khi khôi phục `rabbitmq`, worker Up và nghe queue. Bài 7 chạy worker trực tiếp trên Windows nên `localhost` tới cổng RabbitMQ publish ra máy host; địa chỉ ấy không dùng được từ worker container.

### 3. PT1: vì sao một job thành hai task, và Idempotency-Key sửa ra sao?

Đây là lỗi mất phản hồi (lose-reply): Backend đã tạo task nhưng phản hồi đầu bị giả lập thành HTTP 500. WebApi retry POST; không có khóa thì Backend tưởng là yêu cầu mới. Số liệu thật: job 11701 không khóa có hai task, taskNo 1 và 2. Với `Idempotency-Key: dtc245200117-bai-01`, job 11702 chỉ có taskNo 3; lần retry trả 200 với `replay=true`, không tạo task thứ hai. Khóa giúp Backend nhận ra retry của cùng yêu cầu và phát lại kết quả cũ.
