# Bài 6 – Hàng đợi RabbitMQ và Worker Service

**Sinh viên:** Đồng Minh Duy
**MSSV:** dtc245200873  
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

![TaskProcessor nhận, ACK, NACK và giao lại](anh/TaskQueueDemo.jpg)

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

![API trả 202 và worker chấm thành công](anh/CD1.jpg)

### Bước 5 – Kiểm tra HTTP

Mở requests.http trong VS Code và chạy các ca. Nộp bài hợp lệ trả 202, trạng thái Processing; GET ID không tồn tại trả 404; JSON sai và priority ngoài 1–3 trả 400. Bản giáo trình chưa có vòng phản hồi từ worker nên GET tiếp tục trả Processing.

![HTTP kiểm tra GET, 404, JSON lỗi, priority và sync-demo](anh/HTTP.jpg)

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
- BT2: có thể chạy W1, W2, W3 bằng biến WORKER_NAME và cùng một queue. Prefetch=1 giúp mỗi worker nhận việc khi rảnh. Thực nghiệm gửi 10 bài 1018–1027, cả 10 đều trả 202.

| Worker | ID bài đã chấm         | Số bài |
| ------ | ---------------------- | ------ |
| W1     | 1018, 1021, 1024, 1027 | 4      |
| W2     | 1019, 1022, 1025       | 3      |
| W3     | 1020, 1023, 1026       | 3      |
| Tổng   | Không trùng ID         | 10     |

![Kết quả 3 worker thực tế](anh/BT2.jpg)

- BT3: tắt W1 giữa lúc chấm và bật W2; message được giao lại do chưa ACK.
- BT4: Notification.Worker dùng chung queue sẽ cạnh tranh với Grading.Worker, nên có thể lấy mất việc chấm. Dùng fanout exchange phát sự kiện SubmissionGraded tới các queue độc lập dành cho thông báo và nhật ký.

## 5. Các ca phá thử

| Ca  | Thao tác                                      | Dự đoán                                        | Kết quả thực tế                                           | Ảnh                                                                                                            |
| --- | --------------------------------------------- | ---------------------------------------------- | --------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------- |
| PT1 | POST thiếu answerText                         | 202, worker lỗi, Unacked=1                     | HTTP 202, submission 1002 lỗi thiếu answerText, Unacked=1 | ![PT1](anh/PT1.jpg) ![Queue PT1](anh/PT1-queue.jpg)                                                            |
| PT2 | Dừng RabbitMQ rồi POST                        | HTTP 500 BrokerUnreachableException            | HTTP 500, detail BrokerUnreachableException               | ![PT2](anh/PT2.jpg)                                                                                            |
| PT3 | Tắt worker khi đang xử lý, bật worker thứ hai | Unacked 1 chuyển Ready 1, worker nhận GIAO LAI | Bài 1004 quay về Ready=1; W2 nhận GIAO LAI và ACK         | ![PT3a](anh/PT3a.jpg) ![PT3b](anh/PT3b.jpg)                                                                    |
| PT4 | Tắt worker, gửi 3 bài, bật lại                | Ready 3 rồi về 0                               | Bài 1005–1007 được nhận với 202; W3 chấm cả ba, Ready=0   | ![PT4a](anh/PT4a.jpg) ![Queue chờ](anh/PT4a-queue.jpg) ![PT4b](anh/PT4b.jpg) ![Queue rỗng](anh/PT4b-queue.jpg) |

Trong PT1 bản mặc định cố ý bỏ qua kiểm tra answerText để quan sát lỗi trước khi ACK; bật cấu hình ValidateAnswerText=true để từ chối sớm dữ liệu này.

## 6. Kết quả build

Cả hai solution chạy dotnet build thành công, 0 lỗi và 0 cảnh báo. Các ảnh ca chạy và phá thử được chụp trực tiếp từ Windows Terminal trong lần thực nghiệm lại. Mã commit 225bc5a trên ảnh là commit trước khi cập nhật minh chứng. Các ảnh trang Queues là ảnh RabbitMQ Management của lần thực nghiệm trước, với cùng trạng thái Ready và Unacked.

Cài Docker Desktop

Bước 1: bật RabbitMQ bằng một lệnh Docker, mở trang quản trị để nhìn vào bên trong hàng đợi
![alt text](image.png)
![alt text](image-1.png)
![alt text](image-2.png)
![alt text](image-3.png)
![alt text](image-4.png)
Bước 2: solution ba project; bên nhận tạo bằng mẫu worker của .NET
![alt text](image-5.png)
![alt text](image-6.png)
![alt text](image-7.png)
![alt text](image-8.png)
Bước 3: hợp đồng dùng chung– một hằng số tên hàng đợi, một record thông điệp (Mã nguồn 6.3)
![alt text](image-9.png)

Bước 4a: connection là một đường dây TCP, channel là một cuộc hội thoại trên đường dây đó (Mã nguồn 6.1)  
![alt text](image-10.png)
Bước 4b: khai báo hàng đợi – idempotent, ai chạy trước cũng được, bốn tham số cần nhớ (Mã nguồn 6.2)
![alt text](image-11.png)

Bước 4c: tuần tự hóa và publish – đối tượng C# thành JSON, JSON thành byte, gửi kèm thuộc tính (Mã nguồn 6.4)
![alt text](image-12.png)  
Kiểm tra bước 4: gửi 5 việc khi CHƯA có bên nhận – thông điệp nằm chờ trong hàng đợi (chạy thật)  
![alt text](image-13.png)  
![alt text](image-14.png)
![alt text](image-15.png)
Bước 5: Worker Service – chương trình chạy nền lâu dài, do Host quản lý vòng đời (Mã nguồn 6.8, 6.9)  
![alt text](image-16.png)
Bước 6: consumer trong BackgroundService – đăng ký hàm xử lý, RabbitMQ đẩy thông điệp tới (Mã nguồn 6.5)  
![alt text](image-17.png)
Bước 7: ack hay nack – ba tình huống, ba dòng lệnh, một sơ đồ quyết định (Mã nguồn 6.6)  
 ![alt text](image-18.png)
![alt text](image-19.png)
![alt text](image-20.png)
Bước 8: cấu hình và vòng đời – không mã cứng địa chỉ, connection lâu dài, tự kết nối lại (6.2.6)  
![alt text](image-21.png)
