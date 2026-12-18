# AsyncQueueSubmissionSystem

Demo luồng nộp bài bất đồng bộ bằng ASP.NET Core Minimal API, RabbitMQ và một
worker console. API nhận bài và trả `202 Accepted`; Grading.Worker lấy job từ queue,
chấm giả lập trong hai giây rồi mới ACK.

## Chạy theo ba cửa sổ terminal

### Cửa sổ 1: RabbitMQ

```powershell
docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

### Cửa sổ 2: Submission.Api

```powershell
dotnet run --project src/Submission.Api --urls http://localhost:5000
```

### Cửa sổ 3: Grading.Worker

```powershell
dotnet run --project src/Grading.Worker
```

Gửi bốn request trong [`requests.http`](requests.http) khi worker chưa chạy để thấy
hàng đợi giữ các job. Sau đó bật worker và quan sát bốn dòng `Da cham submission`;
RabbitMQ queue còn `Ready = 0`, `Unacked = 0`.

Để chạy trình diễn tuần tự và in cả kết quả nộp, queue, worker và truy vấn trạng thái
trên một terminal:

```powershell
.\scripts\demo-steps-5-6.ps1
```

## Cấu trúc

- `EduSubmit.Contracts`: tên queue và bốn record dùng chung giữa API và worker.
- `Submission.Api`: tạo submission, publish job và trả `202` cùng `statusUrl`.
- `Grading.Worker`: consume job với `autoAck: false`, chấm xong rồi ACK.

## Bước 6: Kiểm tra trạng thái

POST trả `statusUrl`, sau đó máy khách dùng `GET /api/submissions/{submissionId}` để
hỏi trạng thái. Trong bài này, API và worker giao tiếp một chiều qua RabbitMQ nên
GET vẫn trả `Processing` cả sau khi worker đã chấm xong. `SubmissionStore` giữ trạng
thái trong `ConcurrentDictionary` của tiến trình API; luồng worker gọi ngược API để
cập nhật kết quả chưa thuộc phần thực hành này.

Các request GET mẫu nằm ở cuối [`requests.http`](requests.http). Mã submission bắt
đầu từ `1001` sau mỗi lần khởi động API; mã không tồn tại trả `404`.
