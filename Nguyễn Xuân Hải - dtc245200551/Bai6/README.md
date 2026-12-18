# Bài 6 – Xử lý bất đồng bộ với hàng đợi và Worker Service

**Sinh viên:** Nguyễn Xuân Hải  
**MSSV:** DTC245200551  
**Lớp:** CNTT K23D  
**Môn:** Phát triển ứng dụng phân tán

## 1. Cấu trúc và cách chạy

- `TaskQueueDemo`: `Messaging.Contracts` (TaskMessage), `MessageSender` (producer), `TaskProcessor` (Worker Service).
- `AsyncQueueSubmissionSystem`: `EduSubmit.Contracts`, `Submission.Api` (Minimal API), `Grading.Worker` (console consumer).
- `AsyncQueueSubmissionSystem/LoiGiai/Notification.Worker`: thử nghiệm BT4, không chạy trong luồng chấm thông thường.
- `AsyncQueueSubmissionSystem/requests.http`: ca kiểm thử REST, gồm Priority 3 và 9.
- `CHAY_BAI6.cmd`: menu Windows chạy và kiểm thử các project.
- `HUONG_DAN_CHUP_ANH.md`: trình tự chạy các phép thử.
- `images/`: 35 ảnh minh chứng thực tế; xem [danh mục ảnh](images/INDEX.md).
- `BaoCao_Bai6_DTC245200551.pdf`: báo cáo kết quả thực hành.
- `HUONG_DAN_NOP_GITHUB.md`: cách đưa thư mục Bai6 vào đúng repository và tạo PR.

Kiểm thử ngày 18/12/2026 trên Windows, .NET SDK 10.0.403, Docker Desktop với WSL 2 và RabbitMQ 3.13.7. Hai solution và Notification.Worker đều build thành công ([ảnh 01](images/01-build.png)); ban đầu chưa có Docker, sau đó Docker Engine chạy và container RabbitMQ đã Up ([ảnh 02](images/02-docker-engine.png), [ảnh 03](images/03-rabbitmq-container.png), [ảnh 04](images/04-rabbitmq-overview.png)).

Cần .NET SDK 10, Docker Desktop đang Running, cổng 5672, 15672 và 5000 không bị chiếm. Mở `CHAY_BAI6.cmd`, chọn 1 để build cả hai solution, sau đó chọn 2 để bật RabbitMQ. Trang quản trị: http://localhost:15672 (guest / guest).

Có thể khởi chạy thủ công từ thư mục Bai6:

```powershell
docker run -d --name edusubmit-rabbitmq -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
dotnet build TaskQueueDemo/TaskQueueDemo.slnx --ignore-failed-sources
dotnet build AsyncQueueSubmissionSystem/AsyncQueueSubmissionSystem.slnx --ignore-failed-sources
```

Nếu container đã tồn tại, dùng `docker start edusubmit-rabbitmq`. Container không dùng --rm để có thể dừng/bật lại mà không xóa dữ liệu container. Hai cổng được bind vào loopback, không mở ra LAN.

## 2. TaskQueueDemo

Luồng gửi 5 việc: producer nối tới RabbitMQ, tạo channel, khai báo durable queue `demo.task.queue`, gửi JSON UTF-8 với thuộc tính Persistent và MessageId. Producer không chờ worker xử lý. TaskProcessor kế thừa BackgroundService, dùng connection singleton, cấu hình appsettings/biến môi trường, nhận sự kiện ReceivedAsync và giới hạn prefetch = 1.

```powershell
dotnet run --project TaskQueueDemo/src/MessageSender -- 5
dotnet run --project TaskQueueDemo/src/TaskProcessor -- --Worker:Name=W1
# Cửa sổ khác:
dotnet run --project TaskQueueDemo/src/TaskProcessor -- --Worker:Name=W2
# Khi các worker đang chạy, lần lượt:
dotnet run --project TaskQueueDemo/src/MessageSender -- 1 tam-thoi
dotnet run --project TaskQueueDemo/src/MessageSender -- hong
dotnet run --project TaskQueueDemo/src/MessageSender -- 3 gap 3
```

- Thành công: ACK sau khi xử lý.
- Lỗi tạm (tên bắt đầu bằng tam-thoi): NACK requeue=true lần đầu; bản giao lại được xử lý tiếp.
- JSON hỏng: NACK requeue=false, tránh lặp lại vô hạn.
- Luyện tập Priority: mức 3 làm 1 giây, mặc định 2 giây; worker in mức ưu tiên và tổng số việc, tổng NACK khi dừng.
- Với prefetch=1, mỗi worker giữ tối đa một việc đang chờ xác nhận.

**Kết quả thực tế:** gửi 5 việc ([ảnh 05](images/05-demo-send5.png)); ảnh hàng đợi ghi Ready=10, Unacked=0, Total=10 do tích lũy qua các lần gửi, không phải Ready=5. Đợt gửi tiếp 5 việc khi chạy hai worker có W1 xử lý 1, 3, 5; W2 xử lý 2, 4. Lỗi tạm thời được W1 NACK requeue=true rồi W2 nhận GIAO LAI và ACK; JSON hỏng bị NACK requeue=false; ba công việc priority 3 được chia cho hai worker và xử lý trong 1 giây.

![Hàng đợi demo trước khi nhận](images/06-demo-ready10.png)

<details>
<summary>Log W1/W2 và kiểm thử ACK/NACK</summary>

![W1](images/08-demo-w1.png)
![W2](images/09-demo-w2.png)
![W1 NACK](images/11-demo-ack-nack-w1.png)
![W2 giao lại](images/12-demo-ack-nack-w2.png)
</details>

## 3. EduSubmit – chấm bài nền

```mermaid
flowchart LR
    A[Máy khách] -->|1. POST /api/submissions| B[Submission.Api]
    B -->|2. JSON persistent| C[(edusubmit.grading.jobs)]
    B -->|3. HTTP 202 + statusUrl| A
    C -->|4. Phân phối job| D[Grading.Worker]
    D -->|5. Chấm 2 giây rồi ACK| C
```

API cấp submissionId và lưu trạng thái Processing trong ConcurrentDictionary, publish job chứa đầy đủ dữ liệu, trả HTTP 202 Accepted cùng Location/statusUrl sau khi broker xác nhận. 202 không có nghĩa là đã chấm xong. Worker chấm nền bằng độ dài câu trả lời: từ 80 ký tự = 10 điểm, từ 40 = 8, từ 12 = 6, ngắn hơn = 3.

GET theo statusUrl trả 200 Processing hoặc 404 nếu mã không tồn tại. Giống phạm vi bài giảng, luồng này một chiều; chưa cập nhật điểm về API nên Processing vẫn giữ sau ACK. Bộ nhớ API không thay cho cơ sở dữ liệu, ID đặt lại khi khởi động API. Không khẳng định exactly-once: khi mất kết nối trước ACK, RabbitMQ có thể giao lại thông điệp.

**Ready** là số thông điệp đang chờ nhận; **Unacked** là số thông điệp đã giao nhưng chưa xác nhận. Khi chưa khởi động Grading.Worker, bốn bài nộp được giữ trong hàng đợi: Ready=4, Unacked=0 (ảnh 15). Sau đó W1 chấm ID 1001–1004, score=8 và ACK (ảnh 16). Khi worker nhận một bài, broker giữ nó ở Unacked đến khi ACK hoặc kết nối đóng. Prefetch giúp các worker chia việc theo sức xử lý.

![API nhận và xếp 4 bài nộp](images/15-grading-ready4.png)

![Grading W1 chấm 4 bài](images/16-grading-w1-four.png)

### BT1 – Priority

Priority bổ sung cuối hai record, mặc định 1. API chỉ chấp nhận 1–3, sai hoặc thiếu StudentId/AnswerText → 400. Worker in priority. Ở đây priority là thông tin của job, chưa thiết lập x-max-priority nên không bảo đảm ưu tiên thứ tự hàng đợi. Kiểm thử mục 11 trong menu. Thực tế priority=3 trả HTTP 202 (ID 1005), W1 log priority=3, score=8 và ACK; priority=9 trả HTTP 400.

![HTTP priority 3 và 9](images/19-bt1-priority.png)

### BT2 – Ba worker, mười bài

Mở W1/W2/W3 trước khi gửi 10 bài. Mỗi job được giao một consumer tại một thời điểm; khi các worker cùng tốc độ, dự kiến chia gần đều, không bắt buộc 3/3/4.

| Worker | Các submissionId thực tế | Số bài thực tế |
|---|---|---:|
| W1 | 1006, 1009, 1012, 1015 | 4 |
| W2 | 1007, 1010, 1013 | 3 |
| W3 | 1008, 1011, 1014 | 3 |
| Tổng | 1006–1015, không trùng trong ảnh log | 10 |

Cả 10 bài đều được chấm 8 điểm và ACK. Các POST được gửi tuần tự từ script; việc phân phối 4/3/3 chứng minh chia sẻ công việc giữa nhiều consumer, không phải phép đo tốc độ song song chính xác.

![W1](images/22-bt2-w1.png)
![W2](images/23-bt2-w2.png)
![W3](images/24-bt2-w3.png)

### BT3 – Giao lại khi worker bị dừng

Thực tế lần đầu: bài 1016 được SLOW nhận khi chưa ACK, sau khi đóng SLOW hàng đợi hiện Ready=1, Unacked=0 ([ảnh 26](images/26-bt3-slow1016.png), [ảnh 27](images/27-bt3-ready1016.png)). Bài 1016 sau đó bị Notification.Worker lấy, không chấm. Lặp lại phép thử với bài 1018, chỉ chạy SLOW và W1: log SLOW nhận 1018 (30 giây) và log W1 cùng ID 1018 hiện GIAO LAI, score=8, ACK. Đây là at-least-once; ứng dụng thật cần cơ chế idempotency để hạn chế xử lý trùng. Không có ảnh chụp Unacked=1 trước lúc ngắt worker, nên không ghi số đo này như kết quả đã quan sát.

![SLOW nhận 1018](images/31-bt3-slow1018.png)
![W1 nhận lại 1018 và ACK](images/32-bt3-redelivered1018.png)

### BT4 – Notification.Worker nghe cùng hàng đợi

Khi Grading.Worker và Notification.Worker cùng consume một queue, broker chia các job, không phát bản sao cho cả hai. Nếu Notification ACK một job chỉ để ghi nhật ký, Grading sẽ không chấm job đó. Cách sửa: Grading chấm xong phát sự kiện SubmissionGraded lên fanout exchange; dịch vụ thông báo và nhật ký đăng ký hai queue riêng, nhận bản sao độc lập. Không dùng Notification.Worker trong các bài kiểm thử chấm bình thường.

Kết quả thực tế BT4: Notification.Worker đã nhận bài 1016 từ queue chấm bài và ghi nhật ký “không chấm”; Grading Worker đang tắt trong lần thử đó. Sau khi đóng Notification, chạy W1 và gửi bài mới 1017 thì W1 chấm và ACK. Kết quả xác minh rủi ro khi cho loại consumer sai vào queue, nhưng chưa đo trực tiếp tình huống cả hai loại worker tranh việc đồng thời.

![Notification nhận bài 1016 nhưng không chấm](images/28-bt4-notification1016.png)
![W1 chấm bài mới 1017](images/30-grading-w1-1017.png)

## 4. Kết quả kiểm thử REST API

Tất cả các ca dưới đây có minh chứng từ lần chạy menu ngày 18/12/2026. File requests.http chứa các request tương ứng để thử lại.

| Ca | Dự kiến | Thực tế | Minh chứng |
|---|---|---|---|
| GET / | 200 | 200 OK | [18](images/18-api-get.png) |
| POST hợp lệ | 202 + Processing | 202 Accepted; 4 job trong queue | [14](images/14-post4.png), [15](images/15-grading-ready4.png) |
| GET mã 1001 | 200 Processing | 200 OK, Processing | [18](images/18-api-get.png) |
| GET mã không tồn tại | 404 | 404 Not Found | [18](images/18-api-get.png) |
| Thiếu answerText | 400 | 400 Bad Request | [17](images/17-api-invalid.png) |
| JSON hỏng | 400 | 400 Bad Request | [17](images/17-api-invalid.png) |
| Priority = 3 | 202 | 202, ID 1005; W1 ACK | [19](images/19-bt1-priority.png), [22](images/22-bt2-w1.png) |
| Priority = 9 | 400 | 400 Bad Request | [19](images/19-bt1-priority.png) |
| RabbitMQ dừng | 503 | 503 Service Unavailable sau khi Stop | [35](images/35-broker-stopped-503.png) |

![Các ca 400](images/17-api-invalid.png)

## 5. Phá thử

### TaskQueueDemo

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| Lỗi tạm | NACK, requeue=true; nhận lại | W1 NACK, W2 GIAO LAI và ACK ([11](images/11-demo-ack-nack-w1.png), [12](images/12-demo-ack-nack-w2.png)) | Broker đưa lại bản tin |
| JSON hỏng | NACK, requeue=false | W1 từ chối đúng ([11](images/11-demo-ack-nack-w1.png)) | Không lặp vô hạn |
| Quên ACK (Worker:SkipAck=true) | Unacked=1; dừng worker thì Ready tăng | Chưa chạy riêng | Broker giữ thông điệp chưa xác nhận |
| Sai queue name (Worker:QueueName=demo.task.wrong) | Tạo queue khác | Chưa chạy riêng | Khai báo tên khác tạo queue riêng |
| Khai báo lại durable=false | PRECONDITION_FAILED 406 | Chưa chạy riêng | Cùng queue phải cùng tham số |
| Dừng RabbitMQ, chạy sender | Lỗi kết nối | Chưa chạy riêng | Producer cần broker để publish |

Các phép thử riêng ở bốn dòng cuối là dự đoán theo bài học, không phải kết quả ghi từ ảnh.

### EduSubmit

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| POST thiếu answerText (bắt buộc) | 400 | 400 | Validation ở cửa vào |
| POST JSON hỏng | 400 | 400 | Minimal API từ chối JSON |
| POST priority=9 | 400 | 400 | Priority chỉ 1..3 |
| Tắt worker trước ACK | Bài được đưa lại | Ready=1 ở lần 1016; 1018 GIAO LAI và ACK | Broker giữ job chưa ACK |
| Notification.Worker nghe queue chấm | Có thể lấy job mà không chấm | 1016 được ghi nhật ký, không chấm; chưa thử cạnh tranh đồng thời | Competing consumers |
| POST khi broker dừng | 503 | Lần đầu broker còn chạy: 202, ID 1019; sau Stop: 503 | API chỉ nhận khi xác nhận được publish |

Tại thời điểm ảnh 33, cả hai queue có Ready=0 và Unacked=0. Sau ảnh này, lần thử 21 đầu tiên vẫn trả 202 ID 1019 vì broker chưa được dừng. Sau khi Stop container, lần thử lại trả 503 như dự kiến. Không xác nhận ID 1019 đã được chấm sau phép thử này.

![Trạng thái hàng đợi trước khi dừng broker](images/33-queues-before-stop.png)
![API phản hồi 503 sau khi broker dừng](images/35-broker-stopped-503.png)

## 6. Minh chứng và tổng kết

[Danh mục 35 ảnh thực tế](images/INDEX.md) ghi rõ ảnh gốc và nội dung. [Báo cáo PDF](BaoCao_Bai6_DTC245200551.pdf) tổng hợp các minh chứng chính. Hệ thống đã build và chạy thành công trên máy Windows của sinh viên, phần TaskQueueDemo gửi/nhận, các ca HTTP và BT1–BT3 có kết quả thực tế. BT4 cho thấy Notification.Worker có thể lấy bài từ queue chấm, nhưng chưa có ảnh chạy hai loại worker cùng thời điểm. Các ca chưa có minh chứng được ghi rõ ở trên. Mã nguồn của ZIP đã chạy được giữ nguyên.

## 7. Ghi chú triển khai

Theo bài giảng 6: .NET 10, RabbitMQ.Client 7.2.2, queue durable, message persistent, autoAck=false và prefetch=1 cho cả hai loại worker. Bổ sung publisher confirms và mandatory để API chỉ xác nhận 202 sau khi broker xác nhận publish; xác nhận publish không phải xác nhận chấm. Nếu timeout xảy ra sau khi broker đã nhận nhưng trước khi xác nhận đến máy khách, có thể có job chưa rõ kết quả (không phải exactly-once). API dùng timeout và trả 503 thay vì lỗi 500 nội bộ trong ví dụ giáo trình. Các tùy chọn sai queue, bỏ ACK, autoAck chỉ phục vụ phá thử. Không mở cổng HTTP cho worker. Tham khảo bài giảng của TS. Dương Thu Mây, trang 27–65.
