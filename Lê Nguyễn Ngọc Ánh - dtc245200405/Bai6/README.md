# Bài 6 – RabbitMQ và Worker Service

Mã sinh viên: **dtc245200405** · Sinh viên: **Lê Nguyễn Ngọc Ánh**

## Cấu trúc

- `src/MessageSender`: gửi message demo vào durable queue.
- `src/TaskProcessor`: worker demo dùng manual acknowledgement và QoS.
- `src/Submission.Api`: nhận bài qua HTTP, lưu trạng thái tạm trong bộ nhớ và publish job lên RabbitMQ.
- `src/Grading.Worker`: tiêu thụ job, chấm theo độ dài câu trả lời, ack khi thành công.
- `src/Messaging.Contracts`: message contract dùng chung.
- `requests.http`: sáu tình huống gọi API và kết quả mong đợi.
- `anh/`: ảnh minh chứng do sinh viên tự chụp trong lúc chạy.

## Chạy

Yêu cầu .NET 10 SDK và Docker Desktop. Từ thư mục `Bai6`:

```powershell
docker compose up -d
dotnet run --project src/Submission.Api --urls http://localhost:5000
dotnet run --project src/Grading.Worker
```

RabbitMQ Management: http://localhost:15672 (guest / guest). Queue chấm bài: `edusubmit.grading.jobs`.

## Giải thích

1. **Vì sao queue durable và message persistent?** Queue durable cùng message persistent giúp RabbitMQ giữ công việc qua lần khởi động lại broker (với điều kiện dữ liệu broker được lưu bền). Điều này giảm nguy cơ mất bài đang chờ.
2. **Vì sao dùng manual ack?** Worker chỉ ack sau khi xử lý xong. Nếu worker dừng trước ack, broker có thể giao lại message cho worker khác; đổi lại cần xử lý message lặp an toàn trong hệ thống thực tế.
3. **QoS/prefetch giới hạn điều gì?** Prefetch 1 giới hạn mỗi worker giữ tối đa một message chưa ack, giúp message còn lại ở Ready và worker khác có thể nhận việc. Đây là cách điều tiết tải, không phải giới hạn tổng số message trong queue.

## Bảng phá thử

| Ca | Thao tác | Kết quả cần quan sát | Ảnh |
|---|---|---|---|
| PT1 | Gửi request 4, thiếu `answerText` | API 202; worker ghi lỗi; Unacked 1 | Chưa chụp |
| PT2 | Dừng RabbitMQ rồi gửi request 5 | HTTP 500 và `BrokerUnreachableException` | Chưa chụp |
| PT3 | Tắt worker khi job đang xử lý rồi bật worker khác | Unacked chuyển thành Ready; log có `GIAO LẠI` | Chưa chụp |
| PT4 | Tắt worker, gửi ba request 6, bật worker lại | Ready 3 giảm về 0 | Chưa chụp |

Ảnh chạy bình thường cần bổ sung: `anh/CD1.png` (API và worker) và `anh/CD2.png` (RabbitMQ Queues). Mỗi ảnh phá thử cần thể hiện thao tác, kết quả, thư mục có MSSV và mã commit ngắn của lần chụp. Ảnh phải được tự chụp, dễ đọc và dưới 1 MB.

## Ảnh các bước đã chụp trong thư mục làm bài

Các ảnh dưới đây là ảnh chụp quá trình làm demo RabbitMQ Worker trong thư mục bài; chúng giúp xem lại các bước và kết quả demo queue `demo.task.queue`. Chúng không thay thế ảnh PT1–PT4 của API chấm bài phía trên.

Ảnh code hai bước đầu của API submission đã chụp trong project:

![Bước 1 bài mới](anh/b1.png)

![Bước 2 bài mới](anh/b2.png)

| Bước | Ảnh |
|---|---|
| 1 | ![Bước 1](anh/step-b1.png) |
| 2 | ![Bước 2](anh/step-b2.png) |
| 3 | ![Bước 3](anh/step-b3.png) |
| 4a | ![Bước 4a](anh/step-b4a.png) |
| 4b | ![Bước 4b](anh/step-b4b.png) |
| 4c | ![Bước 4c](anh/step-b4c.png) |
| 5 | ![Bước 5](anh/step-b5.png) |
| 6 | ![Bước 6](anh/step-b6.png) |
| 7 | ![Bước 7](anh/step-b7.png) |
| 8 | ![Bước 8](anh/step-b8.png) |

## Lưu ý hiện trạng

`Submission.Api` dùng kho trạng thái trong bộ nhớ; trạng thái GET hiện vẫn là `Processing` sau khi worker chấm xong. Bài này tập trung minh họa hàng đợi, worker, ack và giao lại message; muốn hiển thị trạng thái hoàn tất cần thêm kho dùng chung hoặc callback từ worker.
