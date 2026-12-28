# Bài 8 – Vận hành bằng Docker Compose

- Họ tên: Hoàng Đức Hiếu
- MSSV: dtc245200528

## 1. Cách chạy

Mở Docker Desktop trước. Hai hệ thống nằm ở hai thư mục, tắt cái này rồi mới bật cái kia.

**OpsDemo** (WebApi :5000, BackendWorker :5100)

```powershell
cd OpsDemo
docker compose up -d --build
docker compose ps
docker compose down
```

**EduSubmitCompose** (Submission.Api :5200, Notification.Api :5300, RabbitMQ :15672)

```powershell
cd EduSubmitCompose
docker compose --profile client build
docker compose up -d
docker compose ps
docker compose run --rm realtime-client
docker compose down
```

Mỗi thư mục có `requests.http` để gửi từng ca kiểm thử.

## 2. Ảnh kết quả

| Ảnh | Nội dung |
|---|---|
| ![B1](anh/B1.png) | O3: WebApi gọi Backend bằng `dotnet run`, ca 4 trả 200 |
| ![B2](anh/B2.png) | O8: 2 container healthy, `runMode` = docker-compose |
| ![B3](anh/B3.png) | O9: ca 6 vẫn 200 nhờ thử lại, log có "Thu lai lan 1, 2" |
| ![B4](anh/B4.png) | E5: 4 container EduSubmit, 3 healthy |
| ![B5](anh/B5.png) | E6: máy khách trong container nhận điểm, tab Connections |
| ![B6](anh/B6.png) | E7: ca 5 trả 200 Graded |

## 3. Phá thử

Cột "Dự đoán" suy ra từ lý thuyết trong bài giảng, để so với kết quả thật.

| Ca | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1a | Backend mất phản hồi, POST không có Idempotency-Key | Có 2 task: POST không lũy đẳng, WebApi gửi lại thì Backend làm thêm lần nữa | Ca 13 trả 201 sau 1149 ms, chỉ thấy job 52801. Nhưng danh sách task có **2 task** (#1 và #2) cùng của job 52801. Log WebApi: "Thu lai lan 1 sau 1069 ms. Ly do: HTTP 500" | Lỗi **bỏ sót khi gửi** (omission): Backend đã tạo task #1 xong nhưng phản hồi bị mất. WebApi chỉ thấy lỗi 500, không biết việc đã xong, nên thử lại POST. POST không lũy đẳng, lại không có khóa để nhận ra yêu cầu trùng, nên Backend tạo thêm task #2 | [PT1a](anh/PT1a.png) |
| PT1b | Backend mất phản hồi, POST có Idempotency-Key | Có 1 task: Backend nhận ra khóa cũ và trả lại kết quả cũ | Ca 15 trả job 52802, `taskNo` 3, `replay: true`, sau 1052 ms. Danh sách chỉ có **1 task** (#3) của job 52802. WebApi vẫn thử lại 1 lần | Vẫn mất phản hồi và vẫn thử lại như PT1a. Khác ở chỗ hai lần gửi mang cùng khóa `dtc245200528-bai-01`: Backend thấy khóa cũ thì trả kết quả cũ, không tạo task mới. Nhờ vậy gửi lại bao nhiêu lần cũng chỉ có một task (lũy đẳng) | [PT1b](anh/PT1b.png) |
| PT2 | Dừng Grading.Worker, nộp 3 bài, bật lại | Vẫn nộp được bài nhưng chưa có điểm. Bài nằm chờ trong hàng đợi, bật lại worker thì được chấm | Máy khách nộp 52803, được Processing, rồi báo "Qua thoi gian cho" sau 15 giây. Nộp thêm 52804, 52805 vẫn 202. Hàng `edusubmit.grading.jobs`: Ready 3, Consumers 0. Bật lại worker: chấm 52803, 52804, 52805 lúc 09:23:24, :26, :28 | Đây là **lỗi một phần**: chỉ worker dừng, còn Submission.Api, Notification.Api và RabbitMQ vẫn chạy nên vẫn nhận bài. Người dùng nộp được nhưng chưa có điểm. Bài không mất vì nằm chờ trong hàng đợi bền (durable). Worker bật lại thì lấy ra chấm theo thứ tự nộp, mỗi bài 2 giây | [PT2a](anh/PT2a.png), [PT2b](anh/PT2b.png) |
| PT3 | Dừng RabbitMQ, nộp bài, bật lại | Nộp bài bị lỗi vì API không gửi được vào hàng đợi. `/health` vẫn 200 vì chỉ kiểm tra tiến trình còn sống | Ca 9 trả **500** sau 4029 ms, nhưng ca 1 `/health` vẫn **200 Healthy** và `ps` vẫn ghi submission-api healthy. Bật lại RabbitMQ: bài mới 52807 được chấm 8 điểm. Bài 52806 nộp lúc tắt vẫn Processing | RabbitMQ là **phụ thuộc chung**, nó dừng thì không gửi được bài đi chấm. `/health` chỉ hỏi "tiến trình còn sống không", không hỏi RabbitMQ, nên vẫn xanh. Các dịch vụ tự kết nối lại, không phải khởi động lại chúng. Bài 52806 đã được API ghi nhận nhưng chưa vào hàng đợi, nên worker không bao giờ thấy và bài kẹt ở Processing | [PT3a](anh/PT3a.png), [PT3b](anh/PT3b.png) |
| PT4 | Đặt `RabbitMq__HostName: localhost` cho worker | Worker không kết nối được, vì `localhost` trong container là chính container đó | Worker thoát ngay: `Exited (139)`. Log: `BrokerUnreachableException`, `Connection refused`. 3 container còn lại vẫn Up. Sửa lại `rabbitmq` thì worker Up | Trong container, `localhost` là chính container đó. Container worker không chạy RabbitMQ nên cổng 5672 không ai nghe, kết nối bị từ chối. Bài 7 dùng `localhost` được vì mọi chương trình chạy trên cùng một máy và RabbitMQ mở cổng 5672 ra máy đó | [PT4](anh/PT4.png) |

## 4. Trả lời câu hỏi

**Câu 1. Image khác container thế nào?**

Image là bản đóng gói chỉ đọc gồm chương trình và những thứ cần để chạy. Container là một lần chạy của image đó. Trên máy em, `docker images` có `edusubmit/grading-worker:bai8` (302 MB), còn `docker compose ps` có container `edusubmit-dtc245200528-grading-worker-1` tạo từ image này. Ở PT2, em dừng container thì nó thành `Exited (143)` nhưng image vẫn còn, nên bật lại được ngay mà không phải build. Ở PT4, Compose bỏ container cũ và tạo container mới từ chính image đó, chỉ khác cấu hình.

**Câu 2. Vì sao `RabbitMq__HostName` là `rabbitmq` chứ không phải `localhost`?**

Mỗi container có mạng riêng, nên `localhost` trong container worker chỉ trỏ về chính nó. `rabbitmq` là tên service trong `compose.yaml`; Compose đặt các container vào chung một mạng và cho tìm nhau bằng tên service. PT4 cho thấy điều đó: đổi thành `localhost` thì worker báo `Connection refused` và thoát với mã 139, đổi lại `rabbitmq` thì chạy bình thường.

**Câu 3. Ở PT1, vì sao một job thành hai task, và Idempotency-Key xử lý thế nào?**

Backend tạo xong task #1 của job 52801 nhưng phản hồi bị mất. WebApi không phân biệt được "chưa làm" với "làm rồi mà mất phản hồi", nên gửi lại POST và Backend tạo thêm task #2. Khi có Idempotency-Key, lần gửi lại mang đúng khóa cũ. Backend nhớ khóa này đã xử lý nên trả lại task #3 với `replay: true`, không tạo task mới. Vì vậy job 52802 chỉ có một task dù được gửi hai lần.
