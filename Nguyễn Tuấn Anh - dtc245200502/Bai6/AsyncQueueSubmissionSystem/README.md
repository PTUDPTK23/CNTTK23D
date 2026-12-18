# AsyncQueueSubmissionSystem (EduSubmit — Bài 6)

**Sinh viên thực hiện:** Nguyễn Tuấn Anh — **MSSV:** `dtc245200502`  

Ứng dụng nộp bài và chấm bài bất đồng bộ qua RabbitMQ sử dụng .NET 10 và `RabbitMQ.Client` `7.2.2`.

## Cấu trúc solution

- [AsyncQueueSubmissionSystem.slnx](AsyncQueueSubmissionSystem.slnx)
- `src/EduSubmit.Contracts`: hợp đồng dùng chung ([Messages.cs](src/EduSubmit.Contracts/Messages.cs)) gồm `MessagingNames.GradingQueue = "edusubmit.grading.jobs"` và 4 record (`SubmitAssignmentRequest`, `GradingJobMessage`, `SubmissionAcceptedResponse`, `SubmissionStatusResponse`, đã bổ sung `int Priority = 1` ở cuối `SubmitAssignmentRequest` và `GradingJobMessage` cho **BT1**).
- `src/Submission.Api`: Web API cổng `5000` ([Program.cs](src/Submission.Api/Program.cs)), kiểm tra `studentId`, `answerText` (bắt buộc) và `priority` trong `1..3` (sai trả `400 Bad Request`), lưu trạng thái `"Processing"` vào `SubmissionStore`, đẩy `GradingJobMessage` qua `RabbitMqPublisher` và trả `202 Accepted`.
- `src/Grading.Worker`: Console worker ([Program.cs](src/Grading.Worker/Program.cs)), đặt `BasicQosAsync(prefetchCount: 1)`, nhận việc từ `edusubmit.grading.jobs` (`autoAck: false`), hỗ trợ `WORKER_NAME` và `GRADING_DELAY_SECONDS`, in log `priority` + cờ `GIAO LAI`, chấm điểm theo độ dài `AnswerText` rồi mới gọi `BasicAckAsync`.
- `src/Notification.Worker`: Console worker ([Program.cs](src/Notification.Worker/Program.cs)) dùng cho thí nghiệm **BT4** (nghe chung hàng đợi `edusubmit.grading.jobs`).
- [requests.http](requests.http): 11 request kiểm thử REST Client (`GET /`, 4 lần `POST` hợp lệ `SV001`–`SV004`, `GET 1001`, `GET 9999`, JSON hỏng `{ abc`, thiếu `answerText` `SV999`, `priority=3`, `priority=9`) + ghi chú ca tắt RabbitMQ.

## Giải thích kiến trúc & Luồng 5 bước

```text
Máy khách ──(1) POST /api/submissions──▶ Submission.Api (:5000)
          ◀─(2) 202 Accepted + statusUrl ─┘        │
                                       (3) BasicPublishAsync
                                                   ▼
                                     RabbitMQ (edusubmit.grading.jobs)
                                                   │
                                       (4) deliver (autoAck: false)
                                                   ▼
                                           Grading.Worker
                                     (5) chấm 2s ─▶ BasicAckAsync
```

1. Máy khách gửi `POST /api/submissions` tới `Submission.Api` (`http://localhost:5000`).
2. `Submission.Api` kiểm tra hợp lệ, cấp `submissionId` (từ `1001`), lưu `"Processing"` vào `SubmissionStore` và trả ngay **`202 Accepted`** kèm `statusUrl`.
3. `RabbitMqPublisher` tuần tự hóa `GradingJobMessage` sang JSON UTF-8 (`Persistent = true`) và đẩy vào hàng đợi `edusubmit.grading.jobs` (`durable: true`).
4. `Grading.Worker` nhận thông điệp (`autoAck: false`), chấm điểm (`>= 80` → `10`, `>= 40` → `8`, `>= 12` → `6`, ngắn hơn → `3`) và giả lập độ trễ 2 giây.
5. Chấm xong, `Grading.Worker` in log và gọi `BasicAckAsync` để RabbitMQ xóa thông điệp khỏi hàng đợi.

- **Vì sao trả `202 Accepted` thay vì `200 OK`:** API chỉ tiếp nhận yêu cầu và đưa việc vào hàng đợi, chưa chấm ngay trong kết nối HTTP nên trả `202` ("đã nhận, đang xử lý") kèm `statusUrl` để hỏi lại sau.
- **`Ready` và `Unacked`:** `Ready` là số thông điệp đang chờ trong hàng đợi để giao cho worker; `Unacked` là số thông điệp đã giao cho worker nhưng chưa được xác nhận xong (`BasicAckAsync`).

## Minh chứng thực hành tại `Bai6/ảnh`

> Bấm vào tên file ảnh bên dưới để mở trực tiếp ảnh tại thư mục `Bai6/ảnh`:

| Bước | Minh chứng | Ảnh tại `Bai6/ảnh` |
| --- | --- | --- |
| Bước 1 | RabbitMQ Management `Overview` (`http://localhost:15672/#/`) | [bước 1.png](<../ảnh/bước 1.png>) |
| Bước 2 | `POST` SV001 trả `202` (`submissionId: 1008`) | [bước 2 SV1.png](<../ảnh/bước 2 SV1.png>) |
| Bước 2 | `POST` SV002 trả `202` (`submissionId: 1025`) | [bước 2 SV2.png](<../ảnh/bước 2 SV2.png>) |
| Bước 2 | `POST` SV003 trả `202` (`submissionId: 1026`) | [bước 2 SV3.png](<../ảnh/bước 2 SV3.png>) |
| Bước 2 | `POST` SV004 trả `202` (`submissionId: 1032`) | [bước 2 SV4.png](<../ảnh/bước 2 SV4.png>) |
| Bước 2 | Tab `Queues`: `edusubmit.grading.jobs` (`Ready = 32`) | [bước 2 edusubmit.grading.jobs.png](<../ảnh/bước 2 edusubmit.grading.jobs.png>) |
| Bước 3 | 4 lần `POST` trả `202` (`submissionId: 1004`) | [bước 3 4 lần 202.png](<../ảnh/bước 3 4 lần 202.png>) |
| Bước 3 | Tab `Queues`: `Ready = 4, Unacked = 0, Total = 4` | [bước 3 Ready = 4..png](<../ảnh/bước 3 Ready = 4..png>) |
| Bước 4 & 5 | `Grading.Worker` in 4 dòng `Da cham submission 1001..1004` | [bước 4+5 4 dòng da cham.png](<../ảnh/bước 4+5 4 dòng da cham.png>) |
| Bước 4 & 5 | Tab `Queues`: hàng đợi về `Ready = 0, Unacked = 0` | [bước 4 +5 hàng đợi về 0.png](<../ảnh/bước 4 +5 hàng đợi về 0.png>) |

### Xem trước ảnh minh chứng

- **Bước 1:** [Mở ảnh bước 1.png](<../ảnh/bước 1.png>)  
  ![Bước 1 - RabbitMQ Overview](<../ảnh/bước 1.png>)
- **Bước 2:** [SV1](<../ảnh/bước 2 SV1.png>) · [SV2](<../ảnh/bước 2 SV2.png>) · [SV3](<../ảnh/bước 2 SV3.png>) · [SV4](<../ảnh/bước 2 SV4.png>) · [edusubmit.grading.jobs](<../ảnh/bước 2 edusubmit.grading.jobs.png>)  
  ![Bước 2 - SV004 trả 202](<../ảnh/bước 2 SV4.png>)
  ![Bước 2 - Hàng đợi edusubmit.grading.jobs](<../ảnh/bước 2 edusubmit.grading.jobs.png>)
- **Bước 3:** [4 lần 202](<../ảnh/bước 3 4 lần 202.png>) · [Ready = 4](<../ảnh/bước 3 Ready = 4..png>)  
  ![Bước 3 - 4 lần POST trả 202 (submissionId 1004)](<../ảnh/bước 3 4 lần 202.png>)
  ![Bước 3 - RabbitMQ Queues Ready = 4](<../ảnh/bước 3 Ready = 4..png>)
- **Bước 4 & 5:** [4 dòng Da cham](<../ảnh/bước 4+5 4 dòng da cham.png>) · [Hàng đợi về 0](<../ảnh/bước 4 +5 hàng đợi về 0.png>)  
  ![Bước 4 & 5 - Grading.Worker in 4 dòng Da cham](<../ảnh/bước 4+5 4 dòng da cham.png>)
  ![Bước 4 & 5 - Hàng đợi về Ready 0 Unacked 0](<../ảnh/bước 4 +5 hàng đợi về 0.png>)

## Bài tập cuối chương (BT1–BT4)

### BT1 (bắt buộc) — Thêm `Priority` và kiểm tra đầu vào
- Đã thêm `int Priority = 1` vào cuối `SubmitAssignmentRequest` và `GradingJobMessage` trong [Messages.cs](src/EduSubmit.Contracts/Messages.cs).
- Kết quả chạy thực tế:
  - `POST` với `"priority": 9` → `400 Bad Request`: `{"error":"priority chi nhan 1 (thuong), 2 (cao), 3 (khan)."}`
  - `POST` thiếu `answerText` → `400 Bad Request`: `{"error":"studentId va answerText la bat buoc."}`
  - `POST` với `"priority": 3` (`SV005`) → `202 Accepted` (`submissionId: 1001`), `[W1]` log: `[W1] Da cham submission 1001: score=8, student=SV005, priority=3 (tong 1)`.

### BT2 — Ba `Grading.Worker` cùng lúc, gửi 10 bài (`1002`–`1011`)

| Worker | Bài đã chấm (`submissionId`) | Số bài |
| --- | --- | --- |
| `W1` | `1004`, `1007`, `1010` | 3 |
| `W2` | `1002`, `1005`, `1008`, `1011` | 4 |
| `W3` | `1003`, `1006`, `1009` | 3 |
| **Tổng** | **Không bài nào trùng** | **10** |

- **Giải thích:** RabbitMQ phân phối theo cơ chế **competing consumers** kết hợp `BasicQosAsync(prefetchCount: 1)` — mỗi thông điệp chỉ giao cho đúng **một** worker đang rảnh; khi một worker xong và gửi `BasicAckAsync`, broker mới giao tiếp, nên 10 bài chia đều `3 / 4 / 3` không trùng lặp.

### BT3 — Tắt worker trước khi `ack`, bật lại, quan sát giao lại
- Chạy `W1` với `GRADING_DELAY_SECONDS=10`, gửi bài `#1012` (`SV777`):
  - Khi `W1` đang chấm (chưa `ack`): `edusubmit.grading.jobs` có **`Ready = 0, Unacked = 1`**.
  - Tắt đột ngột `W1` giữa chừng: RabbitMQ phát hiện kết nối đóng mà chưa có `ack` nên trả thông điệp về hàng đợi (**`Ready = 1, Unacked = 0`**).
  - Bật `W2`: log `[W2] Nhan #1012 (priority=1) GIAO LAI, cham 2s...` → `[W2] Da cham submission 1012: score=8, student=SV777, priority=1 (tong 1)`.

### BT4 — `Notification.Worker` nghe cùng hàng đợi `edusubmit.grading.jobs`
- Chạy song song `W2` (`Grading.Worker`) và `Notification.Worker` cùng nghe `edusubmit.grading.jobs`, gửi 4 bài (`1013`–`1016`):
  - Kết quả thực tế: **không** cùng nhận — `W2` chỉ chấm `1013` (`SV101`), còn `Notification.Worker` lấy mất 3 bài `1014`, `1015`, `1016` (`[Notification] Ghi nhat ky: submission 1014..1016`) rồi `ack`, khiến 3 bài này không được `Grading.Worker` chấm.
- **Đề xuất cách sửa (Fanout Exchange):** Thay vì để hai dịch vụ khác vai trò cùng nghe một hàng đợi, `Grading.Worker` sau khi chấm xong sẽ phát sự kiện `SubmissionGraded` lên một **fanout exchange** (ví dụ `edusubmit.grading.events`), mỗi dịch vụ tạo một hàng đợi riêng (`grading.audit.queue`, `notification.queue`) bind vào exchange đó để mọi bên quan tâm đều nhận được bản sao độc lập (Bài 7).

## Phá thử

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
| --- | --- | --- | --- |
| `POST` thiếu `answerText` *(chạy trước BT1 validation)* | API chưa kiểm tra đầu vào vẫn trả `202`, worker lỗi null và không `ack` được | `202`; worker lỗi `NullReferenceException`, `Unacked = 1` kẹt mãi *(sau BT1 API chặn và trả `400`)* | Trước BT1 không validate ở API nên lỗi rơi vào worker trước khi `BasicAckAsync` |
| `POST` JSON hỏng `{ abc` *(đã chạy thực tế)* | API từ chối ngay khi đọc body, không đẩy vào hàng đợi | `400 Bad Request`, không vào hàng đợi | Minimal API tự từ chối khi deserialize JSON lỗi |
| Tắt RabbitMQ rồi `POST` *(đối chiếu giáo trình)* | API không kết nối được broker nên trả lỗi `500` | `500 BrokerUnreachableException` | Phụ thuộc chuyển từ worker sang message broker |
| `docker pause` RabbitMQ rồi `POST` *(đối chiếu giáo trình)* | Kết nối treo chờ broker phản hồi đến khi hết timeout | Treo, hết giờ chờ sau 40 giây | Không đặt timeout ngắn khi gửi thông điệp |
| `Notification.Worker` nghe chung queue *(đã chạy thực tế — BT4)* | Hai worker chia nhau thông điệp trên cùng 1 hàng đợi | `Notification.Worker` lấy mất `3/4` bài (`1014`–`1016`), chỉ `1013` được chấm | Một hàng đợi = chia việc giữa các consumer (competing consumers) |
| Đổi `GradingQueue` ở worker *(đối chiếu giáo trình)* | Worker lắng nghe sai hàng đợi nên không nhận được việc | Worker chờ mãi; tạo 2 hàng đợi trên `15672` | Khai báo khác tên = tạo hàng đợi mới |
