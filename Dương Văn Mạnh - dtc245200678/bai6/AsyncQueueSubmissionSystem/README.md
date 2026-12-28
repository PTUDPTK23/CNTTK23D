# AsyncQueueSubmissionSystem (EduSubmit)

Hệ thống nộp và chấm bài bất đồng bộ qua RabbitMQ (`edusubmit.grading.jobs`).

## Cấu trúc solution

- `src/EduSubmit.Contracts`: `MessagingNames.GradingQueue` và 4 record (`SubmitAssignmentRequest`, `GradingJobMessage`, `SubmissionAcceptedResponse`, `SubmissionStatusResponse`).
- `src/Submission.Api`: Web API trên cổng `5000`, nhận `POST /api/submissions`, kiểm tra dữ liệu, gửi job lên RabbitMQ và trả `202 Accepted`.
- `src/Grading.Worker`: Ứng dụng console lắng nghe `edusubmit.grading.jobs`, chấm bài giả lập 2 giây rồi mới gọi `BasicAckAsync`.

## Chạy hệ thống

1. RabbitMQ:
   ```powershell
   docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
   ```
2. API:
   ```powershell
   dotnet run --project src/Submission.Api
   ```
3. Worker (truyền tên worker qua đối số đầu tiên hoặc biến `Worker__Name`, mặc định `W1`):
   ```powershell
   dotnet run --project src/Grading.Worker -- W1
   dotnet run --project src/Grading.Worker -- W2
   dotnet run --project src/Grading.Worker -- W3
   ```

---

## Bài tập cuối chương (kết quả chạy thật)

### BT1 (bắt buộc): Thêm `Priority` (1–3)

- `SubmitAssignmentRequest` và `GradingJobMessage` trong `src/EduSubmit.Contracts/Messages.cs` thêm `int Priority = 1` ở cuối record (tương thích ngược).
- `POST /api/submissions` kiểm tra `Priority` phải nằm trong `[1, 3]`; ngoài khoảng trả `400 Bad Request` (`{"error":"Priority must be between 1 and 3."}`).
- `requests.http` đã có sẵn cả ca `priority: 3` (`202 Accepted`) và `priority: 9` (`400 Bad Request`).
- Log chạy thật:
  - `priority=9` → `400 | {"error":"Priority must be between 1 and 3."}`
  - `priority=3` (`submissionId=1001`) → `202`, worker log: `[W1] Da cham submission 1001: score=6, priority=3, student=SV001, assignment=1`
  - Không truyền `priority` (`submissionId=1002`) → `202`, worker mặc định `priority=1`: `[W2] Da cham submission 1002: score=6, priority=1, student=SV002, assignment=1`

### BT2: Ba `Grading.Worker` cùng lúc, gửi 10 bài (`1001`–`1010`)

| Worker | Các bài được chấm | Số lượng |
| --- | --- | --- |
| `W1` | `1001`, `1004`, `1007`, `1010` | 4 |
| `W2` | `1002`, `1005`, `1008` | 3 |
| `W3` | `1003`, `1006`, `1009` | 3 |

**Giải thích:** Khi cả 3 worker cùng lắng nghe hàng đợi `edusubmit.grading.jobs` và kết nối trước khi gửi bài, RabbitMQ áp dụng cơ chế **Competing Consumers** kết hợp phân phối vòng tròn (**round-robin**), gửi lần lượt từng job sang `W1` → `W2` → `W3` → `W1`... nên 10 bài được chia đều `4 / 3 / 3` và mỗi bài chỉ được chấm bởi đúng một worker.

### BT3: Tắt worker trước khi ack, bật lại và quan sát giao lại

- Gửi `submissionId=1025` khi `W1` đang chạy:
  - Lúc `W1` log `[W1] Nhan submission 1025 (priority=3) -> dang cham 2s...` (chưa ack), kiểm tra `rabbitmqctl list_queues`:
    - `edusubmit.grading.jobs`: `Ready = 0`, `Unacked = 1`
- Tắt đột ngột `W1` trước khi hết 2 giây (trước `BasicAckAsync`):
  - Kiểm tra lại `rabbitmqctl list_queues`:
    - `edusubmit.grading.jobs`: `Ready = 1`, `Unacked = 0`
- Bật lại worker:
  - Worker nhận lại thông điệp với cờ `ea.Redelivered == true`:
    - `[Grading.Worker] Nhan submission 1025 (priority=3) (GIAO LAI) -> dang cham 2s...`
    - `[Grading.Worker] Da cham submission 1025: score=6, priority=3, student=BT3-EXACT, assignment=1`
  - Sau khi `BasicAckAsync` xong: `Ready = 0`, `Unacked = 0`.

### BT4: `Notification.Worker` nghe CÙNG hàng đợi `edusubmit.grading.jobs`

**Kết quả chạy thật** (bật đồng thời `Grading.Worker` và `Notification.Worker` trên cùng `edusubmit.grading.jobs`, gửi 4 bài `1026`–`1029`):
- `Grading.Worker` nhận: `1026` (`BT4-1`), `1028` (`BT4-3`).
- `Notification.Worker` nhận: `1027` (`BT4-2`), `1029` (`BT4-4`).
- **Kết luận:** Hai worker **KHÔNG** cùng nhận một thông điệp. Vì cả hai cùng consume một queue duy nhất (`edusubmit.grading.jobs`), RabbitMQ chia tải theo mô hình **Competing Consumers** — mỗi thông điệp chỉ giao cho 1 consumer nên một nửa số bài bị mất thông báo, nửa còn lại không được chấm.

**Đề xuất cách sửa (mô hình Publish/Subscribe với `fanout` exchange):**
1. `Submission.Api` khai báo một exchange kiểu `fanout` (ví dụ `edusubmit.submissions.fanout`) và publish thông điệp vào exchange này (với `routingKey: ""`) thay vì gửi thẳng vào default exchange.
2. `Grading.Worker` khai báo hàng đợi riêng `edusubmit.grading.jobs` và bind (`QueueBindAsync`) vào `edusubmit.submissions.fanout`.
3. `Notification.Worker` khai báo hàng đợi riêng `edusubmit.notifications.jobs` và bind (`QueueBindAsync`) vào cùng `edusubmit.submissions.fanout`.
4. Khi đó, mỗi bài nộp sẽ được `fanout` nhân bản vào cả hai hàng đợi: `Grading.Worker` chấm tất cả bài, đồng thời `Notification.Worker` gửi thông báo cho tất cả bài; nếu bật nhiều `Grading.Worker` thì chúng vẫn chia tải trên riêng hàng đợi `edusubmit.grading.jobs`.
