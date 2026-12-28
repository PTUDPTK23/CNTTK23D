# Bài 7 – Event-driven và Pub/Sub

- Sinh viên: Nguyễn Xuân Hải
- MSSV: DTC245200551
- Lớp: CNTTK23D
- Công nghệ: .NET 10, RabbitMQ 3 Management, SignalR, REST.
- Repo lớp: thư mục `Bai7/`. PR: **Bai7 - DTC245200551 - Nguyễn Xuân Hải**.

## 1. Mục tiêu và cách chạy

- PubSubDemo: topic exchange `demo.events`, publisher phát 5 sự kiện; subscriber `order.*`, `user.*`, `#` nhận lần lượt 3, 2, 5. Có chế độ v2, dup, khóa 3 cấp.
- EduSubmit: Submission.Api (5200) trả 202, Grading.Worker nhận job, phát `submission.graded`, Notification.Api (5300) nhận sự kiện rồi gửi SignalR cho nhóm theo mã bài nộp.
- BT1: Analytics.Worker nghe thêm `submission.received` và `submission.graded` từ hàng đợi riêng.
- BT3 tùy chọn: Notification.Api ghi JSONL khi bật cấu hình `--Notifications:WriteJsonl=true`.
- Mã bài nộp đầu dự kiến: **55101**. EventId demo có dạng **EVT-0551-xxxxxx**.
- Làm theo `HUONG_DAN_CHUP_ANH.md` để build, chạy và chụp bằng máy thật.

## 2. Bảng minh chứng

> Các ảnh B1–B6 và PT1–PT4 được chụp khi chạy thực tế ngày 25/12/2026. Lưu PNG/JPG ≤ 1 MB trong `anh/`, giữ đồng hồ và MSSV.

| Ảnh | Kết quả mong đợi | Minh chứng |
|---|---|---|
| B1 | RabbitMQ có hostname rmq-dtc245200551 | ![B1](anh/B1.png) |
| B2 | Publisher 5; order.* 3, user.* 2, # 5 | ![B2](anh/B2.png) |
| B3 | demo.events có 3 bindings | ![B3](anh/B3.png) |
| B4 | Client nhận SignalR; cùng mã bài trên 4 cửa sổ | ![B4](anh/B4.png) |
| B5 | Connections: Grading.Worker và Notification.Api có MSSV | ![B5](anh/B5.png) |
| B6 | Ca 5 HTTP 200, Graded, score, studentId | ![B6](anh/B6.png) |
| B7 (cộng điểm) | Analytics nhận hai loại event | Chưa có ảnh kiểm thử |

## 3. Các ca phá thử

Ghi dự đoán của em trước khi chạy. Bảng phân biệt dự đoán và kết quả quan sát từ ảnh.

| Ca | Thao tác | Dự đoán trước khi chạy (sửa nếu em dự đoán khác) | Kết quả thật (điền từ ảnh) | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | Phát order.created.v2 | order.* không nhận, order.# và # nhận | EVT-0551-29483c lúc 09:20:10; order.* không nhận, order.# và # mỗi bên nhận 1. | * khớp đúng một từ; # khớp 0 hoặc nhiều từ. | ![PT1](anh/PT1.png) |
| PT2 | Dừng Notification.Api, nộp hai bài, bật lại | Ready 2, Consumers 0; bật lại nhận hai sự kiện | 55104 và 55105; Ready 2, Consumers 0; sau bật lại Ready 0, Consumers 1, nhận cả hai (10:02:42). | Queue durable, autoDelete=false, binding vẫn tồn tại; bản tin persistent chờ consumer. | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | Worker phát submission.grade | Worker vẫn phát, client hết 15 giây | 55106, 10:07:47 nộp, 10:07:49 chấm điểm 8; client hết thời gian chờ. | Key không khớp binding submission.graded; mandatory=false nên việc không có queue nhận không báo lỗi cho publisher. | ![PT3](anh/PT3.png) |
| PT4 | Phát dup có/không TryAdd | Có TryAdd xử lý 1 lần; bỏ TryAdd xử lý 2 lần | EVT-0551-868bf4: bỏ qua bản trùng; EVT-0551-d58b9a: nhận hai lần khi tắt kiểm tra. | At-least-once có thể giao trùng. Dùng EventId để bỏ qua bản trùng nhưng vẫn ack. | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

## 4. Kiểm thử REST

Chạy tệp `EventDrivenNotificationSystem/requests.http` trong VS Code (REST Client). Nếu ca 3 trả id mới, thay `@id` bằng mã đó.

| Ca | Kiểm tra | Mong đợi | Thực tế (điền sau khi chạy) |
|---|---|---|---|
| 1 | GET Submission.Api / | 200 | Chưa có kết quả xác nhận |
| 2 | GET Notification.Api / | 200 có MSSV | Chưa có kết quả xác nhận |
| 3 | POST bài nộp | 202 Processing | 202 Accepted, Processing, ID 55103 |
| 4 | GET trạng thái ở API | 200 Processing | Chưa có kết quả xác nhận |
| 5 | GET thông báo ở Notification.Api | 200 Graded + score | 200 OK, Graded, score 8, ID 55103 |
| 6 | GET thông báo ID 99999 | 404 | Chưa có kết quả xác nhận |
| 7 | GET bài nộp ID 99999 | 404 | Chưa có kết quả xác nhận |
| 8 | POST dữ liệu không hợp lệ | 400 | Chưa có kết quả xác nhận |
| 9 (tùy chọn) | SignalR negotiate | 200 có connectionId | Chưa có kết quả xác nhận |

## 5. Ba câu giải thích

**Câu 1. Sự kiện khác yêu cầu thế nào? Tại sao worker không gọi Notification.Api qua HTTP?**

Yêu cầu là mệnh lệnh gửi đến một bên nhận xác định, ví dụ POST bài nộp; sự kiện diễn tả việc đã xảy ra, không chỉ định ai phải nhận. Worker chỉ publish sự kiện về bài đã chấm lên topic exchange, còn Notification.Api tự bind và nhận. Nhờ đó có thể thêm Analytics.Worker mà không đổi Grading.Worker. Luồng từ B4 (điền mã và giờ thật):

```text
Client -> POST Submission.Api -> 202 (Processing)
                 |
                 v
        edusubmit.grading.jobs
                 |
                 v
         Grading.Worker: chấm
                 |
                 v
       edusubmit.submission.events
               topic
                 |
        submission.graded
                 |
      Notification.Api -> SignalR -> Client
                 |
                 +-- GET thông báo (ca 5)
```

Dẫn chứng: bài 55102 lúc 09:47:10, score 8; B6: 55103, score 8 ở B4/B6.

**Câu 2. Vì sao mỗi subscriber có hàng đợi riêng? So với Bài 6.**

Bài 6 nhiều worker cùng nghe một queue để chia việc; mỗi job được một worker xử lý bình thường. Bài 7 mỗi dịch vụ có queue riêng và binding riêng, nên cùng một sự kiện có bản sao ở mọi queue khớp. B2 dự kiến order.* nhận 3, user.* nhận 2, # nhận 5. PT1 dự kiến order.* không nhận order.created.v2, order.# và # đều nhận. Dẫn chứng thực tế: order.* 3, user.* 2, # 5; PT1: EVT-0551-29483c.

**Câu 3. Vì sao phát trước rồi mới ack? Subscriber phải làm gì khi RabbitMQ giao ít nhất một lần?**

Nếu ACK trước rồi worker sập trước khi publish thì job đã bị xóa, kết quả không tới bên nhận. Publish trước rồi ACK giúp giảm cửa sổ mất tin; muốn xác nhận broker nhận publish trong hệ thống thực tế cần publisher confirms và xử lý lỗi. Nếu worker chết sau publish nhưng trước ACK, job có thể được giao lại, tạo tin trùng. Subscriber cần idempotency: lưu EventId đã xử lý, bỏ qua bản trùng và vẫn ACK. PT4 minh chứng EVT-0551-868bf4 và EVT-0551-d58b9a. Kho chống trùng demo chỉ ở RAM; hệ thống thật nên lưu bền hoặc dùng khóa duy nhất, outbox/inbox.

## 6. Bài tập mở rộng

- BT1: Analytics.Worker có hàng đợi `edusubmit.analytics.submission-events` riêng, bind hai routing key. Submission.Api phát thêm submission.received. Không đổi worker chấm để thêm bên nhận. Dẫn chứng B7: chưa kiểm thử bằng ảnh.
- BT2: thí nghiệm PT2 ở trên.
- BT3: chạy Notification.Api với `--Notifications:WriteJsonl=true`. Mỗi sự kiện hợp lệ ghi một dòng JSON vào notifications.jsonl. Nếu ghi tệp lỗi, NACK và requeue=false để tránh vòng lặp lỗi vô hạn. Sản xuất nên bổ sung dead-letter exchange/queue để lưu tin thất bại và xử lý lại có kiểm soát. Nếu không có DLX, bản tin bị loại bỏ. Bản học tập chưa tạo DLX.
- BT4 (thảo luận, không thay kiến trúc chính): Nếu worker trực tiếp POST /notify qua REST, thêm Analytics sẽ phải bổ sung lời gọi và xử lý phản hồi ở worker. Khi Notification.Api bị tắt, lời gọi HTTP thất bại; cần retry/lưu tạm hoặc mất kết quả. Pub/sub chỉ phát theo contract; queue đã bind giữ sự kiện khi subscriber tắt. Worker không cần URL của subscriber.
- Mở rộng trạng thái: có thể cho Submission.Api một queue bền riêng bind submission.graded, cập nhật store bằng mã bài nộp. Worker vẫn không gọi Submission.Api. Bài này giữ API Processing theo đúng ca 4 của đề.

## Nguồn yêu cầu

Bài 7 – Bài giảng Event-driven Pub/Sub, các slide 58–65 (nộp bài, tiêu chí).
Bài 7 – Hướng dẫn sinh viên, phần 2–5, phụ lục và bảng ca test.

**Lưu ý:** Hai solution đã build thành công trên máy sinh viên theo log đã gửi. Các ca REST chưa có kết quả xác nhận được ghi rõ. Mã nguồn nộp giữ routing key đúng và kiểm tra trùng.
