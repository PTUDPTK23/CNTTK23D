# Nhật Ký Thực Hành Bài 6 (Phần 2): EduSubmit (RabbitMQ & ASP.NET Core)

## Bước 1: Định nghĩa hợp đồng thông điệp (`EduSubmit.Contracts/Messages.cs`)
- Khai báo tên hàng đợi `edusubmit.grading.jobs` và các `record` cho các chặng dữ liệu (`SubmitAssignmentRequest`, `GradingJobMessage`, `SubmissionAcceptedResponse`, `SubmissionStatusResponse`).
- **Minh chứng:**
 ![alt text](image.png)
## Bước 2 & 3: Xây dựng Web API (`Submission.Api/Program.cs`)
- Endpoint `POST /api/submissions` cấp mã `submissionId`, đẩy công việc vào hàng đợi RabbitMQ qua `RabbitMqPublisher` và trả về ngay mã `202 Accepted` kèm `statusUrl`.
- Endpoint `GET /api/submissions/{submissionId}` kiểm tra trạng thái xử lý bài nộp.
- **Minh chứng:**
![alt text](image-1.png)

![alt text](image-2.png)
## Kiểm tra Bước 1–3: Gửi 4 bài nộp khi chưa bật Worker
- Chạy `Submission.Api` ở cổng `5000` và gửi 4 request `POST /api/submissions` (trả về `1001..1004`, trạng thái `Processing`).
- Kiểm tra RabbitMQ Management tab **Queues**: hàng đợi `edusubmit.grading.jobs` lưu giữ `Ready = 4`, `Unacked = 0`.
- **Minh chứng:**
![alt text](image-3.png)

## Bước 4 & 5: Xây dựng và chạy `Grading.Worker` chấm bài
- `Grading.Worker` lắng nghe hàng đợi `edusubmit.grading.jobs`, chấm điểm dựa trên độ dài câu trả lời (trễ 2 giây/bài) và gọi `BasicAckAsync` sau khi chấm xong.
- Chạy đồng thời RabbitMQ, `Submission.Api` và `Grading.Worker`: cả 4 bài tồn đọng được chấm lần lượt (`score=8`) và hàng đợi trở về `Ready = 0`, `Unacked = 0`.
- **Minh chứng:**
 ![alt text](image-4.png)
 ![alt text](image-5.png)
## Bước 6: Thí nghiệm kiểm chứng chịu lỗi (Tách rời thời gian & Giao lại khi Worker sập)
- **Thí nghiệm 1 (Tách rời thời gian):** Tắt `Grading.Worker`, nộp 3 bài qua `Submission.Api` (trả về `202 Accepted` ngay lập tức, hàng đợi lưu `Ready = 3`), sau đó bật lại Worker để tự động chấm tiếp cả 3 bài mà không mất bài nào.
- **Thí nghiệm 2 (Tự động giao lại với cờ `GIAO LAI`):** Bật Worker `W1` chấm chậm 30 giây, ngắt ngang `W1` (`Ctrl+C`) khi vừa nhận bài `#1009` (chưa kịp gọi `BasicAckAsync`). RabbitMQ tự động trả bài về hàng đợi và giao cho Worker `W2` xử lý hoàn tất với cờ `GIAO LAI` (`ea.Redelivered = true`).
- **Minh chứng:**
![tn1](image-6.png)
![tn2](image-7.png)