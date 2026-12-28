# Bài 6 – Hàng đợi RabbitMQ và Worker Service

**Sinh viên:** Dương Quốc Huy  
**MSSV:** dtc245200173  
**Lớp:** CNTT K23D

## 1. Cấu trúc bài

- TaskQueueDemo: Messaging.Contracts, MessageSender, TaskProcessor.
- AsyncQueueSubmissionSystem (EduSubmit): EduSubmit.Contracts, Submission.Api, Grading.Worker.
- AsyncQueueSubmissionSystem/requests.http: 10 ca gọi HTTP.

## 2. Các bước thực hiện

### Bước 1 – Khởi động RabbitMQ

Mở Docker Desktop, đợi Docker chạy rồi mở PowerShell:

```powershell
docker run -d --name edusubmit-rabbitmq -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
docker ps
```

Nếu container đã được tạo, dùng `docker start edusubmit-rabbitmq`. Trang quản trị tại http://localhost:15672 (guest/guest).

### Bước 2 – Làm TaskQueueDemo

Tạo hai project thực thi và thư viện Messaging.Contracts. Lớp TaskMessage chứa ID, tên việc, độ ưu tiên và thời điểm tạo. Sender gửi JSON vào hàng đợi durable; mỗi message đặt Persistent = true.

Mở hai terminal ở thư mục TaskQueueDemo:

```powershell
dotnet run --project src/TaskProcessor -- --Worker:Name=W1
```

```powershell
dotnet run --project src/MessageSender -- 5
dotnet run --project src/MessageSender -- 1 tam-thoi
dotnet run --project src/MessageSender -- hong
```

Worker chỉ ACK sau khi xong; gặp lỗi tạm thời NACK và giao lại; JSON hỏng bị NACK không đưa lại hàng đợi.

![TaskProcessor nhận, ACK, NACK và giao lại](anh/TaskQueueDemo.png)

### Bước 3 – Làm EduSubmit API

Tạo hợp đồng GradingJobMessage và endpoint POST /api/submissions. API cấp submissionId, gửi message bền vững, chờ broker xác nhận rồi trả 202 và đường dẫn trạng thái.

Mở terminal ở AsyncQueueSubmissionSystem:

```powershell
dotnet run --project src/Submission.Api -- --urls http://localhost:5000
```

### Bước 4 – Làm Grading.Worker

Worker lấy từng bài với prefetch=1, chấm giả lập 2 giây rồi ACK. Điểm dựa trên độ dài câu trả lời (80 ký tự: 10, 40: 8, 12: 6, còn lại: 3).

```powershell
dotnet run --project src/Grading.Worker
```

![API trả 202 và worker chấm thành công](anh/CD1.png)

### Bước 5 – Kiểm tra HTTP

Mở requests.http trong VS Code và chạy các ca. Nộp bài hợp lệ trả 202, trạng thái Processing; GET ID không tồn tại trả 404; JSON sai và priority ngoài 1–3 trả 400. Bản giáo trình chưa có vòng phản hồi từ worker nên GET tiếp tục trả Processing.

![HTTP kiểm tra GET, 404, JSON lỗi, priority và sync-demo](anh/HTTP.png)

### Bước 6 – Kiểm tra hàng đợi và các ca phá thử

Mở RabbitMQ Management tại tab Queues. Ready là số việc đang đợi; Unacked là số việc đã trao cho worker nhưng chưa ACK.

![RabbitMQ Management sau khi chấm xong](anh/CD2.jpg)

## 3. Ba câu hỏi giải thích

**1. Vì sao API trả 202 Accepted thay vì 200 OK?**

API đã nhận bài và gửi tới broker nhưng quá trình chấm chưa hoàn tất. 202 cùng statusUrl báo rằng máy khách có thể kiểm tra trạng thái sau. Việc chấm vẫn cần khoảng 2 giây.

**2. Luồng nộp và chấm bài gồm những bước nào?**

1. Client POST dữ liệu lên Submission.Api (đồng bộ).
2. API cấp ID và tạo GradingJobMessage.
3. API publish vào RabbitMQ, nhận xác nhận, trả 202 cho client.
4. Grading.Worker lấy việc và chấm (bất đồng bộ).
5. Worker ACK khi hoàn thành; RabbitMQ xoá message khỏi hàng đợi.

**3. Ready và Unacked khác nhau thế nào?**

Ready đếm message chưa được giao. Unacked đếm message đã giao và còn chờ xác nhận. Nếu worker mất kết nối giữa chừng, message Unacked trở lại Ready để worker khác xử lý. Đây là cơ chế giao ít nhất một lần, nên trong hệ thống thật cần chống trùng bằng submissionId.

## 4. Bài tập mở rộng

- BT1: thêm Priority mặc định 1, chấp nhận từ 1 đến 3. Worker in priority trong log; HTTP ca 7 và ca 8 kiểm tra dữ liệu hợp lệ và không hợp lệ.
- BT2: có thể chạy W1, W2, W3 bằng biến WORKER_NAME và cùng một queue. Prefetch=1 giúp mỗi worker nhận việc khi rảnh. Thực nghiệm gửi 10 bài 1008–1017, cả 10 đều trả 202.

| Worker | ID bài đã chấm | Số bài |
| --- | --- | --- |
| W1 | 1008, 1011, 1014, 1017 | 4 |
| W2 | 1009, 1012, 1015 | 3 |
| W3 | 1010, 1013, 1016 | 3 |
| Tổng | Không trùng ID | 10 |

![Kết quả 3 worker thực tế](anh/BT2.png)
- BT3: tắt W1 giữa lúc chấm và bật W2; message được giao lại do chưa ACK.
- BT4: Notification.Worker dùng chung queue sẽ cạnh tranh với Grading.Worker, nên có thể lấy mất việc chấm. Dùng fanout exchange phát sự kiện SubmissionGraded tới các queue độc lập dành cho thông báo và nhật ký.

## 5. Các ca phá thử

| Ca | Thao tác | Dự đoán | Kết quả thực tế | Ảnh |
|---|---|---|---|---|
| PT1 | POST thiếu answerText | 202, worker lỗi, Unacked=1 | HTTP 202, submission 1002 lỗi thiếu answerText, Unacked=1 | ![PT1](anh/PT1.png) |
| PT2 | Dừng RabbitMQ rồi POST | HTTP 500 BrokerUnreachableException | HTTP 500, detail BrokerUnreachableException | ![PT2](anh/PT2.png) |
| PT3 | Tắt worker khi đang xử lý, bật worker thứ hai | Unacked 1 chuyển Ready 1, worker nhận GIAO LAI | Bài 1004 quay về Ready=1; W2 nhận GIAO LAI và ACK | ![PT3a](anh/PT3a.png) ![PT3b](anh/PT3b.png) |
| PT4 | Tắt worker, gửi 3 bài, bật lại | Ready 3 rồi về 0 | Bài 1005–1007 được nhận với 202; W3 chấm cả ba, Ready=0 | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

Trong PT1 bản mặc định cố ý bỏ qua kiểm tra answerText để quan sát lỗi trước khi ACK; bật cấu hình ValidateAnswerText=true để từ chối sớm dữ liệu này.

## 6. Kết quả build

Cả hai solution chạy dotnet build thành công, 0 lỗi và 0 cảnh báo. Các ảnh PNG là ảnh chụp nguyên cửa sổ Windows Terminal sau khi chạy kiểm thử từ chính nhánh PR, tại commit 245d1c8. Mỗi ảnh ghi rõ MSSV, WORKDIR (đường dẫn chứa MSSV) và kết quả git rev-parse --short HEAD. Ảnh CD2.jpg chụp RabbitMQ Management ở lần chạy trước; ảnh PT mới có kết quả rabbitmqctl list_queues ngay trong Terminal.

## 7. Cơ chế RabbitMQ đã kiểm tra

- Hàng đợi: cả producer và consumer khai báo QueueDeclareAsync với `durable: true`, `exclusive: false`, `autoDelete: false`. Cột durable trong PT1, PT3 và PT4 xác nhận cả hai hàng đợi bền vững.
- Publisher: `BasicProperties.Persistent = true`, publisher confirms và `mandatory: true`. Chỉ sau khi publish được xác nhận thì API trả 202.
- Consumer: `BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false)`, `BasicConsumeAsync(..., autoAck: false)`. Mỗi worker giữ tối đa một message chưa ACK trong ca BT2.
- ACK: `BasicAckAsync(delivery.DeliveryTag, multiple: false)` được gọi sau khi chấm xong. NACK dùng `requeue: true` với lỗi tạm thời và `requeue: false` với JSON hỏng ở TaskQueueDemo.
- PT3 xác nhận khi worker mất kết nối trước ACK, broker trả message về Ready và W2 nhận với cờ GIAO LAI. PT4 xác nhận ba bài đợi được lấy hết khi mở worker lại.
