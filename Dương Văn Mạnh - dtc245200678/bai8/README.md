# Bài 8 – Vận hành hệ thống phân tán: nhiều tiến trình, Docker Compose, quan sát và xử lý lỗi

- **Sinh viên:** Dương Văn Mạnh
- **MSSV:** `dtc245200678`
- **4 số cuối MSSV:** `0678` → `IdBase = 67800` (mã job / bài nộp bắt đầu từ `67801`)
- **RabbitMQ Node:** `rabbit@rmq-dtc245200678`

---

## 1. Cấu trúc thư mục

- `OpsDemo/` (Phần 2):
  - `OpsDemo.slnx`, `compose.yaml`, `.env` (`MSSV=dtc245200678`), `.dockerignore`, `.gitignore`, `requests.http` (18 ca kiểm thử).
  - `src/Shared/StudentInfo.cs`: Hằng số `Mssv = "dtc245200678"`, `IdBase`, `Tag`.
  - `src/WebApi` (cổng máy thật `5000` → container `8080`): Cấu hình phân lớp (`appsettings.json` → `DEMO_*` → dòng lệnh), `/health` & `/health/ready`, `HttpClient` `"Backend"` dùng `AddStandardResilienceHandler` (timeout mỗi lần thử `2s`, tổng `15s`, `MaxRetryAttempts = 3`, backoff `Exponential` + `UseJitter = true`), `POST /api/jobs` chuyển tiếp header `Idempotency-Key`.
  - `src/BackendWorker` (cổng máy thật `5100` → container `8080`): `/health`, `/api/work`, `POST /api/tasks` (chống trùng theo `Idempotency-Key`), `GET /api/tasks`, công tắc lỗi `/admin/fault` (`fail`, `slow`, `lose-reply`), `DemoWorkerService` xử lý nền mỗi `5s` và dừng êm trong `StopAsync` (`ShutdownTimeout = 8s`).
- `EduSubmitCompose/` (Phần 3 & Phần 5):
  - `EventDrivenNotificationSystem.slnx`, `compose.yaml`, `.env` (`MSSV=dtc245200678`), `.dockerignore`, `.gitignore`, `requests.http` (9 ca kiểm thử).
  - `docker/`: `Submission.Api.Dockerfile`, `Notification.Api.Dockerfile`, `Grading.Worker.Dockerfile`, `Submission.RealtimeClient.Dockerfile`, `Analytics.Worker.Dockerfile` (BT4).
  - `src/`: `EduSubmit.Contracts`, `Submission.Api` (`5200:8080`), `Notification.Api` (`5300:8080`), `Grading.Worker`, `Analytics.Worker` (BT4), `Submission.RealtimeClient` (profile `client`).
- `anh/`: Thư mục chứa ảnh chụp nộp bài (`B1.png`–`B7.png`, `PT1a.png`, `PT1b.png`, `PT2a.png`, `PT2b.png`, `PT3a.png`, `PT3b.png`, `PT4.png`).

---

## 2. Hướng dẫn chạy nhanh

### Chạy `OpsDemo` bằng Docker Compose
```powershell
cd OpsDemo
docker compose up -d --build
docker compose ps
docker compose logs -f webapi
# Dừng và dọn container:
docker compose down
```

### Chạy `EduSubmitCompose` bằng Docker Compose
```powershell
cd EduSubmitCompose
docker compose --profile client build
docker compose up -d
docker compose ps
# Chạy máy khách realtime-client trong container:
docker compose run --rm realtime-client
# Dừng và dọn container:
docker compose down
```
Trang quản trị RabbitMQ: `http://localhost:15672` (`guest` / `guest`).

---

## 3. Kết quả kiểm thử Phần 2 (`OpsDemo`) và Phần 3 (`EduSubmitCompose`)

### Phần 2 – `OpsDemo` (O1–O11)
- **O2–O3 (chạy tay `dotnet run`):** `BackendWorker` (`:5100`) và `WebApi` (`:5000`) chạy trên cùng máy `DESKTOP-ID5V9C9`. `GET /api/status` trả `200` (`elapsedMs: 72`); khi tắt `BackendWorker`, `WebApi` vẫn sống và trả `503` (`"Backend khong tra loi"`, `HttpRequestException`).
- **O4 (cấu hình phân lớp):**
  - Mặc định: `"runMode":"appsettings.json"`.
  - Đặt `$env:DEMO_RunMode="bien-moi-truong"`: `"runMode":"bien-moi-truong"`.
  - Thêm `--RunMode=dong-lenh`: `"runMode":"dong-lenh"`, log khởi động `[dtc245200678] WebApi khoi dong. RunMode=dong-lenh, BackendUrl=http://localhost:5100, May=DESKTOP-ID5V9C9`.
- **O5 (health check):** Khi `BackendWorker` tắt, `GET /health` vẫn trả `200 Healthy` (tiến trình còn sống), còn `GET /health/ready` trả `503 Unhealthy` (không gọi được phụ thuộc).
- **O6 (công tắc lỗi trước khi có retry):** Bật `fail x 2` (Ca 5), gọi Ca 4 ba lần → 2 lần đầu `503`, lần 3 `200`.
- **O8 (`compose.yaml`):** `opsdemo-dtc245200678-backendworker-1` (`c64f0a41687f`) và `opsdemo-dtc245200678-webapi-1` (`a95a495e0fd9`) đều `Up (healthy)`. `GET /api/config` có `"runMode":"docker-compose"`, `"backendUrl":"http://backendworker:8080"`.
- **O9 (timeout + retry):**
  - Ca 5 (`fail x 2`) + Ca 6: vẫn `200 OK` sau `1890 ms`, log `webapi`: `Thu lai lan 1 sau 861 ms. Ly do: HTTP 503` và `Thu lai lan 2 sau 931 ms. Ly do: HTTP 503`.
  - Ca 7 (`slow x 1`, `3000 ms`) + Ca 8: vẫn `200 OK` sau `2908 ms`, log `webapi`: `Thu lai lan 1 sau 877 ms. Ly do: TimeoutRejectedException`.
  - Ca 9 (`fail x 10`) + Ca 10: thử đủ 4 lần (1 lần đầu + 3 lần thử lại), trả `503` `"Da thu toi da 4 lan trong 3020 ms. Loi cuoi: HttpRequestException"`.
- **O10 (`POST /api/jobs`):** Ca 18 tạo `jobId: 67801` (`201 Created`, `taskNo: 1`), sau `6s` Ca 16 hiển thị `"done":true`; Ca 17 (JSON hỏng) trả `400 Bad Request`.
- **O11 (dừng êm / giết ngay / thống kê):**
  - `docker compose stop backendworker`: `StopAsync` ghi log `[dtc245200678] Worker dang dung (SIGTERM)... xu ly not 3 task, da xu ly 4 task. Tam biet!`
  - `docker compose kill backendworker`: container thoát ngay với mã `Exited (137)`.
  - `docker stats --no-stream`: `webapi-1` dùng `31.3MiB`, `backendworker-1` dùng `18.2MiB`.
  - `docker images`: `opsdemo-dtc245200678-webapi` `343MB`, `opsdemo-dtc245200678-backendworker` `342MB` (so với `sdk:10.0` `1.3GB`).

### Phần 3 – `EduSubmitCompose` (E1–E7)
- **E5:** `docker compose ps` hiển thị 4 container `edusubmit-dtc245200678-*` đều `Up` (`rabbitmq`, `submission-api`, `notification-api` đạt `(healthy)`).
- **E6 (`realtime-client`):** Kết nối `http://notification-api:8080/hubs/submissions`, nộp `submission 67801` (`status=Processing`), sau 2 giây nhận SignalR `score=8`. Trên RabbitMQ: node `rabbit@rmq-dtc245200678`, connections có `Grading.Worker-dtc245200678` và `Notification.Api-dtc245200678`.
- **E7 (`requests.http`):** Ca 1 & Ca 2 `200 Healthy`; Ca 3 `machine: "d23647b4790e"` (mã container); Ca 4 `202 Processing` (`submissionId: 67802`); Ca 5 `200 Graded` (`score: 8`); Ca 6 vẫn `200 Processing` (đúng thiết kế Bài 7); Ca 7 `404`; Ca 8 `400`.

---

## 4. Phần 4 – Phá thử PT1–PT4

| Ca | Dự đoán (trước khi chạy) | Kết quả thật | Giải thích |
| --- | --- | --- | --- |
| **PT1a** (`OpsDemo`, `lose-reply` + `POST /api/jobs` **không có** `Idempotency-Key`, Ca 12→13→16) | `BackendWorker` sẽ xử lý xong task đầu tiên rồi trả `500`. `WebApi` mặc định retry cả `POST` nên sẽ gửi lại yêu cầu lần thứ 2; vì không có `Idempotency-Key`, `BackendWorker` không nhận ra yêu cầu lặp và sẽ tạo ra **2 task giống nhau** cho cùng một `jobId`. | - Ca 13 trả `201 Created` (`jobId: 67802`, `elapsedMs: 1066 ms`, `backend.taskNo: 3`, `replay: false`).<br>- Log `webapi`: `Thu lai lan 1 sau 1055 ms. Ly do: HTTP 500`.<br>- Log `backendworker`: xử lý `task #2` (`job=67802`) → `GIA LAP MAT PHAN HOI (tra 500)` → nhận lại `job=67802` → tạo tiếp `task #3`.<br>- Ca 16 (`GET /api/tasks`): có **2 task trùng nhau** (`taskNo: 2` và `taskNo: 3`) cùng `jobId: 67802`. | Đây là dạng lỗi **bỏ sót khi gửi (send-omission)**: Backend đã xử lý xong nhưng phản hồi bị mất (trả `500`). `StandardResilienceHandler` của `WebApi` retry mọi phương thức kể cả `POST`, khiến yêu cầu không an toàn bị thực thi **2 lần** tạo dữ liệu trùng lặp. |
| **PT1b** (`OpsDemo`, `lose-reply` + `POST /api/jobs` **có** `Idempotency-Key: dtc245200678-bai-01`, Ca 14→15→16) | `BackendWorker` xử lý task ở lần gửi đầu rồi trả `500`. `WebApi` retry và chuyển tiếp nguyên header `Idempotency-Key`. `TaskStore` nhận ra khóa đã tồn tại nên trả lại kết quả cũ mà **không tạo thêm task mới**. | - Ca 15 trả `200 OK` (`jobId: 67803`, `idempotencyKey: "dtc245200678-bai-01"`, `elapsedMs: 837 ms`, `backend.taskNo: 4`, `replay: true`).<br>- Log `webapi`: `Thu lai lan 1 sau 825 ms. Ly do: HTTP 500`.<br>- Log `backendworker`: xử lý `task #4` → giả lập mất phản hồi (`500`) → lần thử lại in `(TRUNG KHOA - tra lai ket qua cu)`.<br>- Ca 16 (`GET /api/tasks`): chỉ có **đúng 1 task** (`taskNo: 4`) cho `jobId: 67803`. | Nhờ header `Idempotency-Key` được `WebApi` chuyển tiếp và `TaskStore` lưu bảng ánh xạ theo khóa, thao tác `POST` đạt tính **lũy đẳng (idempotency)**: gửi lại nhiều lần vẫn cho cùng một kết quả (`replay: true`) và không sinh bản ghi trùng. |
| **PT2** (`EduSubmit`, dừng `grading-worker`, chạy `realtime-client --no-deps`, gửi Ca 4 thêm 2 lần, rồi `start grading-worker`) | `Submission.Api`, `Notification.Api` và `RabbitMQ` vẫn hoạt động bình thường. Người dùng nộp bài vẫn nhận `202 Processing`, nhưng `realtime-client` sẽ hết giờ sau 15 giây vì không có worker chấm. Các bài nộp sẽ nằm chờ trong hàng đợi bền `edusubmit.grading.jobs` (`Ready = 3`, `Consumers = 0`), không bị mất; khi bật lại `grading-worker` thì worker sẽ chấm lần lượt cả 3 bài. | - `realtime-client --no-deps`: nộp `67803` (`status=Processing`), sau 15 giây in `Qua thoi gian cho thong bao SubmissionGraded.`<br>- Ca 4 thêm 2 lần trả `202 Processing` cho `67804` và `67805`.<br>- Hàng đợi `edusubmit.grading.jobs`: `durable: True`, `messages_ready: 3`, `consumers: 0`.<br>- Khi `start grading-worker`, worker chấm đúng thứ tự FIFO cách nhau 2 giây: `67803` (`09:07:25`), `67804` (`09:07:27`), `67805` (`09:07:29`), và `Notification.Api` nhận đủ cả 3 sự kiện. | Minh họa **lỗi một phần (partial failure)**: worker chết nhưng API nhận bài và RabbitMQ vẫn chạy; người dùng vẫn nộp được bài và chỉ bị chậm khâu chấm. Nhờ **hàng đợi bền (`durable: true`)**, 3 bài nộp không bị mất mà được lưu lại để worker xử lý tiếp theo đúng thứ tự khi phục hồi. |
| **PT3** (`EduSubmit`, dừng `rabbitmq`, gửi Ca 9 và Ca 1, sau đó bật lại `rabbitmq`) | `Submission.Api` và `Notification.Api` vẫn sống (`/health` vẫn `200 Healthy`) nhưng Ca 9 (`POST /api/submissions`) sẽ lỗi `500` vì không kết nối được RabbitMQ. Khi bật lại `rabbitmq`, `RabbitMQ.Client` v7 tự khôi phục kết nối nên bài nộp mới hoạt động lại bình thường; còn bài nộp ở bước 2 vẫn kẹt ở `Processing` vì trạng thái đã ghi vào bộ nhớ trước khi publish thất bại. | - `docker compose ps -a`: `rabbitmq-1` ở trạng thái `Exited (0)`; `submission-api-1`, `notification-api-1` vẫn `Up (healthy)`, `grading-worker-1` vẫn `Up`.<br>- Ca 9 trả `500`, Ca 1 (`GET /health`) trả `200 Healthy`.<br>- Sau khi `start rabbitmq` (~28s): `realtime-client` nộp `67807` và nhận `score=8` bình thường.<br>- Ca 6 với mã bài nộp lúc RabbitMQ tắt (`67806`): vẫn trả `{"submissionId":67806,"status":"Processing"}`. | RabbitMQ là **phụ thuộc chung** của cả luồng bất đồng bộ. Endpoint `/health` chỉ kiểm tra tiến trình web còn sống (liveness), không kiểm tra kết nối RabbitMQ (readiness) nên vẫn báo `Healthy`. Nhờ cơ chế tự khôi phục kết nối mặc định của `RabbitMQ.Client` v7, `Grading.Worker` và `Notification.Api` tự nối lại khi RabbitMQ lên; riêng bài `67806` bị kẹt `Processing` do lỗi khi publish chưa được xử lý (được khắc phục ở **BT3**). |
| **PT4** (`EduSubmit`, sửa `RabbitMq__HostName` của `grading-worker` thành `localhost`, rồi sửa lại `rabbitmq`) | Trong container Linux, `localhost` (`127.0.0.1`) trỏ về chính container `grading-worker` chứ không phải container `rabbitmq`. Do đó `grading-worker` sẽ không kết nối được cổng `5672` và bị văng exception thoát ngay; khi sửa lại tên service `rabbitmq`, worker sẽ chạy lại bình thường. | - `docker compose ps -a`: `edusubmit-dtc245200678-grading-worker-1` thoát với trạng thái `Exited (139)` (lỗi).<br>- Log `grading-worker`: `BrokerUnreachableException` → `ConnectFailureException: Connection failed, host 127.0.0.1:5672` → `SocketException (111): Connection refused`.<br>- Sau khi sửa lại `RabbitMq__HostName: rabbitmq` và `docker compose up -d`: `grading-worker-1` chạy lại ổn định (`Up`). | Ở Bài 7, mọi tiến trình chạy trực tiếp trên máy thật nên cùng chia sẻ `127.0.0.1` (`localhost`). Trong Docker Compose, mỗi container là một máy độc lập có IP riêng, nên `localhost` chỉ là chính container đó; các container phải gọi nhau qua **tên service** (`rabbitmq`) do DNS nội bộ của Compose phân giải. |

---

## 5. Phần 5 – Bài tập cộng điểm (BT3, BT4)

### BT3 – Chịu lỗi khi RabbitMQ chưa sẵn sàng hoặc bị tắt
- **`Grading.Worker` (`src/Grading.Worker/Program.cs`):** Bổ sung `ConnectWithRetryAsync` thử lại tối đa 4 lần khi kết nối RabbitMQ ban đầu thất bại với độ trễ tăng dần (`1s, 2s, 4s, 8s`) cộng jitter ngẫu nhiên (`±200 ms`).
  - Thử nghiệm khởi động `grading-worker` trước `rabbitmq` (`docker compose up -d --no-deps --force-recreate grading-worker` khi RabbitMQ tắt, rồi `start rabbitmq` sau 4 giây):
    ```text
    [dtc245200678] [09:13:23] Ket noi RabbitMQ (rabbitmq) that bai. Thu lai lan 1 sau 1033 ms. Ly do: BrokerUnreachableException
    [dtc245200678] [09:13:24] Ket noi RabbitMQ (rabbitmq) that bai. Thu lai lan 2 sau 1816 ms. Ly do: BrokerUnreachableException
    [dtc245200678] [09:13:26] Ket noi RabbitMQ (rabbitmq) that bai. Thu lai lan 3 sau 3986 ms. Ly do: BrokerUnreachableException
    [dtc245200678] [09:13:30] Ket noi RabbitMQ (rabbitmq) that bai. Thu lai lan 4 sau 8163 ms. Ly do: BrokerUnreachableException
    [dtc245200678] Grading.Worker dang nghe job va se phat event submission.graded.
    ```
- **`compose.yaml`:** Bổ sung `restart: on-failure` cho `rabbitmq`, `submission-api`, `notification-api`, `grading-worker`, `analytics-worker` để Docker tự khởi động lại nếu tiến trình thoát vì lỗi.
- **`Submission.Api` (`src/Submission.Api/Program.cs`):** Bắt ngoại lệ khi publish lên RabbitMQ, gọi `store.MarkFailed(submissionId)` và trả `503 Service Unavailable` kèm lý do rõ ràng.
  - Thử nghiệm khi dừng RabbitMQ (`docker compose stop rabbitmq`):
    - `POST /api/submissions` trả `503`: `"Bai nop 67802 da duoc danh dau Failed. Loi: BrokerUnreachableException: None of the specified endpoints were reachable"`.
    - `GET /api/submissions/67802` trả `{"submissionId":67802,"status":"Failed"}` (không còn treo ở `Processing`).

### BT4 – Đưa `Analytics.Worker` vào Docker Compose
- Tạo `EduSubmitCompose/docker/Analytics.Worker.Dockerfile` (dựa trên `Grading.Worker.Dockerfile`, đổi sang `Analytics.Worker`, không sửa `Grading.Worker`).
- Thêm service `analytics-worker` (`image: edusubmit/analytics-worker:bai8`, `RabbitMq__HostName: rabbitmq`, `depends_on: rabbitmq: condition: service_healthy`, `restart: on-failure`) vào `EduSubmitCompose/compose.yaml`.
- Kiểm thử chạy `realtime-client` (`67801`):
  - Log `analytics-worker-1` nhận đủ cả hai sự kiện (`da nhan 1 bai, da cham 0 bai` → `da nhan 1 bai, da cham 1 bai`).
  - Bindings trên exchange `edusubmit.submission.events`:
    - `edusubmit.analytics.submission-events` (`submission.received`, `submission.graded`)
    - `edusubmit.notifications.submission-graded` (`submission.graded`)

---

## 6. Danh sách ảnh chụp nộp bài (`anh/`)
Nếu cần nộp bộ ảnh màn hình (chụp cửa sổ Terminal / VS Code / trình duyệt kèm thanh tác vụ có đồng hồ), lưu vào thư mục `anh/` với đúng tên:
- `B1.png` (O3): 2 terminal `dotnet run` (`BackendWorker`, `WebApi`) và phản hồi Ca 4 (`200`, `"student":"dtc245200678"`).
- `B2.png` (O8): `docker compose ps` thấy 2 container `(healthy)` tên `opsdemo-dtc245200678-*` và phản hồi Ca 3 có `"runMode":"docker-compose"`.
- `B3.png` (O9): Phản hồi Ca 6 (`200`, `elapsedMs > 1000`) và terminal `docker compose logs -f webapi` có `Thu lai lan 1`, `Thu lai lan 2` mang `[dtc245200678]`.
- `B4.png` (E5): `docker compose ps` thấy các container `edusubmit-dtc245200678-*`, `PORTS`.
- `B5.png` (E6): `docker compose run --rm realtime-client` nhận điểm và tab `Connections` trên RabbitMQ (`rabbit@rmq-dtc245200678`).
- `B6.png` (E7): VS Code với `requests.http` bên trái và phản hồi Ca 5 (`200`, `"status":"Graded"`, `"studentId":"dtc245200678"`) bên phải.
- `B7.png` (Phần 5 – BT4): Tab `Exchanges` → `edusubmit.submission.events` → `Bindings` có thêm hàng đợi `edusubmit.analytics.submission-events` cùng log `analytics-worker`.
- `PT1a.png`, `PT1b.png`, `PT2a.png`, `PT2b.png`, `PT3a.png`, `PT3b.png`, `PT4.png`: Ảnh minh họa 4 ca phá thử ở Phần 4.
