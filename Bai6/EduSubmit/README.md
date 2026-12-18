# EduSubmit – phần 3

## Chạy thử

1. Mở terminal ở thư mục `EduSubmit`, chạy `docker compose up -d` và đợi RabbitMQ khỏe mạnh.
2. Restore tuần tự: `dotnet restore EduSubmit.sln --disable-parallel`; sau đó build: `dotnet build EduSubmit.sln --no-restore`.
3. Chạy API: `dotnet run --project src/Submission.Api --urls http://localhost:5000`.
4. Chạy worker ở terminal khác: `dotnet run --project src/Grading.Worker`.
5. Gửi các request trong [`requests.http`](requests.http) hoặc dùng:

```powershell
Invoke-RestMethod -Method Post -Uri http://localhost:5000/api/submissions `
  -ContentType 'application/json' `
  -Body '{"assignmentId":6,"studentId":"SV001","answerText":"Bai lam mau ve xu ly bat dong bo voi RabbitMQ."}'
```

POST hợp lệ trả `202 Accepted`, kèm `Location` và `statusUrl`; worker in điểm sau khoảng hai giây. Để quan sát hàng đợi giữ việc, dừng worker, gửi vài bài rồi xem `Ready` ở `http://localhost:15672`; bật worker lại để xử lý. Có thể chạy đồng thời ba worker: đặt `$env:WORKER_NAME="W1"` (đổi W2/W3 ở các terminal khác) trước khi chạy.

## API và bảo đảm giao việc

- `POST /api/submissions`: kiểm tra `assignmentId`, `studentId`, `answerText`; cấp ID; publish `GradingJobMessage`; trả `202` sau khi publish thành công. Broker không sẵn sàng thì trả `503`, không báo đã nhận bài.
- `GET /api/submissions/{id}`: đọc trạng thái demo trong bộ nhớ; ID lạ trả `404`.
- Queue `edusubmit.grading.jobs` được khai báo durable ở API và Worker với cùng tên; body là JSON UTF-8, persistent.
- Worker chấm theo độ dài câu trả lời (>= 80: 10; >= 40: 8; >= 12: 6; ngắn hơn: 3), giả lập thời gian chấm hai giây, rồi ACK. Thông điệp lỗi định dạng bị NACK không requeue; lỗi tạm thời được requeue.
- Kho bài nộp là `ConcurrentDictionary` trong RAM, ID tăng bằng `Interlocked`. Worker chỉ in kết quả như luồng một chiều trong tài liệu; GET vẫn là `Processing` sau khi chấm. Khởi động lại API làm mất kho demo; triển khai thật cần DB, publisher confirms/outbox và cơ chế chống xử lý trùng.

## Sơ đồ

```mermaid
sequenceDiagram
    participant C as Client
    participant API as Submission.Api :5000
    participant MQ as RabbitMQ
    participant W as Grading.Worker
    C->>API: POST bài làm
    API->>MQ: JSON GradingJobMessage
    API-->>C: 202 + statusUrl
    MQ->>W: Deliver (manual ACK)
    W->>W: Chấm nền ~2 giây
    W->>MQ: BasicAck
```

Phần bài tập mở rộng như priority queue hoặc lưu điểm để GET phản ánh `Graded` chưa được thêm vào yêu cầu hai mục 2 và 3 này.
