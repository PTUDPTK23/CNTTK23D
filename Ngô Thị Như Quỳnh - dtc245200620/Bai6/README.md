# Bài 6 – RabbitMQ và Worker Service

Ngô Thị Như Quỳnh – dtc245200620 – CNTTK23D

## Cách chạy

Mở Docker Desktop. Nếu chưa có container `edusubmit-rabbitmq`, chạy lệnh sau trong PowerShell.

```powershell
docker run -d --name edusubmit-rabbitmq --rm -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
```

Mở [RabbitMQ Management](http://localhost:15672) bằng tài khoản `guest`, mật khẩu `guest`. Chọn **Queues and Streams**. Cổng 5672 dùng cho ứng dụng, 15672 dùng để xem hàng đợi.

Từ thư mục bài, mở PowerShell và chạy khi chưa bật worker.

```powershell
cd TaskQueueDemo
dotnet build TaskQueueDemo.slnx
dotnet run --project src/MessageSender -- 5
```

Mở hai cửa sổ PowerShell khác trong `TaskQueueDemo`. Mỗi cửa sổ chạy một lệnh.

```powershell
dotnet run --project src/TaskProcessor
dotnet run --project src/TaskProcessor -- --Worker:Name=W2
```

Ở cửa sổ gửi, thử tiếp hai trường hợp lỗi.

```powershell
dotnet run --project src/MessageSender -- 1 tam-thoi
dotnet run --project src/MessageSender -- hong
```

Nhấn Ctrl+C để dừng từng worker. Khi học xong, chạy `docker stop edusubmit-rabbitmq`. Container dùng `--rm` nên sẽ bị xóa khi dừng.

## Kết quả

Hai project cùng dùng `TaskMessage` và tên `demo.task.queue` từ Messaging.Contracts. MessageSender gửi JSON dạng UTF-8, đặt `Persistent = true`. Cả hai bên khai báo hàng đợi với `durable: true`, `exclusive: false`, `autoDelete: false`.

Khi gửi 5 việc và chưa có worker, Ready = 5, Unacked = 0.

![Hàng đợi trước khi bật worker](docs/ready-5.png)

Trong lần chụp cửa sổ PowerShell, W1 làm việc 1, 2, 4 và W2 làm việc 3, 5. Mỗi worker nhận tối đa một việc chưa xác nhận. Xử lý xong mới gửi ack. Việc `tam-thoi` được W2 trả lại hàng đợi rồi W1 nhận và xử lý xong. JSON hỏng bị loại với `requeue: false`.

![Hàng đợi sau khi xử lý](docs/ready-0.png)

Worker đọc cấu hình từ `src/TaskProcessor/appsettings.json`. Mặc định tên W1, mỗi việc 2 giây, prefetch bằng 1. Có thể đặt biến môi trường `RabbitMQ__HostName` cho cả hai bên. Mỗi worker dùng một kết nối lâu dài và thử kết nối lại sau 10 giây nếu mất kết nối. Sau khi khởi động lại ứng dụng RabbitMQ trong container, cả hai consumer kết nối lại và W2 xử lý được việc mới.

## Phá thử

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| Gửi khi chưa bật RabbitMQ | Không gửi được | BrokerUnreachableException | Không có broker nhận kết nối ở cổng 5672. |
| Bỏ lệnh ack rồi tắt worker | Việc quay lại hàng đợi | Unacked = 1. Tắt worker thì Ready = 1, Unacked = 0 | Kênh đóng khi việc chưa được xác nhận. |
| Cho worker nghe nhầm demo.task.queue.sai | Worker chờ dù còn việc | Có 2 hàng đợi. Hàng đúng còn 1 việc, hàng sai có 1 consumer | Worker tự khai báo hàng đợi khác. |
| Khai báo lại cùng tên với durable = false | Broker từ chối | 406 PRECONDITION_FAILED | Hàng đợi đã có durable = true. |
| Bật autoAck rồi dừng worker giữa chừng | Việc bị mất | Trước và sau khi dừng đều Ready = 0, Unacked = 0 | Broker xem việc đã xong ngay lúc giao. |

## EduSubmit

Từ thư mục `Bai6/AsyncQueueSubmissionSystem`, mở hai cửa sổ PowerShell khi RabbitMQ đang chạy.

```powershell
dotnet build AsyncQueueSubmissionSystem.slnx
dotnet run --project src/Submission.Api
```

Trong cửa sổ còn lại:

```powershell
dotnet run --project src/Grading.Worker
```

Gửi các yêu cầu trong [requests.http](AsyncQueueSubmissionSystem/requests.http). Chạy các ca lỗi riêng trước hoặc sau luồng chạy đúng. Để thử ngắt worker giữa lúc chấm, đặt `$env:GRADING_DELAY_SECONDS = '30'` trước khi bật worker. Để phân biệt hai máy chấm, đặt `$env:WORKER_NAME` ở mỗi cửa sổ.

### Ba câu giải thích

1. **Vì sao trả `202 Accepted` thay vì `200 OK`?** Khi nhận bài, API đưa yêu cầu chấm vào hàng đợi RabbitMQ rồi trả lời ngay. Lúc đó API mới xác nhận đã nhận bài, còn worker có thể vẫn đang chờ lấy bài để chấm. Vì vậy `202 Accepted` diễn tả đúng trạng thái đang chờ xử lý. Nếu API chờ chấm xong rồi trả kết quả ngay trong cùng yêu cầu thì `200 OK` mới phù hợp. Phản hồi có `statusUrl` để tra cứu. Trong bản thực hành một chiều, API giữ trạng thái `Processing` và điểm được in ở worker.
2. **Bài đi qua các bước nào?** Client gửi POST → API cấp mã → RabbitMQ lưu việc trong `edusubmit.grading.jobs` → worker nhận và chấm → worker gửi ack sau khi xử lý.
3. **Ready và Unacked khác nhau thế nào?** Ready là số việc còn chờ giao. Unacked là số việc đã giao nhưng chưa xác nhận. Nếu worker dừng trước khi ack, RabbitMQ đưa việc về hàng đợi để giao lại. Các worker chia việc trên cùng một queue.

`priority` mặc định là 1, nhận từ 1 đến 3 và được in ở worker. Mức ngoài khoảng trả 400. Giá trị này phục vụ bài thực hành và chưa thay đổi thứ tự lấy việc.

### Ảnh chạy đúng

CD1, CD2 và PT1–PT4 được chụp khi chạy commit mã nguồn 57e89c2. Ảnh trang Queues được chụp lại ở commit b9a6dae. Ảnh BT2, BT4 là kết quả lần chạy trước.

- [CD1 – Submission.Api và mã HTTP](anh/CD1.png)
- [CD2 – Grading.Worker chấm và ack](anh/CD2.png)
- [RabbitMQ Management – tab Queues](anh/CD2-RabbitMQ.png)

### Phá thử EduSubmit

| Ca | Thao tác | Dự đoán | Kết quả chạy | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | Gửi thiếu answerText khi worker bật | API nhận, worker báo lỗi | 202, Unacked = 1 | Bản demo giữ trường hợp lỗi theo yêu cầu quan sát. Dừng worker rồi dọn riêng thông điệp thử trước khi chạy ca khác. | ![PT1](anh/PT1.png) |
| PT2 | Dừng RabbitMQ bằng stop_app rồi gửi POST | API báo lỗi kết nối | 500 BrokerUnreachableException | API phụ thuộc vào broker để gửi việc. | ![PT2](anh/PT2.png) |
| PT3 | Dừng worker đang chấm, bật worker khác | Bài được giao lại | Unacked từ 1 về 0, Ready lên 1. Worker mới in GIAO LAI rồi ack. | Broker chỉ bỏ việc khỏi queue sau khi nhận ack. | ![PT3a](anh/PT3a.png) ![PT3b](anh/PT3b.png) |
| PT4 | Tắt worker, nộp 3 bài rồi bật lại | Ba bài chờ rồi được chấm | Ba POST 202, Ready từ 3 về 0. Worker in ba kết quả chấm. | Bên gửi và bên chấm chạy độc lập. | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

### BT2 – Ba worker chấm 10 bài

Tắt các worker, nộp 10 bài rồi bật ba Grading.Worker với WORKER_NAME lần lượt là W1, W2 và W3. RabbitMQ có Ready = 10 trước khi bật worker. Sau khi chấm xong, Ready = 0 và Unacked = 0.

| Worker | Mã bài đã chấm | Số bài |
|---|---|---:|
| W1 | 1001, 1002, 1004, 1007, 1010 | 5 |
| W2 | 1003, 1005, 1008 | 3 |
| W3 | 1006, 1009 | 2 |
| Tổng | 10 mã khác nhau, đủ từ 1001 đến 1010 | 10 |

Mỗi bài được một worker xử lý. Kết quả lần này chia 5, 3, 2 vì các worker không kết nối cùng lúc. Prefetch = 1 giới hạn mỗi worker ở một bài chưa ack, không đảm bảo số bài chia đều.

![BT2 – Kết quả chia bài](anh/BT2.png)

### BT4 – Hai loại worker nghe chung hàng đợi

Trong lần thử, Grading.Worker chấm bài 1011 và 1012. Notification.Worker nhận bài 1013 và 1014, ghi nhật ký và ack. Hàng đợi về 0 nhưng hai bài do Notification.Worker nhận chưa được chấm.

Hai worker nghe chung edusubmit.grading.jobs sẽ chia nhau thông điệp. Nếu cần thông báo sau khi chấm, Grading.Worker nên gửi sự kiện SubmissionGraded qua một fanout exchange. Dịch vụ thông báo và dịch vụ nhật ký dùng queue riêng, mỗi queue nhận một bản sao của sự kiện.

Để chạy lại BT4, dùng hàng đợi thử đang trống rồi gửi 4 bài. Mở Grading.Worker ở một terminal và chạy dotnet run --project src/Notification.Worker ở terminal khác, từ thư mục AsyncQueueSubmissionSystem. Notification.Worker chỉ dùng để thử BT4 nên được để ngoài solution chính. Dừng worker này trước khi chạy bài bình thường.

![BT4 – Hai worker chia thông điệp](anh/BT4.png)
