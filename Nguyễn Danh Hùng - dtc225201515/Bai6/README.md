# Bài 6 - Hàng đợi RabbitMQ và Worker

Sinh viên: **Nguyễn Danh Hùng - dtc225201515**

Bài nằm độc lập trong `Bai6/`, không sửa các thư mục bài trước. Luồng xử lý là `Submission.Api -> RabbitMQ durable queue grading.jobs -> Grading.Worker`. API trả ngay `202 Accepted`, worker chấm sau và dùng manual ACK.

## Chạy

```powershell
docker compose up -d
dotnet restore Bai6.sln
dotnet run --project src/Submission.Api
```

Mở thêm ba terminal, mỗi terminal đặt một `WORKER_ID` khác nhau:

```powershell
$env:WORKER_ID='W1'
dotnet run --project src/Grading.Worker
```

Terminal khác dùng `W2`, `W3`. Terminal thứ năm gửi 10 bài:

```powershell
dotnet run --project src/TaskQueueDemo -- 10
```

Mỗi worker đặt `prefetch=1`, vì vậy 10 bài được chia cho các competing consumers. RabbitMQ Management ở `http://localhost:15672` với `guest/guest`.

## BT1 bắt buộc - Priority

`SubmitAssignmentRequest` và `GradingJobMessage` có `Priority` mặc định bằng 1. API chỉ nhận 1, 2, 3, sai trả HTTP 400. Publisher khai báo queue `x-max-priority=3`, đặt message persistent và gán priority. Các request nằm trong `requests.http`.

![Bước API nhận priority](docs/code-step-1.svg)

## BT2 - ba worker chia 10 bài

Ba process cùng consume một queue. RabbitMQ giao mỗi delivery cho một consumer, `prefetch=1` ngăn một worker giữ nhiều bài chưa ACK. Log có dạng `[W2] Nhận #1002` và `[W2] Đã chấm #1002, ACK`.

| Worker | Submission nhận | ACK thành công | Giải thích |
|---|---|---|---|
| W1 | ghi theo log thực tế | ghi theo log thực tế | competing consumer |
| W2 | ghi theo log thực tế | ghi theo log thực tế | competing consumer |
| W3 | ghi theo log thực tế | ghi theo log thực tế | competing consumer |

![Bước worker ACK](docs/code-step-2.svg)

## BT3 - Ready/Unacked và requeue

Chạy worker với `STOP_BEFORE_ACK=1`. Trong lúc chấm, RabbitMQ hiển thị message ở `Unacked`. Khi process bị dừng trước ACK, broker đóng connection và đưa message về `Ready`. Bật lại worker bình thường để message được giao lại và ACK. Đây là at-least-once, nên handler thực tế cần idempotency theo `SubmissionId`.

## BT4 - Notification.Worker và fanout

Nếu `Notification.Worker` consume cùng `grading.jobs`, RabbitMQ chia mỗi message cho **một** consumer, nên worker thông báo sẽ mất các bài mà Grading.Worker nhận. Cách sửa là publish sự kiện `SubmissionGraded` vào exchange kiểu `fanout`, rồi tạo queue riêng `notification.jobs` và bind vào exchange. Grading.Worker vẫn nhận `grading.jobs`, Notification.Worker nhận bản sao ở queue riêng.

## Bảng phá thử

| Ca | Thao tác | Dự đoán | Kết quả cần ghi |
|---|---|---|---|
| 1 | POST priority 3 | hợp lệ, trả 202 | worker nhận job khẩn |
| 2 | POST priority 9 | API chặn | HTTP 400 |
| 3 | POST thiếu answerText | API chặn | HTTP 400 |
| 4 | chạy W1/W2/W3 với 10 bài | chia việc | đủ 10 ACK, không trùng |
| 5 | dừng worker trước ACK | broker requeue | Ready tăng rồi worker khác nhận |
| 6 | tắt RabbitMQ rồi POST | broker không kết nối | HTTP 503 |

## Tự kiểm trước khi nộp

```powershell
dotnet build Bai6.sln --no-restore
```

Không commit `bin/`, `obj/`. Hai ảnh trong `docs/` là ảnh minh chứng các đoạn code chính và được đẩy chung trong PR.
