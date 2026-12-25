# Bài 7 · Event-driven và Pub/Sub với RabbitMQ

Hoàng Đức Hiếu · dtc245200528 · CNTTK23D

## Chuẩn bị

.NET 10, Docker Desktop, REST Client. Khi chưa có broker, chạy:

    docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200528 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management

Trang quản trị http://localhost:15672 (guest/guest). Chạy mỗi lệnh dưới đây trong terminal riêng.

## PubSubDemo

Trong PubSubDemo, chạy ba subscriber trước rồi mới phát:

    dotnet run --project src/EventSubscriber -- "order.*"
    dotnet run --project src/EventSubscriber -- "user.*"
    dotnet run --project src/EventSubscriber -- "#"
    dotnet run --project src/EventPublisher

Mỗi subscriber có hàng đợi riêng. Kết quả đã chạy: 3, 2, 5 bản tin. Publisher hỗ trợ dup, v2 hoặc routing key và số lần phát.

## EventDrivenNotificationSystem

Trong EventDrivenNotificationSystem:

    dotnet run --project src/Submission.Api
    dotnet run --project src/Notification.Api
    dotnet run --project src/Grading.Worker
    dotnet run --project src/Analytics.Worker
    dotnet run --project src/Submission.RealtimeClient

API nộp bài ở 5200, thông báo ở 5300. Nếu 5300 bận, thêm `--urls http://localhost:15300` cho Notification.Api và `-- http://localhost:5200 http://localhost:15300` cho client, đổi @noti trong requests.http tương ứng. Lần thử dùng 15300. Bài đầu tiên 52801, SignalR trả điểm 8. Analytics đếm các sự kiện trong phiên chạy.

Gửi 8 ca trong requests.http lần lượt, chờ khoảng 3 giây sau ca 3 trước khi gửi ca 5. Mã HTTP đã kiểm tra qua HTTP cục bộ: 200, 200, 202, 200, 200, 404, 404, 400. Submission.Api giữ Processing. Notification.Api lưu Graded sau khi chấm. Có thể thêm queue riêng cho Submission.Api nhận submission.graded để cập nhật trạng thái.

BT3: mỗi thông báo ghi một dòng JSON vào notifications.jsonl. Nếu hết dung lượng hoặc mất quyền ghi, requeue ngay sẽ lặp lỗi liên tục nên worker từ chối tin với requeue=false.

## Phá thử

### Dự đoán trước khi chạy

- PT1: chỉ order.# nhận order.created.v2.
- PT2: hai sự kiện chờ trong hàng đợi, bật Notification.Api sẽ nhận lại.
- PT3: worker chấm được, client hết thời gian chờ.
- PT4: bật chống trùng xử lý một lần, bỏ kiểm tra xử lý hai lần.

### Kết quả quan sát

| Ca | Kết quả | Giải thích |
|---|---|---|
| PT1 | order.* nhận 0, order.# nhận 1 | Sau order còn hai từ created và v2. Dấu * chỉ khớp một từ, # khớp được cả hai. |
| PT2 | Ready lên 2. Khi mở lại, GET cả hai bài trả 200 | Queue đã bind trước khi dịch vụ ngừng nên vẫn lưu bản tin. Nếu chưa có queue khớp khi phát thì exchange không lưu để phát lại. |
| PT3 | Máy khách chờ 15 giây rồi hết hạn | submission.grade thiếu d nên không khớp binding của Notification.Api. Publish không bắt buộc định tuyến đến queue thông báo. |
| PT4 | Cùng ID được xử lý 1 lần khi kiểm tra và 2 lần khi bỏ kiểm tra | TryAdd chỉ thành công lần đầu. Nếu không chống trùng, một khoản thanh toán có thể được ghi nhận hai lần. Bộ nhớ chống trùng mất khi khởi động lại. |

Ảnh minh chứng đặt ở anh/ theo mã B1–B7, PT1, PT2a, PT2b, PT3, PT4a, PT4b.
