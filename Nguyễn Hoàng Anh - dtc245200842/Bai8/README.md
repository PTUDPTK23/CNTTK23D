# Bài 8 – Vận hành hệ thống phân tán (Docker Compose, quan sát và xử lý lỗi)

- **Họ và tên:** Nguyễn hoàng anh
- **MSSV:** `dtc245200842`
- **Pull Request:** `Bai8 - dtc245200842 - Nguyễn hoàng anh`

> **Trạng thái cấu hình:** Đã cập nhật MSSV `dtc245200842` ở cả 6 vị trí:
> 1. `OpsDemo/src/Shared/StudentInfo.cs`
> 2. `OpsDemo/.env`
> 3. `OpsDemo/requests.http` (ca 15)
> 4. `EduSubmitCompose/src/EduSubmit.Contracts/StudentInfo.cs`
> 5. `EduSubmitCompose/.env`
> 6. `EduSubmitCompose/requests.http` (`@id`, ca 4 và ca 9)

---

## 1. Ảnh minh chứng các bước (B1–B6)

| Ảnh | Nội dung kiểm tra | Minh chứng |
|---|---|---|
| **B1** | OpsDemo chạy 2 tiến trình (`dotnet run`, `PID=3776`) + ca 4 `/api/status` trả `200` có `"student": "dtc245200842"` (`elapsedMs: 705`) | ![B1](anh/B1.png) |
| **B2** | OpsDemo chạy Docker Compose: `docker compose ps` (`opsdemo-dtc245200842-...`) + ca 3 `/api/config` có `"student": "dtc245200842"` | ![B2](anh/B2.png) |
| **B3** | Retry: ca 6 trả `200` (`elapsedMs: 2757`, `calls: 3`) + log `webapi` có `[dtc245200842] Thu lai lan 1 sau 1027 ms`, `Thu lai lan 2 sau 1648 ms` | ![B3](anh/B3.png) |
| **B4** | EduSubmit `docker compose ps`: 4 container `edusubmit-dtc245200842-...`, 3 `(healthy)`, thấy rõ cột `PORTS` (`5200`, `5300`, `5672`, `15672`) | ![B4](anh/B4.png) |
| **B5** | `docker compose run --rm realtime-client` nhận điểm `submission 50201` (`score=8`) qua SignalR + RabbitMQ UI tab Connections (`rabbit@rmq-dtc245200842`) | ![B5](anh/B5.png) |
| **B6** | `EduSubmitCompose/requests.http`: ca 5 trả `200` `Graded` (`"submissionId": 50201`, `"studentId": "dtc245200842"`, `"score": 8`) | ![B6](anh/B6.png) |

---

## 2. Phá thử có kiểm soát (PT1–PT4)

> **Quy tắc:** Điền cột **Dự đoán** TRƯỚC khi chạy lệnh; sau đó chụp ảnh và điền **Kết quả thật** + **Giải thích** kèm đúng số liệu/mã bài nộp trên máy bạn.

| Ca | Thao tác | Dự đoán (viết TRƯỚC khi chạy) | Kết quả thật (ghi số liệu/mã thật) | Ảnh | Giải thích (vì sao?) |
|---|---|---|---|---|---|
| **PT1** | OpsDemo `lose-reply`: ca 12–13 (POST không có khóa) rồi ca 14–15 (POST có `Idempotency-Key`), kiểm tra ca 16 | Ca 13: WebApi nhận 500 rồi thử lại POST nên Backend có thể tạo trùng 2 task cho cùng 1 job; Ca 15: có `Idempotency-Key` nên chỉ tạo 1 task duy nhất, lần thử lại trả kết quả cũ. | **PT1a:** `jobId=50201` (không khóa) tạo `task #1` rồi giả lập trả `500`, `webapi-1` thử lại sau `264 ms` → Backend tạo trùng `task #2` (`POST /api/jobs` trả `201` sau `288 ms`), ca 16 trả `count: 2` (cùng `jobId: 50201`).<br>**PT1b:** `jobId=50202` (khóa `dtc245200842-bai-01`) tạo `task #3` rồi trả `500`, `webapi-1` thử lại sau `1202 ms` → Backend báo `TRUNG KHOA - tra lai ket qua cu`, `POST /api/jobs` trả `200` sau `1208 ms`, ca 16 trả `count: 3` (chỉ có 1 task cho `50202`). | ![PT1a](anh/PT1a.png)<br>![PT1b](anh/PT1b.png) | Đây là lỗi **bỏ sót khi gửi (send-omission)**: Backend đã tạo task xong nhưng giả lập mất phản hồi (500). `StandardResilienceHandler` tự **thử lại POST**. Không có khóa → POST không **lũy đẳng** nên tạo trùng 2 task (`#1`, `#2`). Có `Idempotency-Key` → Backend nhận ra **khóa cũ** và trả lại **kết quả cũ**, không tạo thêm task. |
| **PT2** | Dừng `grading-worker`, chạy `realtime-client` với `--no-deps`, nộp thêm 2 bài (ca 4), xem RabbitMQ Queues rồi `start` lại worker | `Submission.Api` vẫn nhận bài (202), nhưng không có worker nên `realtime-client` hết giờ chờ; 3 job nằm chờ trong hàng đợi RabbitMQ (`Ready=3, Consumers=0`), bật lại worker sẽ chấm đủ theo thứ tự. | `edusubmit-dtc245200842-grading-worker-1` dừng; `realtime-client --no-deps` nộp `submission 50203` (`status=Processing`) rồi báo `Qua thoi gian cho thong bao SubmissionGraded.` sau 15s; gửi ca 4 thêm 2 bài (đến `submissionId: 50205`, trả `202 Accepted`). Tab Queues (`rabbit@rmq-dtc245200842`) cho thấy `edusubmit.grading.jobs` có `Ready = 3`, `Consumers = 0`. Khi `start` lại worker, log chấm đủ 3 bài theo đúng thứ tự: `50203` (`09:53:48`), `50204` (`09:53:50`), `50205` (`09:53:52`), đều `score=8`. | ![PT2a](anh/PT2a.png)<br>![PT2b](anh/PT2b.png) | Minh họa **lỗi một phần**: `grading-worker` dừng nhưng `Submission.Api`, `Notification.Api`, `RabbitMQ` vẫn chạy. Bài nộp không bị mất nhờ **hàng đợi durable** lưu giữ job. Khi worker bật lại, các job được lấy và chấm đủ theo **đúng thứ tự FIFO**. |
| **PT3** | `docker compose stop rabbitmq`, gửi ca 9 và ca 1, xem `ps`; sau đó `start` lại RabbitMQ và nộp bài mới | `Submission.Api` không đẩy được job lên hàng đợi nên ca 9 trả 500, nhưng ca 1 `/health` vẫn trả 200 và các container còn lại vẫn `Up`. Bật lại RabbitMQ xong thì các dịch vụ tự kết nối lại và chấm được bài mới. | Khi `edusubmit-dtc245200842  -rabbitmq-1` dừng, `docker compose ps` vẫn thấy 3 dịch vụ `grading-worker-1` (`Up`), `notification-api-1` (`Up (healthy)`), `submission-api-1` (`Up (healthy)`); ca 1 `/health` vẫn trả `200 OK` (`Healthy`). Sau khi `start` lại RabbitMQ, chạy `docker compose run --rm realtime-client` nộp `submission 50207` (`10:00:05`) và nhận điểm `score=8` qua SignalR (`10:00:07`). | ![PT3a](anh/PT3a.jpg)<br>![PT3b](anh/PT3b.png) | RabbitMQ là **phụ thuộc chung**. `/health` là kiểm tra **nông** (chỉ hỏi tiến trình còn sống, không kiểm tra kết nối RabbitMQ) nên vẫn trả 200. Khi RabbitMQ chạy lại, `RabbitMQ.Client` có cơ chế **tự khôi phục kết nối** (`AutomaticRecoveryEnabled`), nên hệ thống hoạt động lại bình thường với bài mới; riêng bài gửi lúc RabbitMQ tắt không vào được hàng đợi. |
| **PT4** | Sửa `RabbitMq__HostName: localhost` cho `grading-worker`, chạy `up -d`, kiểm tra `ps -a` và `logs` (nhớ sửa lại `rabbitmq` sau khi chụp!) | Trong container `localhost` trỏ về chính `grading-worker`, không có RabbitMQ ở cổng 5672 nên worker sẽ kết nối thất bại, ném ngoại lệ và container chuyển sang trạng thái `Exited`. | Sửa `RabbitMq__HostName: localhost` ở service `grading-worker` trong `EduSubmitCompose/compose.yaml`, chạy `up -d`, `docker compose logs grading-worker` ném ngoại lệ kết nối RabbitMQ tại `Program.cs:line 26` và container thoát. Đã sửa lại `RabbitMq__HostName: rabbitmq` và `up -d` cho worker `Up` lại bình thường. | ![PT4](anh/PT4.png) | Trong container, **`localhost` là chính container đó** (`grading-worker`), nơi không có dịch vụ nào mở cổng 5672. Ở Bài 7 chạy trực tiếp trên máy thật nên `localhost` trỏ ra cổng 5672 đã map từ container RabbitMQ. Trong Docker Compose phải dùng **tên service** (`rabbitmq`) để DNS nội bộ phân giải ra IP container RabbitMQ. |

---

## 3. Trả lời 3 câu hỏi giải thích

### Câu 1: Image và container khác nhau thế nào? Minh họa bằng `docker images` và `docker compose ps`
- **Khác biệt:** **Image** là gói chỉ đọc chứa mã đã biên dịch, .NET runtime và cấu hình (giống `class` trong C#). **Container** là một phiên bản đang chạy (hoặc đã dừng) được tạo ra từ image, có tiến trình (`PID=1`), tên máy (`hostname`), IP và không gian tệp riêng (giống đối tượng tạo bằng `new`). Một image có thể sinh ra nhiều container; khi sửa code phải build lại image rồi tạo lại container (`docker compose up -d --build`).
- **Minh họa trên máy em:**
```text
> docker images
IMAGE                                       ID             DISK USAGE   CONTENT SIZE   EXTRA
edusubmit/analytics-worker:bai8             931b5571f19d        302MB         84.7MB   U
edusubmit/grading-worker:bai8               df915eb2d454        302MB         84.7MB   U
edusubmit/notification-api:bai8             839ca4e91a92        342MB         97.8MB   U
edusubmit/realtime-client:bai8              b8a35b280f7d        303MB           85MB
edusubmit/submission-api:bai8               b4d3e6ae0bdb        342MB         97.8MB   U
opsdemo-dtc245200842-backendworker:latest   6a0ba7a0f0aa        342MB         97.7MB   U
opsdemo-dtc245200842-webapi:latest          7f34aff376ee        343MB         98.1MB   U
rabbitmq:3-management                       e582c0bc7766        392MB          118MB   U
```
```text
> cd EduSubmitCompose ; docker compose ps
NAME                                        IMAGE                             COMMAND                  SERVICE            CREATED         STATUS                   PORTS
edusubmit-dtc245200842-analytics-worker-1   edusubmit/analytics-worker:bai8   "dotnet Analytics.Wo…"   analytics-worker   8 minutes ago   Up 8 minutes
edusubmit-dtc245200842-grading-worker-1     edusubmit/grading-worker:bai8     "dotnet Grading.Work…"   grading-worker     8 minutes ago   Up 8 minutes
edusubmit-dtc245200842-notification-api-1   edusubmit/notification-api:bai8   "dotnet Notification…"   notification-api   8 minutes ago   Up 8 minutes (healthy)   0.0.0.0:5300->8080/tcp, [::]:5300->8080/tcp
edusubmit-dtc245200842-rabbitmq-1           rabbitmq:3-management             "docker-entrypoint.s…"   rabbitmq           8 minutes ago   Up 8 minutes (healthy)   0.0.0.0:5672->5672/tcp, [::]:5672->5672/tcp, 0.0.0.0:15672->15672/tcp, [::]:15672->15672/tcp
edusubmit-dtc245200842-submission-api-1     edusubmit/submission-api:bai8     "dotnet Submission.A…"   submission-api     8 minutes ago   Up 8 minutes (healthy)   0.0.0.0:5200->8080/tcp, [::]:5200->8080/tcp

> cd OpsDemo ; docker compose ps
NAME                                   IMAGE                                COMMAND                  SERVICE         CREATED          STATUS                    PORTS
opsdemo-dtc245200842-backendworker-1   opsdemo-dtc245200842-backendworker   "dotnet BackendWorke…"   backendworker   33 minutes ago   Up 33 minutes (healthy)   0.0.0.0:5100->8080/tcp, [::]:5100->8080/tcp
opsdemo-dtc245200842-webapi-1          opsdemo-dtc245200842-webapi          "dotnet WebApi.dll"      webapi          33 minutes ago   Up 32 minutes (healthy)   0.0.0.0:5000->8080/tcp, [::]:5000->8080/tcp
```

### Câu 2: Vì sao trong `compose.yaml` phải viết `RabbitMq__HostName: rabbitmq` mà không phải `localhost`?
- Trong mạng nội bộ do Docker Compose tạo ra, mỗi container là một máy độc lập nên `localhost` (`127.0.0.1`) luôn trỏ vào **chính container đang chạy tiến trình đó**, không phải máy thật hay container RabbitMQ.
- Docker Compose cung cấp DNS nội bộ phân giải theo **tên service**: viết `RabbitMq__HostName: rabbitmq` giúp các dịch vụ .NET đọc được khóa `RabbitMq:HostName` (quy ước hai dấu gạch dưới `__` thay cho `:`) và kết nối đúng tới cổng `5672` của container RabbitMQ.
- Khi cố tình đổi sang `localhost` ở **PT4** (`anh/PT4.png`), `grading-worker` kết nối vào `127.0.0.1:5672`, gặp lỗi kết nối ở `Program.cs:line 26` và thoát (`Exited`).

### Câu 3: Ở PT1, một job thành hai task là dạng lỗi gì? `Idempotency-Key` sửa thế nào?
- **Dạng lỗi:** **Bỏ sót khi gửi (send-omission)** thuộc nhóm Omission trong 5 dạng lỗi của Tanenbaum — `BackendWorker` đã xử lý và lưu task thành công nhưng phản hồi trả về bị lỗi (giả lập trả `500`), khiến `WebApi` không biết việc đã xong nên tự động gửi lại `POST`.
- **Cách `Idempotency-Key` sửa:** Máy khách gửi kèm mã duy nhất trong header `Idempotency-Key` (và `WebApi` chuyển tiếp sang `BackendWorker`). `BackendWorker` lưu ánh xạ `key -> BackendTaskResult` trong `ConcurrentDictionary`. Khi nhận yêu cầu thử lại mang cùng khóa, nó không tạo task mới mà trả lại kết quả cũ với `"replay": true`, đạt ngữ nghĩa **chính xác một lần (exactly-once = retry + lũy đẳng)**.
- **Số liệu thật trên máy em:** Job `50201` (không có khóa) bị `BackendWorker` trả 500 sau khi tạo `task #1`, `WebApi` thử lại sau `264 ms` nên tạo trùng thành **2 task** (`taskNo: 1` và `taskNo: 2` cùng `jobId: 50201`, tổng `count: 2` ở ca 16). Job `50202` (có khóa `dtc245200502-bai-01`) dù trả 500 ở lần đầu và thử lại sau `1202 ms` vẫn chỉ tạo **1 task duy nhất** (`taskNo: 3`, log `TRUNG KHOA - tra lai ket qua cu`), tổng `count: 3` ở ca 16.

---

## 4. Bài tập cộng điểm (BT3 & BT4)

Chạy cả BT3 và BT4 bằng file override `compose.bt3-bt4.yaml` trong `EduSubmitCompose/`:

```powershell
docker compose -f compose.yaml -f compose.bt3-bt4.yaml --profile client build
docker compose -f compose.yaml -f compose.bt3-bt4.yaml up -d
```

- **BT3 (Chịu lỗi khi RabbitMQ chưa sẵn sàng / bị tắt):**
  - `Grading.Worker` & `Notification.Api`: thử kết nối lại 6 lần theo cấp số nhân (`1, 2, 4, 8, 16 s`) + jitter.
  - `compose.bt3-bt4.yaml`: cấu hình `restart: on-failure` cho các dịch vụ.
  - `Submission.Api`: bắt lỗi khi mất RabbitMQ, đánh dấu bài nộp thành `"Failed"` và trả **503 Service Unavailable** kèm `retryAfterSeconds: 5`.
  - **Vì sao 503 tốt hơn 500 cho máy khách có retry?** Mã `503 Service Unavailable` báo rõ dịch vụ/hạ tầng trung gian đang tạm thời quá tải hoặc gián đoạn và gợi ý thử lại sau (`retryAfterSeconds`), giúp máy khách có cơ chế retry xử lý an toàn. Ngược lại, `500 Internal Server Error` thường biểu thị lỗi logic chương trình không rõ có nên thử lại hay không và khiến bài nộp bị kẹt ở trạng thái `Processing` mãi mãi.
- **BT4 (Thêm dịch vụ mới `Analytics.Worker`):**
  - Thêm project `src/Analytics.Worker`, `docker/Analytics.Worker.Dockerfile` và khối `analytics-worker` trong `compose.bt3-bt4.yaml` mà **không sửa** `Grading.Worker` hay `Notification.Api`.
  - Kết quả thực tế: sau khi nộp `submission 50201` (`score=8`), log in `[dtc245200502] [10:07:23] Analytics: submission 50201 score=8 | da cham 1 bai, diem TB 8.00`.
  - RabbitMQ UI (`rabbit@rmq-dtc245200502`) → `Exchanges` → `edusubmit.submission.events` → `Bindings` có đủ 2 hàng đợi: `edusubmit.analytics.submission-graded` và `edusubmit.notifications.submission-graded` (`routing key: submission.graded`).

![B7](anh/B7.png)
