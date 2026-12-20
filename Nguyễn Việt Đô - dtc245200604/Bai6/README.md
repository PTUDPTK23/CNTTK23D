# Bài 6 – RabbitMQ và Worker Service

Nguyễn Việt Đô – DTC245200604 – CNTT K23D

## Chạy bài

Em chạy trên Ubuntu WSL với .NET 10 và RabbitMQ. Nếu chưa có container, tạo như sau:

```bash
docker run -d --name edusubmit-rabbitmq -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
```

Nếu đã tạo container, dùng `docker start edusubmit-rabbitmq`. Mở [RabbitMQ Management](http://127.0.0.1:15672/#/queues) để xem các hàng đợi.

- Trong `TaskQueueDemo`, chạy `dotnet build` rồi `dotnet run --project src/MessageSender`. Khi chưa bật worker, 5 việc nằm chờ trong `demo.task.queue`. Mở một terminal khác chạy `dotnet run --project src/TaskProcessor` để xử lý.
- Trong `AsyncQueueSubmissionSystem`, chạy `dotnet build`. Mở hai terminal: `dotnet run --project src/Submission.Api --no-launch-profile` và `dotnet run --project src/Grading.Worker`. Các request mẫu nằm trong [requests.http](AsyncQueueSubmissionSystem/requests.http).

![CD1 – API nhận bài và worker chấm](anh/CD1.png)

![CD2 – RabbitMQ, cột Ready và Unacked](anh/CD2.png)

## Ba câu giải thích

1. **Vì sao POST trả `202 Accepted` thay vì `200 OK`?** Client gửi bài → API kiểm tra dữ liệu → API đưa việc vào RabbitMQ và trả `202` kèm `Location` → worker nhận và chấm bài → worker ACK. Lúc POST trả về, API mới nhận bài để chấm nền, chưa chờ kết quả chấm. `202` nói rõ công việc đã được tiếp nhận nhưng chưa hoàn tất; `200` chỉ nói yêu cầu thành công, không thể hiện bài còn chờ chấm. Client dùng URL trong `Location` để hỏi trạng thái. GET có thể trả `200` vì việc **đọc trạng thái** đã thành công, dù bài vẫn là `Processing`. Bài này chưa có luồng cập nhật điểm từ worker về API.
2. **Worker tắt thì bài đi đâu?** Nếu RabbitMQ vẫn chạy, bài còn trong hàng đợi. `Ready` là việc chưa giao; `Unacked` là việc đã giao nhưng chưa có ACK. Worker bật lại thì xử lý các bài chờ. Nếu mất kết nối trước ACK, RabbitMQ có thể giao lại việc đó.
3. **Ba worker nhận 10 bài thế nào?** Các worker dùng chung hàng đợi và `prefetch=1`; mỗi worker nhận thêm việc khi còn chỗ. Lượt thử chia 4/3/3 như bảng dưới, không phải tỷ lệ cố định. Bài đã giao mà chưa ACK có thể được xử lý lại.

| Worker | Mã bài đã chấm | Số bài |
|---|---|---:|
| W1 | 1001, 1004, 1007, 1010 | 4 |
| W2 | 1002, 1005, 1008 | 3 |
| W3 | 1003, 1006, 1009 | 3 |

BT4: `Grading.Worker` và `Notification.Worker` nghe chung queue thì chia việc, không cùng nhận một bản. Muốn cả hai đều nhận, nối hai queue riêng vào một fanout exchange.

## Phá thử

PT1: chạy API và Grading.Worker với `PhaThu__PT1=true` rồi gửi ca thiếu `answerText` trong `requests.http`. Worker giữ bài chưa ACK 40 giây để quan sát, sau đó NACK không đưa lại. Tắt chế độ thử khi chạy bình thường; request thiếu `answerText` lúc đó trả `400`.

| Thao tác và dự đoán | Kết quả quan sát | Giải thích | Ảnh |
|---|---|---|---|
| PT1: Bỏ `answerText`, API vẫn nhận bài, worker báo lỗi | `202`, worker báo thiếu nội dung, `Unacked=1` | Chế độ thử bỏ kiểm tra trường này ở API; worker phát hiện lỗi trước ACK. | ![PT1](anh/PT1.png) |
| PT2: Tắt RabbitMQ rồi POST, dự đoán lỗi máy chủ | `500`, log có `BrokerUnreachableException` | API không gửi được việc vào hàng đợi nên không trả `202`. Đã khởi động lại broker sau khi thử. | ![PT2](anh/PT2.png) |
| PT3: Dừng worker đang chấm, dự đoán bài được giao lại | `Unacked=1` → `Ready=1`; worker mới in `GIAO LAI` và chấm tiếp | Broker đưa việc chưa ACK về hàng đợi khi consumer mất kết nối. | ![PT3a](anh/PT3a.png) ![PT3b](anh/PT3b.png) ![PT3c](anh/PT3c.png) |
| PT4: Tắt worker, nộp 3 bài rồi bật lại | Ba POST trả `202`; `Ready=3` → `Ready=0` | API nhận bài khi worker đang tắt; worker bật lại xử lý hết. | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |
