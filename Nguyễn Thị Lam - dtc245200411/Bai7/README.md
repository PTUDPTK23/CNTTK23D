# Bài 7 - Event-driven Pub/Sub với RabbitMQ

## B1. Khởi động RabbitMQ

### Ảnh PowerShell
![B1 - PowerShell](images/B1.png)

### Ảnh RabbitMQ Overview
![B1 - RabbitMQ Overview](images/Overview.png)
### B2. Chạy thử PubSubDemo

![B2 - PubSubDemo chạy 4 cửa sổ](images/B2.png)
### B3. Kiểm tra Bindings trên RabbitMQ

![B3 - RabbitMQ Bindings](images/B3.png)

## B4. EduSubmit nhận điểm qua SignalR

Ảnh chụp bốn terminal: `Submission.Api`, `Notification.Api`, `Grading.Worker` và máy khách. Máy khách nhận kết quả cho submission `41101`.

![B4 - EduSubmit nhận điểm qua SignalR](images/B4.png)

## B5. RabbitMQ Connections

![B5 - Grading.Worker và Notification.Api đang kết nối RabbitMQ](images/B5.png)

### PT1. Thí nghiệm routing key 3 cấp

**Dự đoán trước khi chạy:**

- Subscriber `order.*` sẽ không nhận được `order.created.v2` vì `*` chỉ khớp đúng một từ.
- Subscriber `order.#` sẽ nhận được `order.created.v2` vì `#` khớp không hoặc nhiều từ.

## PT2. Notification.Api tạm dừng

**Dự đoán trước khi chạy:**

- Tắt `Notification.Api`, nộp hai bài và để `Grading.Worker` chấm xong.
- Queue bền `edusubmit.notifications.submission-graded` vẫn tồn tại; dự kiến `Ready = 2`, `Consumers = 0`.
- Bật `Notification.Api` lại; dự kiến hai sự kiện được nhận và queue giảm về `Ready = 0`.

**Kết quả thực tế:** Chưa chạy trong phiên này vì Docker Engine trả `permission denied` khi kết nối named pipe. Ghi kết quả sau khi chạy được RabbitMQ.

Ảnh tự chụp: `images/PT2a.png` (queue Ready 2) và `images/PT2b.png` (Notification.Api nhận lại hai sự kiện).

## PT3. Routing key bị gõ sai

**Dự đoán trước khi chạy:**

- Tạm đổi routing key ở `Grading.Worker` từ `submission.graded` thành `submission.grade`.
- Worker vẫn chấm và in dòng đã phát, nhưng binding của Notification.Api không khớp; máy khách dự kiến chờ hết 15 giây.
- Khôi phục routing key đúng `MessagingNames.SubmissionGradedRoutingKey` sau thử nghiệm.

**Kết quả thực tế:** Chưa chạy trong phiên này vì Docker Engine chưa truy cập được. Ghi kết quả sau khi chạy.

Ảnh tự chụp: `images/PT3.png` (dòng code sai, log Worker và máy khách hết thời gian chờ).
