# Bài 6 · Hàng đợi RabbitMQ và Worker Service

**Trương Văn Đức Trung** · **dtc245200314** · CNTT K23D

[Chạy lại](#chay) · [Giải thích](#luong) · [Ảnh chạy đúng](#anh) · [Phá thử](#pha) · [BT1–BT4](#bt) · [11 yêu cầu HTTP](AsyncQueueSubmissionSystem/requests.http)

Hai solution .NET 10 đều build với **0 lỗi, 0 cảnh báo**. Khi chưa có worker, API nhận bốn bài #1001–#1004 và trả `202`. Sau khi bật W1, cả bốn bài được chấm 8 điểm. Có thể mở ảnh trong bảng để xem kích thước gốc.

<a id="chay"></a>
## 1. Chạy lại trên máy

Dùng .NET SDK 10 và RabbitMQ có plugin Management. Chạy từng khối PowerShell từ thư mục `Bai6`. Có thể mở từng tệp `.slnx` trong Visual Studio hỗ trợ .NET 10. Nếu đã có RabbitMQ ở cổng 5672 và 15672, bỏ qua lệnh Docker.

~~~powershell
docker compose up -d --wait
dotnet build TaskQueueDemo/TaskQueueDemo.slnx
dotnet build AsyncQueueSubmissionSystem/AsyncQueueSubmissionSystem.slnx
git rev-parse --short HEAD
~~~

Trong lần đo này, RabbitMQ 3.13.7 chạy trực tiếp trên Windows với Erlang 26.2.5.11. Vào [Queues and Streams](http://localhost:15672/#/queues) bằng tài khoản lab cục bộ `guest` / `guest`. Đợi trang cập nhật sau mỗi thao tác.

### TaskQueueDemo

Gửi năm việc trước để thấy `Ready = 5`. Mở W1 và W2 ở hai cửa sổ riêng. Đợi hàng đợi trống rồi gửi từng ca còn lại ở cửa sổ ban đầu.

~~~powershell
dotnet run --project TaskQueueDemo/src/MessageSender -- 5

# Mỗi dòng chạy ở một cửa sổ riêng
dotnet run --project TaskQueueDemo/src/TaskProcessor -- --Worker:Name=W1
dotnet run --project TaskQueueDemo/src/TaskProcessor -- --Worker:Name=W2

# Quay lại cửa sổ gửi
dotnet run --project TaskQueueDemo/src/MessageSender -- 1 tam-thoi
dotnet run --project TaskQueueDemo/src/MessageSender -- hong
dotnet run --project TaskQueueDemo/src/MessageSender -- 3 gap 3
~~~

`MessageSender` gửi JSON với `Persistent = true`, chờ publisher confirm. `TaskProcessor` dùng `BackgroundService`, giữ kết nối dùng chung, dùng một kênh nhận cho mỗi worker. [Cấu hình](TaskQueueDemo/src/TaskProcessor/appsettings.json) đặt prefetch bằng 1 và thời gian xử lý bình thường bằng 2 giây. Mức 3 mất 1 giây. Nhấn Ctrl+C để in tổng số việc và số lần nack.

### AsyncQueueSubmissionSystem

Cửa sổ API và cửa sổ worker dùng cùng giá trị `RESULT_KEY` để báo điểm về API. Ví dụ dưới đây chỉ dùng cho máy thực hành.

~~~powershell
# Cửa sổ API
$env:RESULT_KEY = "khoa-thuc-hanh-cuc-bo"
dotnet run --project AsyncQueueSubmissionSystem/src/Submission.Api
~~~

Mở [requests.http](AsyncQueueSubmissionSystem/requests.http) và chạy các yêu cầu 1–4. Có thể gửi bốn lần yêu cầu 2 khi worker chưa bật. Lấy `submissionId` trong phản hồi để đặt `@id` trước khi tra cứu.

~~~powershell
# Cửa sổ worker
$env:WORKER_NAME = "W1"
$env:RESULT_KEY = "khoa-thuc-hanh-cuc-bo"
$env:API_BASE_URL = "http://localhost:5000"
dotnet run --project AsyncQueueSubmissionSystem/src/Grading.Worker
~~~

Gửi lại yêu cầu 3 sau khi worker in `Da cham`. Nếu bỏ cả `API_BASE_URL` và `RESULT_KEY`, worker chỉ in điểm rồi ack theo luồng một chiều trong bài giảng. Khi đó trạng thái trên API vẫn là `Processing`. Mỗi phiên API cấp mã từ 1001 và lưu tạm trong bộ nhớ. Hãy chờ hàng đợi trống trước khi khởi động lại API để tránh mất liên kết giữa bài và điểm. Hệ thống thực tế cần lưu dữ liệu bền vững.

<a id="luong"></a>
## 2. Ba câu giải thích

### Vì sao API trả 202?

Khi gửi #1004, API mất 11 ms để trả `202 Accepted` dù worker còn tắt. API đã nhận xác nhận từ RabbitMQ, còn điểm chưa có. Phản hồi cung cấp `Location` và `statusUrl` để khách kiểm tra sau. Lúc W1 chấm xong, GET trả `200` với `Graded`, điểm và tên worker. Thời gian POST gồm cả thời gian kết nối broker, lần đầu có thể lâu hơn các lần sau.

### Bài nộp đi qua năm bước nào?

~~~mermaid
sequenceDiagram
    participant C as Máy khách
    participant A as Submission.Api
    participant Q as RabbitMQ
    participant W as Grading.Worker
    C->>A: 1. POST /api/submissions
    A->>Q: 2. Kiểm tra, cấp mã, gửi GradingJobMessage
    Q-->>A: Publisher confirm
    A-->>C: 3. 202, submissionId và statusUrl
    Q->>W: 4. Giao một bài để chấm
    W->>A: PUT kết quả nếu bật callback
    W-->>Q: ACK sau khi xử lý xong
    C->>A: 5. GET theo statusUrl
    A-->>C: Processing hoặc Graded kèm điểm
~~~

### Ready khác Unacked thế nào?

**Ready** đếm thông điệp đang đợi giao. **Unacked** đếm thông điệp đã giao nhưng consumer chưa xác nhận. Với prefetch bằng 1, mỗi worker cầm tối đa một bài chưa ack. Khi kênh đóng trước ack, broker có thể giao lại cho worker khác. Vì thế API giữ kết quả hoàn tất đầu tiên nếu nhận lại cùng một mã bài trong phiên.

<a id="anh"></a>
## 3. Ảnh chạy đúng và các bước thực hành

Ảnh chụp toàn cửa sổ. Cửa sổ theo dõi hiển thị đầu ra console của các tiến trình, yêu cầu và phản hồi HTTP, cùng bộ đếm của hai queue chính đọc từ `/api/queues`. CD2 và CD2b chụp trực tiếp tab **Queues and Streams** trong khung trình duyệt có đường dẫn, mã commit và log ba POST. Các ảnh dùng mã nguồn `c4b1170` hoặc `2c413ff`, trước commit bổ sung báo cáo và ảnh.

| Bước | Kết quả quan sát | Ảnh |
|---|---|---|
| Chuẩn bị | Build hai solution thành công. Kiểm tra danh sách project, thư viện và hai hợp đồng thông điệp. | ![Build](anh/B1.jpg) ![Project](anh/B2.jpg) ![Contracts](anh/B3.jpg) |
| Gửi và nhận | Chưa mở worker có 5 Ready. W1 làm việc 2, 4, 5 và W2 làm việc 1, 3. Hai bộ đếm về 0. | ![Gửi](anh/B4.jpg) ![Nhận](anh/B5.jpg) |
| Lỗi tạm và JSON hỏng | W1 nack và cho gửi lại việc tạm. W2 nhận cờ `GIAO LAI`, xử lý xong và ack. W1 loại JSON sai với `requeue=false`. | ![Nack](anh/B6.jpg) |
| PI 6.2 | Ba việc `gap` mức 3 mất 1 giây mỗi việc. Tổng cả đợt W1 hoàn tất 5 việc, 2 nack. W2 hoàn tất 4 việc, 0 nack. | ![Ưu tiên](anh/B7.jpg) |
| API trước khi bật worker | GET / trả 200. Bốn POST trả 202. GET #1001 trả Processing, #999999 trả 404. | ![HTTP](anh/E1.jpg) |
| CD1 | Console API ghi #1001–#1004. W1 chấm cách nhau khoảng 2 giây và ack đủ 4 bài. | ![CD1](anh/CD1.jpg) |
| CD2 | Ba bài #1006–#1008 của PT4. Trang quản trị hiện Ready 3 rồi 0, Unacked 0 ở cả hai thời điểm chụp. Đối chiếu bằng `rabbitmqctl list_queues`. | ![CD2](anh/CD2.jpg) ![CD2b](anh/CD2b.jpg) ![CLI](anh/QueuesCLI.jpg) |

<a id="pha"></a>
## 4. Phá thử

Dự đoán được ghi trước khi chạy trong `c4b1170` và `2c413ff`. Đọc các bộ đếm theo thứ tự **Ready / Unacked**. Mỗi ca bắt đầu khi hàng đợi tương ứng đã trống.

### EduSubmit

| Ca và thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|
| **PT1** · POST thiếu `answerText` | Chế độ thử lỗi nhận bài rồi kẹt 1 Unacked. Bản sửa trả 400. | Trong phiên thử lỗi, #1001 trả 202, W1 báo thiếu trường, 0 / 1. Chạy lại bằng W2 mặc định, job hỏng bị loại, 0 / 0. API mặc định trả 400 cả khi thiếu trường và khi JSON hỏng. | Khi bỏ kiểm tra đầu vào và dừng xử lý trước ack thì một lượt nhận bị giữ. Bản sửa kiểm tra ở API và dùng nack không requeue với dữ liệu hỏng. | ![PT1](anh/PT1.jpg) ![Sửa PT1](anh/PT1fix.jpg) |
| **PT2** · Tắt RabbitMQ rồi POST bài hợp lệ | Thử lỗi trả 500, mặc định trả 503. | Nhận `500 BrokerUnreachableException`. Ở chế độ mặc định, POST trả 503 và GET mã chưa được nhận trả 404. Bật broker, gửi lại trên cùng phiên API nhận 202, W1 chấm #1002 được 6. | Khi chưa xác nhận được việc gửi, API bỏ trạng thái tạm và báo dịch vụ chưa sẵn sàng. Lần nộp sau mở lại kết nối. | ![PT2](anh/PT2.jpg) ![Sửa PT2](anh/PT2fix.jpg) ![Gửi lại](anh/PT2back.jpg) |
| **PT3 / BT3** · Tắt W1 giữa lúc chấm #1010 rồi mở W2 | Unacked trở về Ready, W2 nhận lại. | W1 đang chấm 0 / 1. Dừng W1 còn 1 / 0, GET vẫn Processing. W2 in `GIAO LAI`, chấm 6, GET trả Graded, 0 / 0. | Broker chưa nhận ack khi kênh W1 đóng nên giao lại cùng mã cho W2. | ![PT3a](anh/PT3a.jpg) ![PT3b](anh/PT3b.jpg) ![PT3c](anh/PT3c.jpg) |
| **PT4** · Tắt worker, gửi ba lần rồi bật lại | Ready tăng lên 3 và trở về 0. | #1006, #1007, #1008 đều trả 202. Ban đầu 3 / 0, không có consumer. Sau khi mở W1 cả ba được 6 điểm, 0 / 0. | Broker vẫn nhận việc khi chưa có worker. Sau mỗi ack W1 nhận bài tiếp theo. | ![PT4a](anh/PT4a.jpg) ![PT4b](anh/PT4b.jpg) |

**Tái hiện PT1 và PT2.** Đặt `$env:Lab__ReproduceFailures = "true"` ở cả cửa sổ API và cửa sổ worker trước khi chạy hai tiến trình. Chế độ này cho phép thiếu `answerText`, giữ job lỗi chưa ack và trả 500 khi publish thất bại. Thực hiện yêu cầu 5. Dừng worker lỗi, đặt biến về `"false"` rồi mở worker mặc định để loại job còn treo. Cho API tiếp tục ở chế độ thử lỗi, tắt riêng broker thực hành và chạy yêu cầu 9. Trả cả hai biến về `"false"` và chạy lại để kiểm tra bản sửa. Với Compose, dùng `docker compose stop rabbitmq` và `docker compose start rabbitmq`. Chờ trang quản trị truy cập được rồi nộp lại.

**Tái hiện PT3 và PT4.** Trong cửa sổ W1 đặt `$env:GRADING_DELAY_SECONDS = "90"` để có đủ thời gian ngắt sau dòng `Nhan` của yêu cầu 10. Mở cửa sổ worker khác với tên W2 và thời gian 2 giây. Sang PT4, dừng toàn bộ worker, chạy yêu cầu 11 ba lần, kiểm tra Ready rồi khởi động lại W1 với thời gian 2 giây.

### TaskQueueDemo

Các ca gây lỗi cấu hình dùng [ThuNghiem.cs](TaskQueueDemo/ThuNghiem.cs) với một queue có tên ngẫu nhiên riêng. Mỗi lần chạy lệnh đầu sẽ in mã lần thử. Khởi động lại broker thực hành, chờ kết nối được, dùng chính mã vừa in cho lệnh thứ hai. Chương trình kiểm tra dữ liệu rồi xóa queue thử đã trống.

~~~powershell
dotnet run --file TaskQueueDemo/ThuNghiem.cs
# Nếu dùng Compose, chạy docker compose restart rabbitmq rồi chờ broker sẵn sàng
$ma = Read-Host "Ma lan thu"
dotnet run --file TaskQueueDemo/ThuNghiem.cs -- $ma
~~~

| Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|
| Nhận A với autoAck rồi đóng kênh trước khi xử lý | Mất A | 3 → 2, đóng kênh vẫn còn 2 | Broker đã coi A là xong khi giao. | ![Tự ack](anh/B8.jpg) |
| Nhận B, quên ack và đóng kênh | B trở lại queue | Ready 2 → 1 → 2. B có `Redelivered=True`, C là False. | Chỉ B đã được giao mà chưa xác nhận. | ![Thiếu ack](anh/B8.jpg) |
| Gõ thêm `.sai` vào tên | Queue mới rỗng | Tên đúng có 2 Ready, tên sai có 0 | Hai tên tạo hai hàng đợi độc lập. | ![Sai tên](anh/B8.jpg) |
| Khai báo lại cùng tên với `durable=false` | 406 | `406 PRECONDITION_FAILED` trên kênh thử | Thuộc tính không khớp với lần khai báo đầu. | ![Sai durable](anh/B8.jpg) |
| Khởi động lại broker sau khi gửi hai loại thông điệp | Còn bản persistent | Ready 2 → 1, đọc được `persistent` | Queue bền tồn tại sau khi khởi động lại. Thông điệp transient đã mất. | ![Khởi động lại](anh/B9.jpg) |
| Dừng broker và chạy MessageSender | Không gửi được | `BrokerUnreachableException` | Không có kết nối AMQP để publish. | ![Dừng broker](anh/PT2.jpg) |

<a id="bt"></a>
## 5. Bài tập cuối chương

### BT1 · Mức ưu tiên

`Priority` nằm cuối hai record, mặc định 1. Yêu cầu có mức 3 tạo bài #1005, W1 in `priority=3` và chấm chuỗi `ok` được 3 điểm. Mức 9 bị trả 400. Phần EduSubmit chỉ truyền và in mức ưu tiên. Queue vẫn dùng cách phân phối thông thường. Điểm dựa vào độ dài sau khi bỏ khoảng trắng ở hai đầu, từ 80 ký tự được 10, từ 40 được 8, từ 12 được 6, ngắn hơn được 3.

![BT1](anh/BT1.jpg)

### BT2 · Ba Grading.Worker và mười bài

Mở ba cửa sổ theo hướng dẫn worker, đặt `WORKER_NAME` lần lượt W1, W2, W3. Khi có ba consumer, chạy đoạn PowerShell sau một lần.

~~~powershell
foreach ($i in 1..10) {
    $body = @{
        assignmentId = 4
        studentId = 'SV1{0:D2}' -f $i
        answerText = 'Phan cong viec cho ba worker chay song song.'
    } | ConvertTo-Json -Compress
    Invoke-RestMethod -Method Post -Uri 'http://localhost:5000/api/submissions' -ContentType 'application/json' -Body $body
}
~~~

| Worker | Mã bài đã chấm | Số bài |
|---|---|---:|
| W1 | 1011, 1014, 1017, 1020 | 4 |
| W2 | 1012, 1015, 1018 | 3 |
| W3 | 1013, 1016, 1019 | 3 |
| **Tổng** | **10 mã khác nhau, mỗi bài 8 điểm** | **10** |

Ba worker bắt đầu nhận lúc 10 giờ 44 phút 48 giây và kết thúc lúc 10 giờ 44 phút 56 giây. Mỗi worker chỉ nhận thêm sau khi xử lý xong việc đang giữ. Tốc độ gần nhau nên kết quả 4–3–3 sát với dự đoán. Thứ tự cụ thể có thể thay đổi giữa các lần chạy.

![BT2](anh/BT2.jpg)

### BT3 · Giao lại

Ba ảnh PT3 trong [bảng phá thử](#pha) theo dõi cùng bài #1010 từ W1 sang W2. Nếu worker đã lưu điểm nhưng mất kết nối ngay trước ack thì cùng bài có thể được giao lại. Vì thế thao tác ghi điểm cần cho phép gọi lặp mà không đổi kết quả đã chốt.

### BT4 · Hai loại worker cùng một queue

Chỉ dùng cho ca thử này. Chạy đúng một Grading.Worker và thêm lệnh dưới đây, sau đó gửi bốn bài và kiểm tra lại từng mã.

~~~powershell
dotnet run --project AsyncQueueSubmissionSystem/src/Notification.Worker -- --bt4
~~~

Dự đoán mỗi thông điệp chỉ đến một trong hai bên. Thực tế W1 chấm #1021 được 8 điểm. Notification.Worker nhận và ack #1022, #1023, #1024 nên ba bài này vẫn ở `Processing` dù queue đã trống. Worker ghi nhật ký hoàn tất nhanh hơn nên có thể nhận nhiều bài hơn.

![BT4](anh/BT4.jpg)

**Cách sửa kiến trúc.** Chỉ các worker chấm điểm đọc `edusubmit.grading.jobs`. Sau khi lưu điểm, phát sự kiện `SubmissionGraded` vào một fanout exchange. Gắn một queue cho thông báo và một queue cho nhật ký. Mỗi queue nhận một bản sao, có thể xử lý và thử lại riêng. Dừng Notification.Worker sau thí nghiệm.

### Khi nào dùng từng cách liên lạc?

REST phù hợp cho tra cứu trạng thái qua HTTP. gRPC phù hợp khi hai dịch vụ cần kiểu dữ liệu thống nhất và kết quả ngay. Hàng đợi hợp với việc chấm bài mất thời gian, khi khách có thể tra kết quả sau. Callback PUT dễ triển khai nhưng phụ thuộc API đang chạy. Phát sự kiện qua fanout cho phép thêm bên nhận mà không đổi worker chấm.
