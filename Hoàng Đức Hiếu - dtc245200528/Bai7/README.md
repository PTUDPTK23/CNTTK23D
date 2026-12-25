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

API nộp bài ở 5200, thông báo ở 5300. Nếu 5300 bận, thêm `--urls http://localhost:15300` cho Notification.Api và `-- http://localhost:5200 http://localhost:15300` cho client, đổi @noti trong requests.http tương ứng. Bài đầu tiên 52801, SignalR trả điểm 8. Analytics đếm các sự kiện trong phiên chạy.

Gửi 8 ca trong requests.http lần lượt, chờ khoảng 3 giây sau ca 3 trước khi gửi ca 5. Mã HTTP đã kiểm tra qua HTTP cục bộ: 200, 200, 202, 200, 200, 404, 404, 400. Submission.Api giữ Processing. Notification.Api lưu Graded sau khi chấm. Có thể thêm queue riêng cho Submission.Api nhận submission.graded để cập nhật trạng thái.

BT3: mỗi thông báo ghi một dòng JSON vào notifications.jsonl. Nếu hết dung lượng hoặc mất quyền ghi, requeue ngay sẽ lặp lỗi liên tục nên worker từ chối tin với requeue=false.

## Phá thử

### Dự đoán trước khi chạy

- PT1: chỉ order.# nhận order.created.v2.
- PT2: hai sự kiện chờ trong hàng đợi, bật Notification.Api sẽ nhận lại.
- PT3: worker chấm được, client hết thời gian chờ.
- PT4: bật chống trùng xử lý một lần, bỏ kiểm tra xử lý hai lần.

### Kết quả quan sát

| Ca | Kết quả | Giải thích | Ảnh |
|---|---|---|---|
| PT1 | order.* nhận 0, order.# nhận 1 | Sau order còn hai từ created và v2. Dấu * chỉ khớp một từ, # khớp được cả hai. | ![PT1](anh/PT1.png) |
| PT2 | Ready lên 2. Khi mở lại, GET cả hai bài trả 200 | Queue đã bind trước khi dịch vụ ngừng nên vẫn lưu bản tin. Nếu chưa có queue khớp khi phát thì exchange không lưu để phát lại. | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | Máy khách chờ 15 giây rồi hết hạn | submission.grade thiếu d nên không khớp binding của Notification.Api. Publish không bắt buộc định tuyến đến queue thông báo. | ![PT3](anh/PT3.png) |
| PT4 | Cùng ID được xử lý 1 lần khi kiểm tra và 2 lần khi bỏ kiểm tra | TryAdd chỉ thành công lần đầu. Nếu không chống trùng, một khoản thanh toán có thể được ghi nhận hai lần. Bộ nhớ chống trùng mất khi khởi động lại. | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

## Ảnh chạy đúng

B1 – RabbitMQ mang MSSV:

![B1](anh/B1.png)

B2 – PubSubDemo: order.* 3, user.* 2, # 5:

![B2](anh/B2.png)

B3 – Bindings của demo.events:

![B3](anh/B3.png)

B4 – EduSubmit: máy khách nhận SignalR:

![B4](anh/B4.png)

B5 – Tab Connections:

![B5](anh/B5.png)

B6 – requests.http ca 5:

![B6](anh/B6.png)

B7 – Analytics.Worker (BT1):

![B7](anh/B7.png)
