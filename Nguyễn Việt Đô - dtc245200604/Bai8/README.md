# Bài 8 – Vận hành ứng dụng với Docker Compose

Nguyễn Việt Đô – `dtc245200604` – CNTT K23D

## OpsDemo

Trong `OpsDemo`, chạy `docker compose up -d --build`, xem `docker compose ps` rồi gửi từng ca trong `requests.http`. WebApi ở cổng `5000`, BackendWorker ở `5100`; trong Compose, WebApi gọi `http://backendworker:8080`. Dừng bằng `docker compose down` khi thử xong.

- O3: `GET /api/status` trả `200` và có MSSV. Khi BackendWorker dừng, WebApi vẫn chạy và trả `503` cho yêu cầu này. [B1](anh/B1.png)
- O4–O5: đối số dòng lệnh ghi đè `DEMO_RunMode`. Khi BackendWorker dừng, `/health` vẫn `200` nhưng `/health/ready` trả `503`: sống không đồng nghĩa với sẵn sàng.
- O8–O9: `/api/config` trả `runMode: docker-compose`; khi Backend trả lỗi hai lần, WebApi thử lại và ca 6 vẫn trả `200` sau 1.647 giây trong lần chạy kiểm tra. [B2](anh/B2.png) · [B3](anh/B3.png)

## EduSubmitCompose

Trong `EduSubmitCompose`, chạy `docker compose up -d --build`, kiểm tra `docker compose ps`, rồi chạy `docker compose run --build --rm realtime-client`. API nộp bài ở cổng `5200`, API thông báo ở `5300`, trang RabbitMQ ở `15672`. Nếu cổng RabbitMQ đang bị chiếm, dừng đúng broker thực hành cũ trước khi bật stack; không dừng các dịch vụ không liên quan.

Ứng dụng dùng lại nghiệp vụ Bài 7: Submission.Api gửi việc qua RabbitMQ, Grading.Worker phát kết quả, Notification.Api nhận và gửi SignalR. [B4](anh/B4.png). Máy khách nhận SignalR cho bài `60401`, điểm `8`; gọi API thông báo cho cùng mã trả `200`, `Graded` và `studentId: dtc245200604`. Submission.Api giữ `Processing` vì không nhận ngược sự kiện kết quả.

## Phá thử

| Ca | Thao tác | Dự đoán | Kết quả thật | Giải thích và ảnh |
|---|---|---|---|---|
| PT1a | Giả lập mất phản hồi, POST không có khóa | WebApi thử lại; Backend có thể tạo hai task. | HTTP `201`; job `60401` có task `1` và `2`. | Backend đã ghi task lần đầu nhưng trả lỗi; retry thực hiện thêm một lần. [PT1a](anh/PT1a.png) |
| PT1b | Giả lập mất phản hồi, POST có `Idempotency-Key` | Retry nhưng Backend chỉ giữ một task. | HTTP `200` khi trả kết quả đã xử lý; job `60402` chỉ có task `3`, `replay: true`. | Backend dùng lại task gắn với khóa cũ, nên yêu cầu thử lại không tạo task thứ hai. [PT1b](anh/PT1b.png) |
| PT2 | Dừng Grading.Worker, nộp ba bài rồi chạy lại worker | API vẫn nhận bài; các bài chờ trong queue. | `60402`, `60403`, `60404` đều được tiếp nhận; `Ready=3`, `Consumers=0`. Bật Worker lại: ba bài lần lượt `Graded`, `Ready=0`, `Consumers=1`. | Chỉ khâu chấm dừng; API vẫn gửi được vào RabbitMQ. |
| PT3 | Dừng RabbitMQ rồi thử nộp và gọi `/health`; sau đó bật lại | Nộp lỗi nhưng tiến trình API có thể vẫn sống. | POST trả `500`, `/health` trả `200 Healthy`. Sau khi RabbitMQ khỏe lại, bài mới `60406` trả `202` và được chấm điểm `6`. | RabbitMQ là phụ thuộc của thao tác nộp. Liveness không xác nhận broker đang nhận kết nối. |
| PT4 | Dùng Compose override, đặt `RabbitMq__HostName: localhost` riêng cho Grading.Worker | Worker không kết nối; dùng lại `rabbitmq` sẽ chạy được. | Worker `Exited (139)` với lỗi kết nối RabbitMQ. Bỏ override và tạo lại Worker: `Up`. | `localhost` chỉ trỏ về chính container; `rabbitmq` là tên dịch vụ trên mạng Compose. |

Ảnh hiện có: B1–B4, PT1a và PT1b. B2–B4 và PT1a/PT1b là ảnh cửa sổ, không phải ảnh toàn màn hình. Chưa có ảnh B5, B6 và PT2–PT4.
