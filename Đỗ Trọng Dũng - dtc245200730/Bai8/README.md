# Bài 8 – Vận hành hệ thống bằng Docker Compose

**Đỗ Trọng Dũng · dtc245200730**

| Thư mục | Nội dung |
|---|---|
| `OpsDemo` | WebApi (5000) gọi BackendWorker (5100): cấu hình phân lớp, health check, timeout + retry, Idempotency-Key, dừng êm |
| `EduSubmitCompose` | EduSubmit Bài 7 chạy bằng compose: RabbitMQ, Submission.Api (5200), Notification.Api (5300), Grading.Worker, Analytics.Worker, máy khách |

## Cách chạy

Docker chạy trong WSL Ubuntu. Máy có Docker Desktop thì bỏ phần `wsl -u root -d Ubuntu --`. Chạy từng hệ thống, xong thì `down` để trả cổng.

```powershell
cd OpsDemo
wsl -u root -d Ubuntu -- docker compose up -d --build
wsl -u root -d Ubuntu -- docker compose ps
wsl -u root -d Ubuntu -- docker compose down
```

```powershell
cd EduSubmitCompose
wsl -u root -d Ubuntu -- docker compose --profile client build
wsl -u root -d Ubuntu -- docker compose up -d
wsl -u root -d Ubuntu -- docker compose run --rm realtime-client
wsl -u root -d Ubuntu -- docker compose down
```

Trang quản trị RabbitMQ: http://localhost:15672 (`guest` / `guest`). Mỗi thư mục có `requests.http` (18 ca và 9 ca). Giờ trong log container là giờ UTC, chậm hơn đồng hồ máy 7 tiếng.

## Ảnh các bước

| Ảnh | Nội dung |
|---|---|
| B1 | OpsDemo chạy bằng hai cửa sổ `dotnet run`, ca 4 trả 200<br>![B1](anh/B1.png) |
| B2 | OpsDemo trong compose: 2 container healthy, ca 3 có `runMode: docker-compose`<br>![B2](anh/B2.png) |
| B3 | Retry: vẫn 200 nhưng mất 1782 ms, log có "Thu lai lan 1", "Thu lai lan 2"<br>![B3](anh/B3.png) |
| B4 | EduSubmit: các container đang chạy, 3 container healthy, cột PORTS<br>![B4](anh/B4.png) |
| B5 | Máy khách trong container nộp bài 73001 và nhận điểm; tab Connections<br>![B5](anh/B5.png) |
| B6 | `requests.http` ca 5: bài 73002 `Graded`, 8 điểm<br>![B6](anh/B6.png) |

## Phá thử

| Ca | Thao tác | Dự đoán | Kết quả thật | Ảnh | Giải thích |
|---|---|---|---|---|---|
| PT1 | Bật `lose-reply`, POST không có khóa (a), rồi POST có Idempotency-Key (b) | Không có khóa thì chắc bị làm hai lần, có khóa thì chỉ một lần | (a) Job 73001 thành 2 task: #1 và #2. (b) Job 73002 chỉ có task #3, phản hồi có `replay: true` | ![PT1a](anh/PT1a.png) ![PT1b](anh/PT1b.png) | Lỗi bỏ sót khi gửi: Backend làm xong nhưng phản hồi mất. WebApi chỉ thấy HTTP 500 nên thử lại POST (sau 873 ms và 1185 ms). Không có khóa, Backend tưởng là yêu cầu mới nên làm lần hai. Có khóa, Backend nhận ra yêu cầu cũ và trả lại kết quả cũ, nên gửi mấy lần cũng như một lần (lũy đẳng) |
| PT2 | Dừng grading-worker, nộp 3 bài với `--no-deps`, rồi bật lại | Bài vẫn nộp được, chỉ là chấm chậm, bật worker lại thì chấm tiếp | Bài 73006, 73007, 73008 vẫn được nhận. Hàng `edusubmit.grading.jobs` có Ready 3, Consumers 0. Bật lại thì chấm đủ 3 bài lúc 09:12:02, 09:12:04, 09:12:06 | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) | Lỗi một phần: chỉ worker chết, API và RabbitMQ vẫn chạy nên vẫn nộp được, người dùng chỉ thấy quá thời gian chờ điểm. Job nằm trong hàng đợi bền nên không mất, worker lên lại thì chấm theo đúng thứ tự nộp |
| PT3 | Dừng rabbitmq, gửi ca 9 và ca 1, rồi bật lại và nộp bài mới | Không nộp được bài vì API cần RabbitMQ, /health chắc cũng báo lỗi | Nộp bài trả 500, `/health` vẫn 200 Healthy, `ps` vẫn ghi submission-api healthy. Bật lại thì bài 73010 được chấm 8 điểm, còn bài 73009 trả 404 | ![PT3a](anh/PT3a.png) ![PT3b](anh/PT3b.png) | RabbitMQ là phụ thuộc chung nên nó chết thì không nộp được. `/health` chỉ hỏi tiến trình còn sống không, không hỏi RabbitMQ, nên vẫn báo khỏe. Worker và Notification.Api tự kết nối lại, không cần khởi động lại. Bài 73009 chưa vào được hàng đợi nên mất, người dùng phải nộp lại |
| PT4 | Đổi `RabbitMq__HostName` của grading-worker thành `localhost` | Worker không kết nối được RabbitMQ nên không chấm được bài | grading-worker `Exited (139)`, log báo không kết nối được `127.0.0.1:5672`. Các container khác vẫn chạy | ![PT4](anh/PT4.png) | Trong container, `localhost` là chính container đó, mà container worker không có RabbitMQ. Bài 7 dùng `localhost` được vì worker chạy thẳng trên máy thật, nơi cổng 5672 được mở ra. Trong compose phải gọi bằng tên service `rabbitmq` |

Sau PT4 đã sửa lại thành `rabbitmq`.

## Ba câu giải thích

**1. Image và container khác nhau thế nào?**

Image là gói đóng sẵn gồm chương trình và mọi thứ nó cần, chỉ để đọc. Container là một lần chạy của image đó. Giống như class và object: một image tạo được nhiều container. Trên máy em:

```text
> docker images
REPOSITORY                   TAG            IMAGE ID       SIZE
edusubmit/realtime-client    bai8           837320d391a2   303MB
edusubmit/grading-worker     bai8           ee010ef2c0d5   302MB
edusubmit/notification-api   bai8           cc692e59da11   342MB
edusubmit/submission-api     bai8           f6fa108b8775   342MB
rabbitmq                     3-management   e582c0bc7766   392MB

> docker compose ps
NAME                                        IMAGE                             STATUS
edusubmit-dtc245200730-grading-worker-1     edusubmit/grading-worker:bai8     Up 1 second
edusubmit-dtc245200730-notification-api-1   edusubmit/notification-api:bai8   Up 7 minutes (healthy)
edusubmit-dtc245200730-rabbitmq-1           rabbitmq:3-management             Up About a minute (healthy)
edusubmit-dtc245200730-submission-api-1     edusubmit/submission-api:bai8     Up 7 minutes (healthy)
```

`realtime-client` có image nhưng không có trong `ps`, vì nó chỉ chạy khi gọi `docker compose run` rồi tự xóa container. Ở PT4, container grading-worker bị tạo lại nên chỉ mới `Up 1 second`, còn image vẫn là `ee010ef2c0d5`.

**2. Vì sao phải viết `RabbitMq__HostName: rabbitmq` mà không phải `localhost`?**

Mỗi container như một máy riêng, `localhost` trong đó là chính nó. Compose tạo mạng nội bộ và dịch tên service `rabbitmq` ra địa chỉ của container RabbitMQ. Ở ảnh [PT4](anh/PT4.png), em đổi thành `localhost` thì `edusubmit-dtc245200730-grading-worker-1` tìm RabbitMQ ở `127.0.0.1:5672`, bị từ chối kết nối và thoát với mã 139. Đổi lại `rabbitmq` thì chạy được.

**3. Ở PT1, một job thành hai task là dạng lỗi gì? Idempotency-Key sửa thế nào?**

Đó là lỗi bỏ sót khi gửi: Backend đã làm xong nhưng phản hồi không tới WebApi. WebApi không phân biệt được "chưa làm" với "làm rồi mà mất phản hồi" nên gửi lại. Job 73001 không có khóa nên bị làm hai lần, thành task #1 và #2. Job 73002 gửi kèm khóa `dtc245200730-bai-01`: lần gửi lại, Backend thấy khóa đã có nên trả lại task #3 với `replay: true`, không tạo thêm. Tổng cộng Backend có 3 task cho 2 job.

## Phần làm thêm: BT4

Thêm `analytics-worker` vào `compose.yaml` và `docker/Analytics.Worker.Dockerfile`, không sửa Grading.Worker. Exchange `edusubmit.submission.events` có thêm hàng đợi `edusubmit.analytics.submission-events` nhận cả `submission.received` và `submission.graded`.

![B7](anh/B7.png)
