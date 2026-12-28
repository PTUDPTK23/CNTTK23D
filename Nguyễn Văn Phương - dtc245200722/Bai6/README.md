# Bài 6 – Xử lý bất đồng bộ với hàng đợi RabbitMQ và Worker Service

Sinh viên: Nguyễn Văn Phương – dtc245200722

```
Bai6/
├─ TaskQueueDemo/                      Phần 2: kỹ thuật cơ bản
│  └─ src/
│     ├─ Messaging.Contracts/          QueueNames + TaskMessage (hợp đồng dùng chung)
│     ├─ MessageSender/                console · BÊN GỬI
│     └─ TaskProcessor/                worker (Host + BackgroundService) · BÊN NHẬN
├─ AsyncQueueSubmissionSystem/         Phần 3: EduSubmit chấm bài nền
│  ├─ requests.http                    12 ca REST, mỗi ca có dòng "# Mong đợi"
│  └─ src/
│     ├─ EduSubmit.Contracts/          MessagingNames + 4 record
│     ├─ Submission.Api/               web · cổng 5000 · PRODUCER
│     └─ Grading.Worker/               console · không mở cổng · CONSUMER
└─ anh/                                ảnh chạy thật (CD, PT, BT, TQ)
```

Môi trường: .NET SDK 10.0, Windows 10, Docker Desktop 29.9, `rabbitmq:3-management` (RabbitMQ 3.13.7), gói `RabbitMQ.Client 7.2.2`.

## Cách chạy

```powershell
# Cửa sổ 1 – RabbitMQ (trang quản trị http://localhost:15672, guest/guest)
docker run -d --name edusubmit-rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management

# TaskQueueDemo
cd TaskQueueDemo
dotnet run --project src/TaskProcessor                         # W1
dotnet run --project src/TaskProcessor -- --Worker:Name=W2     # W2
dotnet run --project src/MessageSender -- 5                    # gửi 5 việc
dotnet run --project src/MessageSender -- 1 tam-thoi           # lỗi tạm lần đầu -> nack requeue
dotnet run --project src/MessageSender -- hong                 # thông điệp hỏng -> nack bỏ
dotnet run --project src/MessageSender -- 2 gap 3              # ưu tiên 3 -> xử lý 1 giây

# EduSubmit
cd AsyncQueueSubmissionSystem
dotnet run --project src/Submission.Api --urls http://localhost:5000          # cửa sổ 2
dotnet run --project src/Grading.Worker                                       # cửa sổ 3
$env:WORKER_NAME="W2"; $env:GRADING_DELAY_SECONDS="10"; dotnet run --project src/Grading.Worker
```

Thứ tự bật API và worker không quan trọng, vì cả hai đều khai báo hàng đợi. Chỉ RabbitMQ phải bật trước.

## Phần 2 – TaskQueueDemo

Mỗi ảnh là **toàn màn hình**: terminal phóng to, hoặc chia đôi với bên trái là terminal, bên phải là trang quản trị RabbitMQ. Dòng đầu mỗi terminal in đường dẫn thư mục (có MSSV) và mã commit (`git rev-parse --short HEAD`).

| Ảnh | Nội dung |
|---|---|
| ![TQ0](anh/TQ0.png) | Chưa bật TaskProcessor (`Get-Process TaskProcessor` ra 0), gửi 5 việc: `demo.task.queue` Ready 5, Unacked 0, Consumers 0. Bên gửi gửi xong là thoát, không chờ ai xử lý ("put không chặn"). |
| ![TQ1](anh/TQ1.png) | MessageSender gửi 5 việc, 1 việc `tam-thoi`, 1 thông điệp hỏng, 2 việc ưu tiên 3. Cuối cùng hàng đợi về Ready 0, Unacked 0, Consumers 2. |
| ![TQ1-W1](anh/TQ1-W1.png) | W1 (prefetch 1) làm TASK-0001, 0003, 0005. Thông điệp hỏng bị nack `requeue=false`. Việc `gap 1` ưu tiên 3 làm 1 giây. |
| ![TQ1-W2](anh/TQ1-W2.png) | W2 làm TASK-0002, 0004. `tam-thoi 1` bị nack `requeue=true`, rồi được giao lại kèm cờ **GIAO LAI** và ack. |

Ba trường hợp ack/nack trong `QueueWorker.cs`:
- xong thì `BasicAckAsync`;
- lỗi tạm thì `BasicNackAsync(requeue: true)`;
- không đọc được JSON thì `BasicNackAsync(requeue: false)`.

Connection là singleton có `AutomaticRecoveryEnabled`. Tên worker, thời gian xử lý và prefetch đọc từ `appsettings.json` (`Worker:Name`, `Worker:DelaySeconds`, `Worker:PrefetchCount`), có thể đè bằng đối số `--Worker:Name=W2`.

## Phần 3 – EduSubmit chấm bài nền

**Ảnh chạy đúng:**

| Ảnh | Nội dung |
|---|---|
| ![CD1](anh/CD1.png) | Trái: gửi 4 bài, cả 4 đều trả **202 Accepted** kèm `statusUrl` (khoảng 120–140 ms, lần đầu 380 ms), `rabbitmqctl` báo Ready 0, Unacked 4, Consumers 1. Phải: trang quản trị, `edusubmit.grading.jobs` Ready 0, **Unacked 4**. Grading.Worker theo giáo trình không đặt `BasicQos`, nên broker đẩy cả 4 thông điệp cho worker duy nhất, và cả 4 nằm ở Unacked cho tới khi được ack. |
| ![CD1-api](anh/CD1-api.png) | Terminal API: `[API] Da xep viec submission 1001…1004 vao hang doi`. |
| ![CD2](anh/CD2.png) | Sau khi chấm xong: `GET /api/submissions/1001` và `/1004` trả 200 `Processing`, vì Bài 6 chưa có vòng phản hồi từ worker về API. `GET /api/submissions/9999` trả 404. Hàng đợi Ready 0, Unacked 0 (cả terminal và trang quản trị). |
| ![CD2-worker](anh/CD2-worker.png) | Terminal worker W1 (chấm 8 giây mỗi bài): 4 dòng `Da cham submission 1001…1004: score=8`. |
| ![BT1](anh/BT1.png) | BT1: `priority 3` trả 202. `priority 9` trả **400** `priority chi nhan 1 (thuong), 2 (cao), 3 (khan).`. Thiếu `answerText` trả **400** `studentId va answerText la bat buoc.`. Không gửi priority thì trả 202. |
| ![BT1-worker](anh/BT1-worker.png) | Worker in `Nhan #1001 (priority=3)` và `Da cham submission 1001 … priority=3`. Bài không gửi priority in `priority=1`, vì giá trị mặc định nằm ở cuối record. |
| ![BT1-api](anh/BT1-api.png) | API chỉ xếp 2 việc hợp lệ vào hàng đợi. Hai yêu cầu bị 400 không vào hàng đợi. |

Ảnh CD1, CD2 và PT1–PT4 chụp ở commit `a31911f`, tức code đúng như giáo trình, **trước** khi làm BT1. Ảnh BT1, BT2, TQ0 và TQ1 chụp ở commit `be594be`. Code ở commit này giống `a62f762` (BT1); commit sau đó chỉ thêm README và ảnh.

### BT1 – Priority

- `Priority` được thêm vào **cuối** `SubmitAssignmentRequest` và `GradingJobMessage`, mặc định bằng 1. Nhờ vậy máy khách cũ không gửi trường này vẫn chạy.
- API kiểm tra dữ liệu ở cửa vào: `studentId` hoặc `answerText` rỗng, hoặc `priority` ngoài khoảng 1..3, thì trả 400 và **không** đưa vào hàng đợi.
- Lần kiểm tra này cũng sửa luôn lỗi ở ca phá thử PT1.
- Trong `requests.http`: ca 10 là priority 3, ca 11 là priority 9, ca 12 là không gửi priority.

### BT2 – Ba worker, mười bài

| Ảnh | Nội dung |
|---|---|
| ![BT2](anh/BT2.png) | Gửi 10 bài (#1003–#1012), cả 10 đều 202. Lúc đó hàng đợi Ready 0, Unacked 4, **Consumers 3**. |
| ![BT2-W1](anh/BT2-W1.png) | W1 chấm 1003, 1006, 1009, 1012 |
| ![BT2-W2](anh/BT2-W2.png) | W2 chấm 1004, 1007, 1010 |
| ![BT2-W3](anh/BT2-W3.png) | W3 chấm 1005, 1008, 1011 |

| Worker | Bài đã chấm | Số bài |
|---|---|---|
| W1 | 1003 · 1006 · 1009 · 1012 | 4 |
| W2 | 1004 · 1007 · 1010 | 3 |
| W3 | 1005 · 1008 · 1011 | 3 |
| Tổng | không bài nào trùng | 10 |

**Giải thích:**
- Ba tiến trình cùng nghe **một** hàng đợi, đây là mô hình competing consumers.
- RabbitMQ giao mỗi thông điệp cho **đúng một** consumer, xoay vòng theo thứ tự W1 → W2 → W3. Vì vậy bài 1003, 1006, 1009, 1012 rơi vào W1.
- Bài 1001 và 1002 là của ảnh BT1, gửi trước đó cho một worker.
- 10 bài mất khoảng 8 giây thay vì 20 giây. Thêm worker không cần sửa API, đó là mở rộng độc lập.
- Grading.Worker không đặt prefetch, nên việc được chia theo vòng chứ không theo tốc độ. Nếu một worker chậm hơn thì nó vẫn bị giao đủ phần của mình. TaskProcessor có `PrefetchCount = 1` nên chia công bằng hơn theo tốc độ thật.

### BT4 – Notification.Worker nghe CÙNG hàng đợi

> Phần này là lập luận, mình **không chạy** một Notification.Worker riêng. Cơ chế đằng sau đã thấy thật ở BT2: ba consumer trên cùng một hàng đợi thì chia nhau, mỗi bài chỉ một bên nhận.

- **Hai bên có cùng nhận không? Không.** Notification.Worker chỉ là thêm một consumer trên `edusubmit.grading.jobs`, nên nó **chia** thông điệp với Grading.Worker. Bài nào Notification lấy thì Grading.Worker không bao giờ chấm, và bài đó kẹt ở `Processing` mãi mãi.
- **Đề xuất sửa: dùng fanout.**
  - Worker chấm xong thì phát sự kiện `SubmissionGraded` vào một **fanout exchange**.
  - Mỗi bên quan tâm (thông báo, nhật ký…) khai báo **hàng đợi riêng** và bind vào exchange đó.
  - Fanout sao chép thông điệp vào **mọi** hàng đợi đã bind, nên mỗi bên đều nhận đủ.
  - Hàng đợi `edusubmit.grading.jobs` vẫn chỉ dành cho việc chấm.
  - Thêm bên mới không phải sửa worker. Đây là nội dung Bài 7.

## Giải thích

### Ba câu hỏi đầu giờ (đo trên máy mình)

1. **Chấm một bài mất 2 giây. Máy khách chờ bao lâu?**
   - Cách Bài 5 (gọi rồi chờ): ít nhất 2 giây, vì thời gian chấm nằm trong phản hồi HTTP.
   - Cách hàng đợi: API trả 202 sau **khoảng 120–160 ms** (ảnh CD1, BT2). Lần gọi đầu khoảng 380–540 ms vì phải khởi động.
   - Con số này lớn hơn mức khoảng 10 ms trong slide, vì `RabbitMqPublisher` của giáo trình mở một connection mới cho **mỗi** lần gửi. Dùng connection singleton sẽ nhanh hơn.
   - Việc chấm **không** nhanh hơn, vẫn 2 giây. Hàng đợi chỉ chuyển phần chờ ra khỏi kết nối HTTP, sang worker.
2. **Dịch vụ chấm tắt 10 phút, 300 sinh viên nộp bài. Bài nộp có mất không?** Không mất.
   - API vẫn trả 202, và bài nằm trong hàng đợi (hàng đợi `durable` + thông điệp `Persistent`).
   - Ảnh PT4: tắt worker, nộp 3 bài thì Ready 3. Bật worker lại thì cả 3 được chấm, hàng đợi về 0.
   - Bài 5 trong tình huống này trả 503 và bài không được nhận.
3. **Ba worker, 10 bài: mỗi bài được chấm mấy lần?**
   - Đúng **một** lần, do một worker chấm. Đo thật được 4/3/3 (bảng BT2).
   - Nếu worker sập khi chưa ack thì bài được giao lại cho worker khác (PT3). Đó là at-least-once: không mất, nhưng có thể chấm trùng.

### Vì sao trả 202 chứ không phải 200

- 200 nghĩa là "xong, kết quả nằm trong phản hồi". Lúc API trả lời thì bài **chưa** được chấm, nên không thể trả 200 kèm điểm.
- 202 Accepted nghĩa là "đã nhận, đang xử lý, hỏi lại sau". API trả về `Location` và `statusUrl` để máy khách hỏi lại (polling).
- `Processing` không phải lỗi. Nó là trạng thái của thiết kế bất đồng bộ.

### Luồng 5 bước

```
Sinh viên ──① POST /api/submissions──▶ Submission.Api :5000 ──③ publish (JSON, Persistent)──▶ RabbitMQ
          ◀──② 202 + submissionId ────┘                         queue edusubmit.grading.jobs
                                                                        │ ④ deliver (một worker rảnh)
                                                                        ▼
                                                                 Grading.Worker ──⑤ chấm xong → BasicAck → broker xóa
```

- **① ②** là đồng bộ: API cấp mã và trả 202 ngay.
- **③ ④ ⑤** là bất đồng bộ: API không biết worker nào chấm, cũng không chờ.

### Ready và Unacked

- **Ready**: thông điệp đang chờ trong hàng đợi, chưa giao cho ai. Ví dụ ảnh PT4a: worker tắt, nộp 3 bài thì Ready 3.
- **Unacked**: thông điệp đã giao cho một worker, nhưng worker chưa ack. Ví dụ ảnh PT3a: W1 đang chấm thì Unacked 1.
- Worker ack xong thì broker xóa thông điệp.
- Nếu worker sập trước khi ack thì thông điệp chuyển từ Unacked về Ready (ảnh PT3b), rồi được giao lại kèm cờ `Redelivered` (ảnh PT3c, dòng `GIAO LAI`).

## Bảng phá thử

| # | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | POST thiếu `answerText` (code giáo trình, commit `a31911f`) | API vẫn 202; worker lỗi; thông điệp kẹt | **202** (#1005); worker in `LOI khi xu ly thong diep, CHUA ack: NullReferenceException`; hàng đợi Ready 0, **Unacked 1**, kẹt mãi | API không kiểm tra đầu vào. `Grade(null)` ném lỗi **trước** `BasicAckAsync`, nên thông điệp không được ack mà cũng không bị nack. **Đã sửa ở BT1:** kiểm tra ở cửa vào, trả 400 (ảnh BT1). | ![PT1](anh/PT1.png) ![PT1-worker](anh/PT1-worker.png) ![PT1-api](anh/PT1-api.png) |
| PT2 | `docker stop edusubmit-rabbitmq` rồi POST | 500 | **500 Internal Server Error** (97 ms) `RabbitMQ.Client.Exceptions.BrokerUnreachableException: None of the specified endpoints were reachable` | API phụ thuộc vào broker. Không có broker thì không gửi được việc. Bài không được nhận, giống ca 503 của Bài 5. Trang quản trị cũng tắt theo broker nên nửa phải ảnh để trống. | ![PT2](anh/PT2.png) |
| PT3 | W1 chấm 30 giây; nộp 1 bài; kill W1 giữa lúc chấm; bật W2 | Thông điệp quay lại hàng đợi, W2 chấm lại | **PT3a:** W1 `Nhan #1007 cham 30s`, Unacked 1. **PT3b:** sau `Stop-Process`, Ready 1, Unacked 0, Consumers 0. **PT3c:** W2 `Nhan #1007 GIAO LAI` rồi `Da cham submission 1007: score=8`, hàng đợi về 0 | `autoAck: false`: broker giữ thông điệp tới khi có ack. Kết nối của W1 đóng thì thông điệp trở về Ready và được giao lại kèm `Redelivered = true` (at-least-once). | ![PT3a](anh/PT3a.png) ![PT3a-worker](anh/PT3a-worker.png) ![PT3b](anh/PT3b.png) ![PT3b-worker-W1](anh/PT3b-worker-W1.png) ![PT3c](anh/PT3c.png) ![PT3c-worker-W2](anh/PT3c-worker-W2.png) |
| PT4 | Tắt worker, nộp 3 bài, bật lại worker | Nộp vẫn 202; Ready 3; bật lại thì chấm hết | **PT4a:** không có tiến trình Grading.Worker (đếm ra 0), 3 lần 202 (#1008–1010), Ready **3**. **PT4b:** bật W1 thì `Da cham` 1008, 1009, 1010 cách nhau 2 giây, Ready **0**, Unacked 0 | Tách rời thời gian: hàng đợi giữ việc khi bên nhận tắt (hàng đợi durable, thông điệp persistent), bên nhận bật lại thì làm tiếp. | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) ![PT4b-worker](anh/PT4b-worker.png) |

Ghi chú: các con số trong cột "Kết quả thật" lấy từ terminal (`rabbitmqctl list_queues`) và trang quản trị trong chính ảnh của ca đó. Trang quản trị tự làm mới mỗi 5 giây, nên mình chờ trang làm mới xong rồi mới chụp.
