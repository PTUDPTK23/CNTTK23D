# Bài 6 · Xử lý bất đồng bộ với RabbitMQ và Worker Service

Bài thực hành gồm [TaskQueueDemo](TaskQueueDemo/TaskQueueDemo.slnx) để thử publish, ACK và NACK, cùng [EduSubmit](AsyncQueueSubmissionSystem/AsyncQueueSubmissionSystem.slnx) để nhận bài qua HTTP và chấm ở worker. Dự án dùng .NET 10 và RabbitMQ.Client 7.2.2.

## Khởi động

Trong PowerShell tại thư mục chứa README, bật Docker Desktop rồi tạo broker:

```powershell
docker run -d --name edusubmit-rabbitmq -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 -v edusubmit-bai6-data:/var/lib/rabbitmq rabbitmq:3-management
dotnet build TaskQueueDemo/TaskQueueDemo.slnx
dotnet build AsyncQueueSubmissionSystem/AsyncQueueSubmissionSystem.slnx
```

Nếu container đã được tạo từ lần chạy trước, dùng `docker start edusubmit-rabbitmq`. Mở [RabbitMQ Management](http://localhost:15672) và đăng nhập bằng `guest` / `guest`. Các chương trình mặc định kết nối broker cục bộ. Có thể đổi địa chỉ qua biến môi trường `RabbitMQ__HostName`.

```powershell
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged consumers durable
```

- **Ready** là số thông điệp chờ giao.
- **Unacked** là số thông điệp đã giao và đang chờ ACK hoặc NACK. Khi kênh đóng trước ACK, broker đưa thông điệp trở lại hàng đợi để giao lại.
- Hàng đợi durable và thông điệp persistent giữ công việc qua lần khởi động lại broker khi dữ liệu của broker được giữ lại.

## TaskQueueDemo

Gửi 5 việc khi chưa bật bên nhận. Quan sát `demo.task.queue` có Ready = 5 nếu bắt đầu từ hàng đợi rỗng.

```powershell
dotnet run --project TaskQueueDemo/src/MessageSender -- 5
```

Mở hai cửa sổ PowerShell, mỗi cửa sổ chạy một lệnh dưới đây.

```powershell
dotnet run --project TaskQueueDemo/src/TaskProcessor -- --Worker:Name=W1
dotnet run --project TaskQueueDemo/src/TaskProcessor -- --Worker:Name=W2
```

Sau khi worker xử lý hết, Ready và Unacked đều về 0. Chạy thêm ba ca:

```powershell
dotnet run --project TaskQueueDemo/src/MessageSender -- 1 tam-thoi
dotnet run --project TaskQueueDemo/src/MessageSender -- hong
dotnet run --project TaskQueueDemo/src/MessageSender -- 1 "Cham bai" 3
```

Ca `tam-thoi` NACK với requeue=true ở lần giao đầu. Lần giao lại hiện `GIAO LAI` rồi ACK sau khi xử lý. JSON hỏng bị NACK với requeue=false. Tác vụ ưu tiên 3 được worker xử lý trong một giây theo bài luyện tập. Ctrl+C in số việc đã xử lý và số lần NACK.

## EduSubmit

Chạy API và worker ở hai cửa sổ. Để thử nhận bài khi worker tắt, chỉ chạy lệnh đầu.

```powershell
dotnet run --project AsyncQueueSubmissionSystem/src/Submission.Api --no-launch-profile -- --urls http://localhost:5000
dotnet run --project AsyncQueueSubmissionSystem/src/Grading.Worker
```

Dùng [requests.http](AsyncQueueSubmissionSystem/requests.http) với tiện ích REST Client hoặc gửi các yêu cầu tương đương bằng công cụ HTTP. Chạy yêu cầu nộp bài trước yêu cầu hỏi trạng thái để điền `statusUrl` tự động.

```mermaid
sequenceDiagram
    participant Client as Máy khách
    participant API as Submission.Api
    participant MQ as RabbitMQ
    participant Worker as Grading.Worker
    Client->>API: 1. POST bài nộp
    API->>API: Kiểm tra dữ liệu và cấp mã
    API->>MQ: 2. Publish GradingJobMessage
    MQ-->>API: Xác nhận publish
    API-->>Client: 3. 202 + Location + statusUrl
    MQ->>Worker: 4. Giao việc để chấm
    Worker->>MQ: 5. ACK sau khi chấm xong
```

202 xác nhận bài đã được tiếp nhận để xử lý sau. API dùng lại kết nối và kênh, publish vào default exchange với routing key `edusubmit.grading.jobs`. Mỗi worker giữ tối đa một thông điệp chưa ACK và ghi điểm chấm mô phỏng sau khoảng hai giây. RabbitMQ xóa thông điệp sau ACK.

`GET /api/submissions/{id}` đọc trạng thái trong bộ nhớ của API. Theo luồng một chiều của bài giảng, trạng thái giữ `Processing` sau khi worker in điểm. Khởi động lại API sẽ mất dữ liệu trạng thái trong bộ nhớ. `POST /api/submissions/sync-demo` trả 200 kèm điểm sau khoảng hai giây để so sánh.

### BT1 · Mức ưu tiên

Hợp đồng HTTP và AMQP đặt `Priority` ở cuối với mặc định 1. API chấp nhận 1–3 và trả 400 nếu gửi 9. Với giá trị 3, kiểm tra dòng `Nhan #… (priority=3)` và dòng `Da cham` của worker. Trường này là dữ liệu bài nộp. RabbitMQ vẫn dùng hàng đợi thường.

### Thí nghiệm 1 · Nộp bài khi worker tắt

Dừng các Grading.Worker và Notification.Worker, bắt đầu với hàng đợi rỗng rồi nộp ba bài hợp lệ. Kiểm tra ba phản hồi 202 và chụp tab Queues ở trạng thái Ready = 3, Unacked = 0. Bật Grading.Worker rồi đợi ba dòng `Da cham` và kiểm tra hàng đợi về 0.

Lần kiểm thử tại máy này nhận 202 sau 102 ms ở yêu cầu đầu và 8 ms ở hai yêu cầu tiếp theo. Ca đồng bộ mất khoảng 2 giây.

### BT2 · Ba worker, mười bài

Mở ba cửa sổ PowerShell. Ở mỗi cửa sổ, đặt `WORKER_NAME` lần lượt là W1, W2 và W3 trước khi chạy Grading.Worker. Chờ cả ba in `Dang lang nghe` rồi gửi nhanh 10 bài:

```powershell
1..10 | ForEach-Object {
    Invoke-RestMethod -Method Post -Uri 'http://localhost:5000/api/submissions' `
        -ContentType 'application/json' -Body (@{
            assignmentId = 6
            studentId = "SV$_"
            answerText = 'Bai nop de thu ba worker cung nghe mot hang doi.'
        } | ConvertTo-Json -Compress)
}
```

Đối chiếu mười mã trả về với các dòng `Da cham` từ ba cửa sổ. Lần chạy dưới đây ghi đủ 10 mã duy nhất sau 8,1 giây. Mỗi lần chạy có thể phân công khác.

| Worker | Mã bài đã chấm | Số bài |
| --- | --- | ---: |
| W1 | 1005, 1008, 1011 | 3 |
| W2 | 1004, 1007, 1010, 1013 | 4 |
| W3 | 1006, 1009, 1012 | 3 |
| Tổng | 10 mã duy nhất | 10 |

Mỗi delivery được cấp cho một consumer. Prefetch 1 giúp worker rảnh tiếp tục lấy việc. Nếu mất kết nối trước ACK, công việc có thể xuất hiện lần nữa vì cơ chế giao ít nhất một lần.

### BT3 · Tắt worker trước ACK

Chỉ bật W1, đặt `$env:GRADING_DELAY_SECONDS = '10'` trong cửa sổ của nó rồi nộp một bài. Khi W1 in `Nhan`, quan sát Ready = 0 và Unacked = 1. Dừng W1 trước khi hết 10 giây và quan sát Ready = 1, Unacked = 0. Bật W2 để thấy `GIAO LAI` với cùng mã bài. Sau ACK, hai bộ đếm về 0. Chụp tab Queues ở từng mốc để lấy minh chứng.

### BT4 · Notification.Worker cùng nghe hàng đợi

Chỉ trong thí nghiệm BT4, chạy thêm:

```powershell
dotnet run --project AsyncQueueSubmissionSystem/src/Notification.Worker
```

Nộp bốn bài và đối chiếu mã trong log của hai tiến trình. Hai consumer chia cùng hàng đợi. Những mã bị Notification.Worker nhận và ACK chỉ xuất hiện trong log ghi nhật ký, khiến chúng không được chấm. Trong lần kiểm thử, Grading.Worker chấm 1015, còn Notification.Worker nhận 1016, 1017 và 1018.

Giữ `edusubmit.grading.jobs` cho các worker chấm. Sau khi chấm, Grading.Worker có thể phát sự kiện `SubmissionGraded` vào exchange fanout. Dịch vụ thông báo và dịch vụ nhật ký bind mỗi dịch vụ một hàng đợi riêng vào exchange để mỗi bên nhận một bản sao của sự kiện.

## Ba câu giải thích

1. **Vì sao API trả 202 và người dùng chờ bao lâu?** API trả 202 sau khi RabbitMQ xác nhận nhận việc. Người dùng chờ thời gian gửi vào hàng đợi, còn worker vẫn chấm khoảng hai giây. API đồng bộ giữ kết nối trong cả thời gian chấm.
2. **Điều gì xảy ra nếu worker tắt lúc nhiều sinh viên nộp bài?** Khi RabbitMQ hoạt động, các việc đã gửi nằm ở Ready. Worker bật lại lấy từng việc. Hàng đợi durable và thông điệp persistent giúp giữ công việc qua lần khởi động lại RabbitMQ khi broker còn dữ liệu trên đĩa.
3. **Ba worker xử lý mười bài thế nào?** Các worker chia việc trên cùng hàng đợi, mỗi delivery chỉ đến một worker. Prefetch 1 giới hạn mỗi worker ở một thông điệp chưa ACK. Nếu worker tắt trước ACK, thông điệp được giao lại nên một bài có thể được xử lý hơn một lần.

## Ảnh chạy đúng

| Ảnh | Nội dung |
| --- | --- |
| ![CD1](anh/CD1.png) | Windows Terminal có POST 202, log API và log Grading.Worker chấm cùng mã bài. |
| ![CD2](anh/CD2.png) | RabbitMQ Management ở tab Queues and Streams, thấy cột Ready và Unacked. |

## Phá thử

Chạy từng ca với hàng đợi trống. Trong cửa sổ chứa thao tác, chạy `Get-Location` và `git rev-parse --short HEAD` trước khi chụp. Lưu ảnh tự chụp vào `anh/` với đúng tên. Khi PT1 đã chụp xong, dừng worker rồi bật lại để thông điệp thiếu dữ liệu được NACK khi giao lại.

| Ca | Thao tác | Dự đoán | Kết quả quan sát | Giải thích | Ảnh |
| --- | --- | --- | --- | --- | --- |
| PT1 | Bật Grading.Worker và gửi ca thiếu `answerText` trong `requests.http`. | API 202, worker báo lỗi, Unacked = 1. | API trả 202 cho bài 1002. Worker in lỗi thiếu `answerText`. Ready = 0, Unacked = 1. | API đưa bài chưa đủ dữ liệu vào queue trong ca này. Worker phát hiện lỗi sau khi nhận và giữ delivery đầu để quan sát. | ![PT1](anh/PT1.png) |
| PT2 | Chạy `docker stop edusubmit-rabbitmq`, rồi gửi bài hợp lệ khi API vẫn chạy. Sau khi chụp, khởi động lại broker bằng `docker start edusubmit-rabbitmq`. | 500 và `BrokerUnreachableException`. | API trả 500 với tiêu đề `BrokerUnreachableException`. Log API ghi cùng loại lỗi. | API chưa thể xác nhận publish khi broker tắt. | ![PT2](anh/PT2.png) |
| PT3 | Chạy W1 với `GRADING_DELAY_SECONDS=60`, gửi một bài. Chụp PT3a khi W1 đang chấm. Dừng W1 trước ACK, xem Ready lên 1 rồi bật W2, xem log `GIAO LAI`. | Unacked = 1 chuyển sang Ready = 1. W2 chấm cùng mã. | W1 giữ một delivery chưa ACK. Sau khi dừng, Ready = 1, Unacked = 0. W2 nhận lại đúng mã 1005 và hoàn tất. | Broker đưa thông điệp trở về hàng đợi khi kênh của W1 đóng trước ACK. | ![PT3a](anh/PT3a.png) ![PT3b](anh/PT3b.png) |
| PT4 | Tắt worker, nộp 3 bài đúng, chụp PT4a. Bật worker, đợi chấm đủ 3 bài rồi chụp PT4b. | Ba phản hồi 202, Ready từ 3 về 0. | Ba bài 1006, 1007, 1008 đều trả 202. Ready = 3 khi worker tắt. Khi W3 chấm xong, Ready và Unacked đều về 0. | RabbitMQ giữ việc trong lúc chưa có consumer. | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |
