# Bài 8 – Vận hành hệ thống phân tán với Docker Compose

Sinh viên: Nguyễn Văn Phương – dtc245200722

MSSV nằm trong `StudentInfo.cs` và `.env` của cả hai phần, nên hiện ở mọi dòng log `[dtc245200722]`, tên container `opsdemo-dtc245200722-…` / `edusubmit-dtc245200722-…`, mã job và mã bài nộp `722xx`, tên máy RabbitMQ `rabbit@rmq-dtc245200722`.

```
Bai8/
├─ OpsDemo/                     hai dịch vụ nhỏ để tập vận hành
│  ├─ compose.yaml  .env  .dockerignore
│  ├─ requests.http             18 ca, ca nào cũng có dòng "# Mong đợi: ..."
│  └─ src/
│     ├─ Shared/StudentInfo.cs  MSSV dùng chung cho hai project
│     ├─ WebApi/                :5000, cấu hình phân lớp, health check, retry, Idempotency-Key
│     └─ BackendWorker/         :5100, nhận task, công tắc lỗi /admin/fault, dịch vụ nền, dừng êm
├─ EduSubmitCompose/            EduSubmit Bài 7 chạy trong Docker Compose
│  ├─ compose.yaml  .env  .dockerignore
│  ├─ docker/                   mỗi chương trình một Dockerfile hai giai đoạn
│  ├─ requests.http             9 ca
│  └─ src/                      code Bài 7, hai API có thêm /health
└─ anh/
```

Môi trường: .NET SDK 10.0.405, Docker Desktop, RabbitMQ 3.13.7, `Microsoft.Extensions.Http.Resilience 10.11.1`.

## Cách chạy

```powershell
# Phần 2 – OpsDemo
cd OpsDemo
docker compose up -d --build
docker compose ps                       # chờ cả hai (healthy)
docker compose logs -f webapi           # xem log thử lại
docker compose down

# Phần 3 – EduSubmit (tắt OpsDemo và RabbitMQ chạy tay của Bài 7 trước)
cd ..\EduSubmitCompose
docker compose --profile client build
docker compose up -d
docker compose ps
docker compose run --rm realtime-client
docker compose down
```

OpsDemo cũng chạy tay được bằng hai cửa sổ: `dotnet run --project src/BackendWorker`, rồi `dotnet run --project src/WebApi`.

## Ảnh từng bước

| Ảnh | Bước | Kết quả thấy trong ảnh |
|---|---|---|
| ![B1](anh/B1.png) | B1 – chạy tay (O3) | Hai cửa sổ `dotnet run`; ca 4 trả 200, `webapi` và `backend` cùng là máy `DUONG` |
| ![B2](anh/B2.png) | B2 – Docker Compose (O8) | Hai container `(healthy)`; `runMode` là `docker-compose`, `backendUrl` là `http://backendworker:8080`; `webapi` là `01ddaf20a7ed`, `backend` là `82e5046bcdec`: mỗi container một tên máy |
| ![B3](anh/B3.png) | B3 – retry (O9) | Backend lỗi 2 lần nhưng ca 6 vẫn 200, `elapsedMs` 2875; log có `Thu lai lan 1 sau 1060 ms`, `Thu lai lan 2 sau 1671 ms` |
| ![B4](anh/B4.png) | B4 – EduSubmit (E5) | 4 container `edusubmit-dtc245200722-…`, 3 cái `(healthy)`; worker không mở cổng nào |
| ![B5](anh/B5.png) | B5 – máy khách trong container (E6) | Nộp bài **72201** lúc 08:30:34, nhận điểm 8 lúc 08:30:36 qua `http://notification-api:8080`; tab Connections có `Notification.Api-dtc245200722`, `Grading.Worker-dtc245200722` |
| ![B6](anh/B6.png) | B6 – requests.http, ca 5 (E7) | Bài **72202**: 200, `"status": "Graded"`, `"studentId": "dtc245200722"` |
| ![B7](anh/B7.png) | B7 – BT4 Analytics.Worker | Analytics đếm bài 72213: đã nhận 1, đã chấm 1; exchange có thêm 2 binding tới `edusubmit.analytics.submission-events` |

## Phá thử

Cột dự đoán được ghi và commit trước khi làm từng ca.

| # | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | OpsDemo: Backend làm xong nhưng trả 500 (`lose-reply`), gửi POST không khóa rồi có khóa | Không khóa: WebApi thử lại nên Backend tạo 2 task cho cùng một job. Có khóa: chỉ 1 task | **PT1a, không khóa:** job **72201** thành **2 task** (#1 và #2), người dùng nhận 201 sau 1398 ms. **PT1b, có khóa** `dtc245200722-bai-01`: job **72202** chỉ có **1 task** (#3), phản hồi `replay: true` | Đúng dự đoán. Đây là lỗi bỏ sót khi gửi: việc đã làm, chỉ phản hồi bị mất. WebApi thấy HTTP 500 thì không biết việc đã làm hay chưa nên thử lại, kể cả với POST. Không có khóa, Backend coi lần gọi thứ hai là yêu cầu mới. Có khóa, Backend nhận ra và trả kết quả cũ: gọi hai lần cũng như một lần, tức là lũy đẳng | ![PT1a](anh/PT1a.png) ![PT1b](anh/PT1b.png) |
| PT2 | EduSubmit: dừng `grading-worker`, nộp 3 bài, rồi bật lại | API vẫn nhận bài; bài nằm chờ trong hàng đợi, không mất, worker bật lại thì chấm tiếp | **PT2a:** cả 3 bài vẫn được nhận; máy khách chờ bài **72206** hết 15 giây rồi báo quá thời gian; hàng `edusubmit.grading.jobs` Ready **3**, Consumers **0**. **PT2b:** bật lại thì chấm 72206 (08:36:34), 72207 (08:36:36), 72208 (08:36:38), Ready về 0 | Đúng dự đoán. Đây là lỗi một phần: chỉ khâu chấm dừng, còn nộp bài vẫn chạy. Người dùng chỉ thấy điểm về chậm. Bài không mất vì hàng đợi `durable` giữ job tới khi có worker nhận và ack. Một worker lấy theo thứ tự vào trước ra trước, mỗi bài 2 giây | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | EduSubmit: dừng `rabbitmq`, nộp bài và hỏi `/health`, rồi bật lại | Nộp bài lỗi 500 vì API không nối được RabbitMQ. `/health` vẫn 200 vì chỉ hỏi tiến trình. Bật lại RabbitMQ thì nộp bài được ngay | **PT3a:** ca 9 trả **500** (`BrokerUnreachableException`), ca 1 vẫn **200 Healthy**, `ps` vẫn ghi submission-api `(healthy)`. **PT3b:** bật lại RabbitMQ thì bài **72210** được chấm sau 3 giây, không phải khởi động lại dịch vụ nào. Bài **72209** nộp lúc RabbitMQ tắt thì vẫn `Processing`, hỏi Notification.Api trả 404 | Đúng phần chính, nhưng chưa lường được bài 72209 bị kẹt. RabbitMQ là phụ thuộc chung: nó tắt thì nộp, chấm, báo điểm đều dừng dù cả ba dịch vụ còn sống. Worker và Notification.Api tự nối lại nhờ `RabbitMQ.Client`. API lưu trạng thái `Processing` **trước** khi gửi job, gửi lỗi thì không sửa lại, nên bài 72209 không bao giờ được chấm. Nên bắt lỗi này, đánh dấu `Failed` và trả 503 | ![PT3a](anh/PT3a.png) ![PT3b](anh/PT3b.png) |
| PT4 | EduSubmit: đặt `RabbitMq__HostName: localhost` cho worker, `docker compose up -d` | Worker không kết nối được RabbitMQ rồi thoát với mã lỗi; các dịch vụ khác vẫn chạy | `grading-worker` **Exited (139)**, log `Connection failed, host 127.0.0.1:5672`, `Connection refused`. Ba container còn lại vẫn Up. Compose chỉ tạo lại đúng worker | Đúng dự đoán. Trong container, `localhost` là chính container đó, mà trong container worker không có gì nghe cổng 5672. Ở Bài 7 các chương trình chạy thẳng trên máy thật, nơi cổng 5672 của RabbitMQ được mở ra, nên `localhost` chạy được. Trong Compose phải dùng tên service `rabbitmq`. Đã sửa lại sau khi chụp | ![PT4](anh/PT4.png) |

## Giải thích

### 1. Vì sao cùng một code chạy được cả trên máy thật lẫn trong Docker?

Vì địa chỉ nằm trong **cấu hình**, không nằm trong code. .NET đọc cấu hình theo lớp, nguồn nạp sau thắng nguồn nạp trước. Em thử với khóa `RunMode` ở WebApi:

| Lần chạy | `runMode` nhận được |
|---|---|
| Chỉ có `appsettings.json` | `appsettings.json` |
| Thêm biến môi trường `DEMO_RunMode` | `bien-moi-truong` |
| Thêm tiếp `--RunMode=dong-lenh` | `dong-lenh` |

Trong `compose.yaml`, biến môi trường `BackendUrl=http://backendworker:8080` ghi đè `http://localhost:5100` của `appsettings.json`. Docker Compose có danh bạ riêng: tên service được dịch ra địa chỉ container. Ở B1, hai chương trình cùng máy `DUONG`; ở B2 chúng là hai máy `01ddaf20a7ed` và `82e5046bcdec`, gọi nhau bằng tên mà không sửa dòng code nào. PT4 là trường hợp ngược lại: để nhầm `localhost` thì worker tự gọi chính nó.

### 2. Retry giúp được gì, và vì sao phải đi kèm Idempotency-Key?

Retry che được lỗi **tạm thời**, không cứu được lỗi **kéo dài**:

| Backend lỗi | WebApi làm gì | Người dùng thấy |
|---|---|---|
| 503 hai lần (ca 5, 6) | thử lại 2 lần, chờ 1060 ms và 1671 ms | 200 sau 2875 ms |
| Chậm 3 giây một lần (ca 7, 8) | quá 2 giây thì bỏ, thử lại 1 lần | 200 sau 3296 ms |
| 503 mười lần (ca 9, 10) | thử đủ 4 lần rồi dừng | 503 sau 4495 ms |

- Thời gian chờ tăng dần (backoff) để Backend kịp hồi phục, cộng một khoảng ngẫu nhiên (jitter) để nhiều máy khách không thử lại cùng lúc.
- Có hai đồng hồ: 2 giây cho mỗi lần thử, 15 giây cho cả chuỗi. Nếu chỉ đặt `HttpClient.Timeout` 5 giây thì nó cắt ngang chuỗi thử lại.
- Retry có mặt trái: ở PT1a, job 72201 bị làm **hai lần** vì phản hồi đầu tiên bị mất. `Idempotency-Key` sửa đúng chỗ đó: Backend nhớ khóa đã gặp và trả lại kết quả cũ, nên job 72202 chỉ có một task.

Hạn chế: kho khóa nằm trong RAM của Backend, khởi động lại container là quên. Hệ thống thật nên lưu vào cơ sở dữ liệu hoặc Redis.

### 3. "Còn sống" khác "làm được việc" thế nào? Hệ thống phản ứng ra sao khi hỏng một phần?

- `/health` chỉ hỏi tiến trình còn trả lời không. `/health/ready` hỏi thêm phụ thuộc có dùng được không.
- Khi dừng Backend của OpsDemo: `/health` vẫn 200, còn `/health/ready` trả 503. Khi dừng RabbitMQ ở PT3 cũng vậy: `/health` 200 nhưng nộp bài lỗi 500. Nhìn `(healthy)` trong `docker compose ps` chưa đủ để kết luận hệ thống làm được việc.
- `/health` cố ý không kiểm tra phụ thuộc: nếu có, một mình RabbitMQ tắt sẽ làm mọi dịch vụ bị báo ốm, dù khởi động lại chúng cũng không chữa được gì.

Hỏng thành phần nào thì hậu quả khác nhau:

| Hỏng | Nộp bài | Chấm bài | Sau khi bật lại |
|---|---|---|---|
| `grading-worker` (PT2) | được | dừng | chấm bù đủ 72206, 72207, 72208 |
| `rabbitmq` (PT3) | lỗi 500 | dừng | bài mới chạy được, bài 72209 kẹt |

Hàng đợi tách nơi nộp khỏi nơi chấm nên worker hỏng không ảnh hưởng người nộp. Đổi lại, RabbitMQ thành điểm hỏng chung.

`depends_on: condition: service_healthy` dùng cùng ý này lúc khởi động: các dịch vụ chờ RabbitMQ nhận được kết nối (`check_port_connectivity`), không chỉ chờ container đã chạy.

## Dừng êm và giết ngay (O11)

| Lệnh | Tín hiệu | Mã thoát | Log cuối |
|---|---|---|---|
| `docker compose stop backendworker` | SIGTERM | 0 | `Worker dang dung (SIGTERM)... da xu ly 1 task. Tam biet!` |
| `docker compose kill backendworker` | SIGKILL | 137 | không có gì, chương trình không kịp làm nốt |

Dockerfile hai giai đoạn: image SDK 1,31 GB chỉ dùng để build, image chạy thật `opsdemo-dtc245200722-webapi` còn 343 MB. Lúc rảnh, WebApi dùng khoảng 29 MB RAM, Backend khoảng 15 MB.

## BT4 – đưa Analytics.Worker vào compose

- Thêm `docker/Analytics.Worker.Dockerfile` và một khối `analytics-worker` trong `compose.yaml`. **Không sửa** Grading.Worker, Notification.Api hay Submission.Api.
- Exchange `edusubmit.submission.events` có thêm hai binding `submission.received` và `submission.graded` tới hàng đợi riêng của Analytics.
- Bài 72213: Analytics ghi nhận lúc 08:40:04, ghi đã chấm lúc 08:40:06; máy khách vẫn nhận điểm như thường.

## requests.http

OpsDemo (18 ca):

| Ca | Yêu cầu | Kết quả thật |
|---|---|---|
| 1, 2 | `/health`, `/health/ready` | 200 Healthy; tắt Backend thì 200 và 503 |
| 3, 4 | `/api/config`, `/api/status` | 200 |
| 5 → 6 | lỗi 503 hai lần, gọi lại | 200 sau 2875 ms |
| 7 → 8 | chậm 3 giây một lần, gọi lại | 200 sau 3296 ms |
| 9 → 10 | lỗi 503 mười lần, gọi lại | 503 sau 4495 ms |
| 11 | tắt lỗi | 204 |
| 12 → 13 | mất phản hồi, POST không khóa | 201, 2 task cùng job |
| 14 → 15 | mất phản hồi, POST có khóa | 200, `replay: true` |
| 16 | danh sách task | 200 |
| 17 | JSON hỏng | 400 |
| 18 | tạo job bình thường | 201, job 72201 |

EduSubmit (9 ca):

| Ca | Yêu cầu | Kết quả thật |
|---|---|---|
| 1, 2 | `/health` của hai API | 200 Healthy |
| 3 | `GET :5300/` | 200, `machine` là `a3f59896a374` |
| 4 | nộp bài | 202, `submissionId` 72202, `Processing` |
| 5 | kết quả ở Notification.Api | 200 `Graded`, score 8 |
| 6 | trạng thái ở Submission.Api | 200 `Processing` |
| 7 | bài 99999 | 404 |
| 8 | JSON hỏng | 400 |
| 9 | nộp lúc RabbitMQ tắt | 500 |
