# Bài 8 – Vận hành hệ thống phân tán với Docker Compose

Nguyễn Đức Mạnh – dtc245200152 · .NET 10 · Docker Desktop · RabbitMQ 3-management

| Thư mục | Nội dung |
|---|---|
| `OpsDemo/` | WebApi :5000 gọi BackendWorker :5100. Cấu hình phân lớp, health check, retry, Idempotency-Key |
| `EduSubmitCompose/` | Hệ thống EduSubmit của Bài 7, 4 container chạy bằng một lệnh |
| `anh/` | Ảnh chụp trên máy của em |

## 1. Cách chạy

Mở Docker Desktop trước. MSSV nằm trong tệp `.env` của mỗi thư mục.

OpsDemo:

```powershell
cd OpsDemo
docker compose up -d --build
docker compose ps
docker compose logs -f webapi
docker compose down
```

EduSubmitCompose:

```powershell
cd EduSubmitCompose
docker compose up -d --build
docker compose ps
docker compose run --rm realtime-client
docker compose down
```

Các ca test nằm trong `requests.http` của mỗi thư mục (mở bằng VS Code + REST Client). Trang quản trị RabbitMQ: http://localhost:15672 (guest/guest).

## 2. Ảnh từng bước

| Ảnh | Nội dung | Kết quả trên máy em |
|---|---|---|
| B1 | 2 cửa sổ `dotnet run` + ca 4 | 200, WebApi gọi được Backend ![B1](anh/B1.png) |
| B2 | OpsDemo: `docker compose ps` + ca 3 | 2 container healthy, `runMode` là `docker-compose` ![B2](anh/B2.png) |
| B3 | Ca 6 + log thử lại | Thử lại 2 lần (sau 574 ms và 2042 ms), lần 3 được, tổng 2740 ms ![B3](anh/B3.png) |
| B4 | EduSubmit: `docker compose ps` | 4 container Up, 3 cái healthy (worker không có health check) ![B4](anh/B4.png) |
| B5 | Máy khách trong container + tab Connections | Bài 15202: nộp 08:38:06, có điểm 08:38:08 ![B5](anh/B5.png) |
| B6 | Ca 5 | Bài 15201: 200 Graded, score 8 ![B6](anh/B6.png) |

Ở B5, kết nối `172.18.0.1` và hàng đợi `conference.tickets` (ảnh PT2a, PT2b, PT4) là của một chương trình luyện tập khác em đang chạy trên máy, không thuộc bài này.

Giờ trong log container là giờ UTC, chậm hơn giờ Việt Nam 7 tiếng.

## 3. Phá thử

Cột Dự đoán được ghi và commit trước khi chạy PT1–PT4.

| Ca | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | OpsDemo, `lose-reply` 1 lần: POST không khóa (a), rồi POST có `Idempotency-Key` (b) | (a) WebApi nhận 500 nên gửi lại, Backend không biết là yêu cầu cũ nên một job thành 2 task. (b) Backend nhận ra khóa cũ nên chỉ có 1 task | (a) Job 15203: ca 13 trả 201 sau 391 ms, ca 16 đếm được **2 task** (#1, #2). (b) Job 15204: ca 15 trả 200, `replay: true`, sau 936 ms, chỉ có **1 task** (#3) | Đúng dự đoán. Backend đã tạo task nhưng phản hồi bị mất, đây là lỗi bỏ sót (khi gửi). WebApi chỉ thấy HTTP 500 nên thử lại sau 365 ms, không biết việc đã làm xong. Có khóa `dtc245200152-bai-01` thì Backend nhận ra yêu cầu cũ (log `TRUNG KHOA - tra lai ket qua cu`) và trả lại task #3 | ![PT1a](anh/PT1a.png) ![PT1b](anh/PT1b.png) |
| PT2 | EduSubmit: dừng grading-worker, nộp 3 bài, bật lại | API vẫn trả 202, máy khách chờ quá giờ vì không có điểm. 3 bài nằm chờ trong hàng đợi; bật lại worker thì chấm đủ cả 3 | Máy khách nộp 15204 lúc 08:40:13, hết 15 giây thì in `Qua thoi gian cho thong bao SubmissionGraded`. Ca 4 gửi 2 lần vẫn 202 (15205, 15206). Hàng `edusubmit.grading.jobs`: Ready 3, Consumers 0. Bật lại worker: chấm 15204, 15205, 15206 lúc 08:41:29, :31, :33 | Đúng dự đoán. Đây là lỗi một phần: worker chết nhưng API, RabbitMQ, Notification.Api vẫn chạy, người dùng nộp được bài, chỉ chưa có điểm. Bài không mất vì nằm trong hàng đợi bền (cột Features có chữ D). Worker chấm lần lượt theo thứ tự nộp, mỗi bài cách nhau 2 giây | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | EduSubmit: dừng rabbitmq, gửi ca 9 và ca 1, bật lại, nộp bài mới | Nộp bài lỗi 500 vì API không gửi được job; `/health` vẫn 200 vì chỉ hỏi tiến trình API. Bật lại RabbitMQ thì bài mới được chấm | Ca 9: **500** sau 4012 ms. Ca 1: **200 Healthy** sau 5 ms. `ps -a`: rabbitmq `Exited (0)`, submission-api vẫn `Up (healthy)`. Bật lại RabbitMQ, bài 15209 nộp 08:45:31, có điểm 08:45:33. Bài nộp lúc tắt (15208): ca 6 vẫn `Processing`, ca 5 trả 404 | Đúng dự đoán, nhưng em không đoán trước chuyện bài 15208 kẹt mãi ở `Processing`: API lưu bài trước, gửi job sau và lỗi ở bước gửi, nên không có job nào để chấm. RabbitMQ là phụ thuộc chung, nó dừng thì không nộp được bài. `/health` chỉ hỏi tiến trình API còn sống không, không hỏi RabbitMQ, nên "healthy" chưa chắc dùng được. Worker và Notification.Api tự kết nối lại, không phải khởi động lại | ![PT3a](anh/PT3a.png) ![PT3b](anh/PT3b.png) |
| PT4 | `RabbitMq__HostName: localhost` cho grading-worker | Worker tìm RabbitMQ trong chính container của nó, không có nên báo lỗi kết nối rồi thoát. Các dịch vụ khác vẫn chạy | `ps -a`: grading-worker `Exited (139)`, 3 container còn lại vẫn `Up (healthy)`. Log: `BrokerUnreachableException`, `Connection refused`, địa chỉ `127.0.0.1:5672`. Đã sửa lại `rabbitmq`, worker `Up` | Đúng dự đoán. Trong container, `localhost` là chính container đó, mà trong container worker không có RabbitMQ nào nên bị từ chối kết nối. Worker không bắt lỗi này nên thoát luôn | ![PT4](anh/PT4.png) |

Ca PT3 em chạy 2 lần vì lần đầu ảnh thiếu bảng `ps`. Bài 15207 của lần đầu cũng kẹt ở `Processing` giống 15208.

## 4. Ba câu giải thích

**Câu 1. Image khác container thế nào?**

Image là gói chỉ đọc chứa chương trình đã publish và .NET runtime. Container là một lần chạy của image, có tên, trạng thái và mạng riêng. Xóa container thì image vẫn còn, chạy lại được ngay.

`docker images` (kích thước nằm ở image):

```
REPOSITORY:TAG                              IMAGE ID       SIZE
edusubmit/submission-api:bai8               12054ef130f6   342MB
edusubmit/notification-api:bai8             f6bfbb716138   342MB
edusubmit/grading-worker:bai8               ff50423e2b1f   302MB
edusubmit/realtime-client:bai8              7dd8d4e5c7cd   303MB
rabbitmq:3-management                       e582c0bc7766   392MB
```

`docker compose ps` (trạng thái nằm ở container):

```
NAME                                        IMAGE                             STATUS
edusubmit-dtc245200152-grading-worker-1     edusubmit/grading-worker:bai8     Up 3 minutes
edusubmit-dtc245200152-notification-api-1   edusubmit/notification-api:bai8   Up 9 minutes (healthy)
edusubmit-dtc245200152-rabbitmq-1           rabbitmq:3-management             Up 31 seconds (healthy)
edusubmit-dtc245200152-submission-api-1     edusubmit/submission-api:bai8     Up 9 minutes (healthy)
```

Image `realtime-client` có trong bảng trên nhưng không có container ở bảng dưới, vì nó chỉ chạy khi gọi `docker compose run --rm` và chạy xong thì bị xóa. Mỗi lần gọi tạo một container mới từ cùng image đó, ví dụ `...-run-16ce3b65362b` ở B5 và `...-run-bd32ac3a22ea` ở PT3b.

Image của worker nhỏ hơn API khoảng 40 MB vì dùng `runtime`, không cần `aspnet`.

**Câu 2. Vì sao `RabbitMq__HostName` là `rabbitmq`, không phải `localhost`?**

Mỗi container có mạng riêng, nên `localhost` trong container worker là chính worker. Compose đặt các container vào chung một mạng và cho gọi nhau bằng tên service, nên `rabbitmq` trỏ đúng sang container RabbitMQ. Ở PT4, em đổi thành `localhost` thì worker tìm `127.0.0.1:5672`, bị `Connection refused` và thoát với mã 139.

Ở Bài 7 dùng `localhost` vẫn chạy vì các dịch vụ chạy thẳng trên máy em bằng `dotnet run`, còn RabbitMQ mở cổng 5672 ra máy đó.

Code không phải sửa: biến môi trường `RabbitMq__HostName` ghi đè khóa `RabbitMq:HostName`, dấu `__` thay cho dấu `:`.

**Câu 3. Vì sao ở PT1 một job thành 2 task? Idempotency-Key sửa thế nào?**

Đây là lỗi bỏ sót: Backend làm xong task #1 nhưng phản hồi không về tới WebApi (bài giả lập bằng cách trả 500). WebApi không phân biệt được "chưa làm" với "làm rồi mà mất phản hồi", nên gửi lại. Backend coi đó là yêu cầu mới và tạo task #2 cho cùng job 15203.

Khi có `Idempotency-Key`, cả hai lần gửi mang cùng khóa `dtc245200152-bai-01`. Backend nhớ khóa này đã tạo task #3, nên lần hai chỉ trả lại task #3 với `replay: true`. Job 15204 vì vậy chỉ có 1 task. Đó là lũy đẳng: gửi một lần hay nhiều lần thì kết quả vẫn như nhau.

GET thử lại thoải mái vì chỉ đọc. POST tạo dữ liệu nên chỉ nên thử lại khi có khóa. Bài này Backend giữ khóa trong RAM nên khởi động lại là mất; hệ thống thật nên lưu vào CSDL.
