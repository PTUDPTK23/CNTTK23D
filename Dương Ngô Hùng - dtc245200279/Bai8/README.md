# Bài 8 – Vận hành ứng dụng phân tán: Docker, Docker Compose, health check, retry

Sinh viên: **Dương Ngô Hùng** – MSSV **dtc245200279** – lớp CNTT K23D

| Thư mục | Nội dung |
|---|---|
| `OpsDemo/` | PI 8.2: `WebApi` gọi `BackendWorker`; cấu hình phân lớp, health check, timeout + retry, `Idempotency-Key`, dừng êm |
| `EduSubmitCompose/` | PI 8.3: hệ thống EduSubmit của Bài 7 đóng gói thành container, chạy bằng một lệnh `docker compose up -d` |
| `anh/` | Ảnh các bước B1–B6, O11, phá thử PT1–PT4, bài cộng điểm B7 |

Build cả hai solution: 0 Warning, 0 Error. MSSV đặt ở hai chỗ và phải giống nhau: `StudentInfo.cs` (code) và `.env` (tên container). Mã job và mã bài nộp bắt đầu từ `27901`.

## 1. Cách chạy

OpsDemo – đứng ở `OpsDemo/`:

```powershell
docker compose up -d --build
docker compose ps                 # 2 container (healthy): WebApi cổng 5000, BackendWorker cổng 5100
docker compose logs -f webapi
docker compose down
```

EduSubmit – đứng ở `EduSubmitCompose/`:

```powershell
docker compose --profile client build
docker compose up -d
docker compose ps                 # Submission.Api 5200, Notification.Api 5300, trang quản trị RabbitMQ 15672
docker compose run --rm realtime-client
docker compose down
```

## 2. Ảnh chạy được

**B1 – Hai tiến trình chạy tay.** `BackendWorker` (5100) và `WebApi` (5000) chạy bằng `dotnet run`; ca 4 trả 200 sau 10 ms. Hai dịch vụ cùng tên máy vì đều chạy trên máy thật.

![B1](anh/B1.png)

**B2 – OpsDemo trong Docker.** Hai container `opsdemo-dtc245200279-…` đều healthy. Ca 3 trả `"runMode":"docker-compose"` và `backendUrl` là `http://backendworker:8080`: cấu hình đổi bằng biến môi trường, không sửa code. Hai dịch vụ giờ có hai tên máy khác nhau (`f9266bed31d0`, `7f67eb3ed114`).

![B2](anh/B2.png)

**B3 – Retry.** Bật lỗi 503 hai lần (ca 5) rồi gọi ca 6: vẫn 200, `elapsedMs` = 1903. Log có "Thu lai lan 1 sau 722 ms" và "Thu lai lan 2 sau 1174 ms". Người dùng chỉ thấy chậm hơn, không thấy lỗi.

![B3](anh/B3.png)

**B4 – EduSubmit chạy bằng compose.** 4 container Up, 3 cái healthy; `grading-worker` không mở cổng nào vì nó tự kết nối ra RabbitMQ, không ai gọi vào.

![B4](anh/B4.png)

**B5 – Máy khách trong container.** Nộp bài 27901 lúc 14:50:54, nhận điểm 8 qua SignalR lúc 14:50:56 (log in giờ UTC nên hiện 07:50). Trang quản trị `rabbit@rmq-dtc245200279` có `Grading.Worker-dtc245200279` và `Notification.Api-dtc245200279`. Ba kết nối không tên (172.25.0.1) là chương trình của bài khác đang chạy trên máy em, không thuộc Bài 8.

![B5](anh/B5.png)

**B6 – requests.http.** Ca 5 gửi bằng REST Client: 200, `"status": "Graded"`, bài 27902, `"studentId": "dtc245200279"`.

![B6](anh/B6.png)

## 3. Các kết quả kiểm tra khác của OpsDemo

**Cấu hình phân lớp (O4)** – cùng một chương trình, nguồn nạp sau thắng:

| Cách chạy | `runMode` nhận được |
|---|---|
| Không đặt gì | `appsettings.json` |
| Đặt biến môi trường `DEMO_RunMode` | `bien-moi-truong` |
| Vẫn đặt biến, thêm `--RunMode=dong-lenh` | `dong-lenh` |

**Health check (O5, O8)** – dừng `backendworker`: `/health` của `WebApi` vẫn 200, `/health/ready` trả 503. `WebApi` còn sống nhưng chưa làm được việc.

**Dừng êm và giết ngay (O11)**

| Lệnh | Tín hiệu | Mã thoát | Log cuối |
|---|---|---|---|
| `docker compose stop backendworker` | SIGTERM, chờ tối đa 10 s | 0 | "Worker dang dung (SIGTERM)... Tam biet!" |
| `docker compose kill backendworker` | SIGKILL | 137 (128 + 9) | Không có lời chào, tiến trình không kịp làm gì |

Image `opsdemo-dtc245200279-webapi` nặng 231 MB, trong khi image SDK dùng để build nặng 911 MB: Dockerfile hai giai đoạn bỏ SDK và mã nguồn lại phía sau. RAM lúc chụp: `webapi` 32,55 MiB, `backendworker` 18,21 MiB.

![O11](anh/O11.png)

## 4. requests.http

[OpsDemo/requests.http](OpsDemo/requests.http) – 18 ca. Gửi bằng `curl` / PowerShell khi hệ thống chạy trong Docker:

| Ca | Nội dung | Mong đợi | Kết quả thật |
|---|---|---|---|
| 1 | `WebApi` còn sống | 200 | 200 Healthy |
| 2 | `WebApi` gọi được Backend | 200 | 200 Healthy (503 Unhealthy khi dừng Backend) |
| 3 | Cấu hình đang hiệu lực | 200 | 200, `docker-compose` |
| 4 | `WebApi` gọi Backend | 200, nhanh | 200, 14 ms |
| 5 → 6 | Lỗi 503 hai lần rồi gọi | 200, chậm 1–3 giây | 200, 1903 ms, thử lại 2 lần |
| 7 → 8 | Backend chậm 3 giây rồi gọi | 200, khoảng 3 giây | 200, 2976 ms, lý do `TimeoutRejectedException` |
| 9 → 10 | Lỗi 503 mười lần rồi gọi | 503 sau 4 lần thử | 503, 2876 ms (nhanh hơn 4 giây vì jitter làm lần chờ thứ 3 chỉ 224 ms) |
| 11 | Tắt lỗi giả lập | 204 | 204 |
| 12 → 13 | Mất phản hồi, POST không có khóa | 201 | 201, job 27901, 2 task (PT1a) |
| 14 → 15 | Mất phản hồi, POST có khóa | 200, `replay` true | 200, job 27902, 1 task (PT1b) |
| 16 | Danh sách task | 200 | 200, sau 5 giây task chuyển `"done":true` |
| 17 | JSON hỏng | 400 | 400 |
| 18 | Tạo job bình thường | 201 | 201, job 27901 |

[EduSubmitCompose/requests.http](EduSubmitCompose/requests.http) – 9 ca:

| Ca | Nội dung | Mong đợi | Kết quả thật |
|---|---|---|---|
| 1 | `Submission.Api` còn sống | 200 | 200 Healthy |
| 2 | `Notification.Api` còn sống | 200 | 200 Healthy |
| 3 | Trang chào `Notification.Api` | 200, `machine` là mã container | 200, `461940542f60` |
| 4 | Nộp bài | 202 Processing | 202, bài 27902 |
| 5 | Xem điểm ở `Notification.Api` | 200 Graded | 200, Graded, score 8 |
| 6 | Xem trạng thái ở `Submission.Api` | 200 Processing | 200, Processing |
| 7 | Bài không tồn tại | 404 | 404 |
| 8 | JSON hỏng | 400 | 400 |
| 9 | Nộp bài khi RabbitMQ tắt | 500, ca 1 vẫn 200 | 500, ca 1 vẫn 200 (PT3a) |

## 5. Phá thử

Dự đoán được ghi và commit (`80cff39`) trước khi chạy. Sau PT4, `compose.yaml` đã được sửa lại thành `rabbitmq` và worker chạy bình thường. Giờ trong log container là UTC, chậm hơn giờ Việt Nam 7 tiếng.

| Ca | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | Backend làm xong nhưng mất phản hồi: POST không có rồi có `Idempotency-Key` | Cả hai trường hợp đều chỉ có 1 task | Không khóa: job 27901 thành **2 task** (#1 và #2). Có khóa `dtc245200279-bai-01`: job 27902 chỉ có **1 task** (#3), phản hồi `"replay":true` | Dự đoán đúng một nửa. Đây là lỗi bỏ sót khi gửi: Backend đã làm xong nhưng phản hồi mất. `WebApi` nhận 500, không biết việc đã làm hay chưa nên gửi lại POST. Không có khóa, Backend coi lần gửi lại là việc mới. Có khóa, nó thấy khóa cũ và trả lại kết quả cũ (log "TRUNG KHOA"), nên gửi lại bao nhiêu lần cũng như một lần: lũy đẳng | ![PT1a](anh/PT1a.png) ![PT1b](anh/PT1b.png) |
| PT2 | Dừng `grading-worker`, nộp 3 bài, bật lại | Mất cả 3 bài | API vẫn nhận 3 bài 27907, 27908, 27909; máy khách báo quá thời gian chờ. `edusubmit.grading.jobs`: Ready 3, Consumers 0. Bật worker lúc 15:06:29: chấm 27907, 27908, 27909 lúc 15:06:32, :34, :36 | Dự đoán sai: không mất bài nào. Đây là lỗi một phần: chỉ worker chết, API và RabbitMQ vẫn chạy nên vẫn nộp được, điểm chỉ đến muộn. Hàng đợi bền giữ job trong RabbitMQ, không nằm trong worker, nên worker tắt không làm mất job; bật lại thì nhận theo đúng thứ tự nộp | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | Dừng `rabbitmq`, nộp bài và gọi `/health`, bật lại | Nộp bài lỗi, `/health` vẫn 200 | Ca 9 trả **500** (`BrokerUnreachableException`), ca 1 vẫn **200 Healthy**; các dịch vụ .NET vẫn Up. Bật lại RabbitMQ lúc 15:09:03: bài 27911 được chấm, score 8. Bài 27910 nộp lúc tắt vẫn `Processing`, `Notification.Api` trả 404 | Dự đoán đúng. RabbitMQ là phụ thuộc chung nên nó chết thì nộp, chấm, báo điểm đều dừng. `/health` chỉ hỏi tiến trình còn sống không, không hỏi RabbitMQ, nên "healthy" chưa chắc làm được việc. Bật lại thì ba dịch vụ tự kết nối lại, không phải khởi động lại. Riêng 27910 kẹt mãi: API lưu trạng thái trước, còn job chưa vào được hàng đợi | ![PT3a](anh/PT3a.png) ![PT3b](anh/PT3b.png) |
| PT4 | Đặt `RabbitMq__HostName: localhost` cho `grading-worker` | Worker vẫn chạy bình thường | `grading-worker` **Exited (139)** sau vài giây, log "Connection failed, host 127.0.0.1:5672", "Connection refused". Các container khác vẫn Up | Dự đoán sai. Trong container, `localhost` là chính container đó, mà container worker không có RabbitMQ. Kết nối đầu tiên lỗi, code không bắt ngoại lệ nên tiến trình thoát. Khác PT3: lúc đó worker đã kết nối xong nên thư viện tự kết nối lại. Bài 7 dùng `localhost` được vì mọi chương trình chạy trên máy thật và cổng 5672 mở ra máy thật | ![PT4](anh/PT4.png) |

## 6. Giải thích (3 câu)

### Câu 1. Image và container khác nhau thế nào?

Trên máy em, `docker images` liệt kê image, `docker compose ps` liệt kê container đang chạy:

```text
docker images                                       docker compose ps
edusubmit/submission-api:bai8    fce31abcbf7d 231MB   edusubmit-dtc245200279-submission-api-1    Up 8 minutes (healthy)
edusubmit/notification-api:bai8  f24d795594d3 231MB   edusubmit-dtc245200279-notification-api-1  Up 8 minutes (healthy)
edusubmit/grading-worker:bai8    2187f9ee8470 204MB   edusubmit-dtc245200279-grading-worker-1    Up 8 minutes
edusubmit/realtime-client:bai8   027bfcd6447a 204MB   (không có dòng nào)
```

**Image** là gói đóng sẵn, chỉ đọc: chương trình đã biên dịch cộng với .NET runtime. Nó có dung lượng, không có trạng thái chạy. **Container** là một lần chạy của image: có tiến trình, tên máy, địa chỉ IP riêng, trạng thái Up / Exited. Quan hệ giống tệp chương trình và tiến trình.

`realtime-client` cho thấy rõ nhất: image vẫn nằm trong máy, nhưng `docker compose ps` không có nó, vì `docker compose run --rm` tạo container, nộp bài 27901 xong thì xóa container đi. Tương tự, `docker compose down` xóa hết container mà image vẫn còn nên lần sau `up` không phải build lại. Một image cũng chạy được thành nhiều container.

### Câu 2. Vì sao phải viết `RabbitMq__HostName: rabbitmq` mà không phải `localhost`?

Mỗi container giống một máy riêng, có địa chỉ IP riêng: trên máy em `rabbitmq` là 172.25.0.2, `grading-worker` là 172.25.0.5. `localhost` (127.0.0.1) trong container worker là chính nó, ở đó không có chương trình nào nghe cổng 5672.

Compose đặt các container vào một mạng chung và có DNS dịch **tên service** ra IP, nên worker chỉ cần gọi `rabbitmq`. Dùng tên tốt hơn ghi IP, vì IP có thể đổi mỗi lần tạo lại container.

Bằng chứng ở ảnh PT4: em đổi thành `localhost` thì `edusubmit-dtc245200279-grading-worker-1` thành **Exited (139)**, log ghi "Connection failed, host **127.0.0.1**:5672". Sửa lại `rabbitmq` rồi `docker compose up -d` thì worker Up trở lại. Em chỉ sửa cấu hình, không sửa code: `RabbitMq__HostName` là biến môi trường, hai dấu gạch dưới thay cho dấu `:` trong khóa `RabbitMq:HostName`.

### Câu 3. Ở PT1, một job thành hai task là lỗi gì? `Idempotency-Key` sửa thế nào?

Đó là lỗi **bỏ sót khi gửi** (send omission): Backend nhận được yêu cầu và đã làm xong, nhưng phản hồi không về tới `WebApi`. Từ phía `WebApi`, trường hợp này trông giống hệt trường hợp Backend chưa làm gì, nên bộ retry gửi lại POST.

| | Job | Lần gửi 1 | Lần gửi 2 | Số task |
|---|---|---|---|---|
| PT1a, không có khóa | 27901 | tạo task #1, mất phản hồi | thử lại sau 1081 ms, tạo task #2 | **2** |
| PT1b, có khóa `dtc245200279-bai-01` | 27902 | tạo task #3, mất phản hồi | thử lại sau 489 ms, trả lại task #3 | **1** |

`Idempotency-Key` là mã do máy khách đặt cho một lần nộp, gửi lại vẫn giữ nguyên mã. Backend lưu khóa cùng kết quả; gặp khóa đã có thì trả kết quả cũ (`"replay":true`, mã 200) chứ không tạo task mới. Khóa không ngăn được mất phản hồi, nó làm cho việc gửi lại trở nên an toàn.

GET thì gửi lại thoải mái vì chỉ đọc, còn POST tạo dữ liệu mới nên có retry là cần có khóa. Hạn chế: `BackendWorker` lưu khóa trong bộ nhớ, khởi động lại là quên; hệ thống thật cần lưu vào CSDL.

## 7. BT4 – Đưa Analytics.Worker vào compose (cộng điểm)

- Thêm `docker/Analytics.Worker.Dockerfile`, cùng khuôn với `Grading.Worker`.
- Thêm một khối `analytics-worker` vào `compose.yaml`, cũng chờ RabbitMQ healthy rồi mới chạy.
- `Grading.Worker` và `Notification.Api` **không sửa dòng nào**: trong ảnh, lệnh `git diff --stat` của hai thư mục này không in ra gì.

Kết quả: các container cũ không bị tạo lại (vẫn "Up 7 minutes"), chỉ thêm container mới. Nộp bài 27903, `Analytics.Worker` nhận `submission.received` rồi `submission.graded`, in "da nhan 1 bai, da cham 1 bai"; máy khách vẫn nhận điểm sau 2 giây. Exchange `edusubmit.submission.events` có thêm hàng đợi `edusubmit.analytics.submission-events` bên cạnh hàng đợi của `Notification.Api`.

Bài 27901 và 27902 nộp trước khi thêm dịch vụ nên không được đếm: lúc đó hàng đợi của Analytics chưa tồn tại, exchange không giữ lại sự kiện cũ. Số đếm chỉ lưu trong bộ nhớ, container khởi động lại thì đếm từ 0.

![B7](anh/B7.png)
