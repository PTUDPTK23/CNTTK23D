
## Giải thích

1. **Vì sao API trả về `202 Accepted` chứ không phải `200 OK`?**
   - `200 OK` biểu thị yêu cầu đã được xử lý xong hoàn toàn và trả về kết quả cuối cùng.
   - Trong kiến trúc bất đồng bộ dùng RabbitMQ, `Submission.Api` chỉ kiểm tra hợp lệ và đẩy message vào hàng đợi, còn việc chấm bài do `Grading.Worker` xử lý nền sau đó. Trả về `202 Accepted` giúp thông báo cho client rằng hệ thống đã tiếp nhận yêu cầu để xử lý bất đồng bộ, tránh chờ lâu hoặc timeout.

2. **Ý nghĩa của `Ready` và `Unacked` trong RabbitMQ:**
   - **`Ready`**: Số lượng message đang nằm chờ sẵn trong hàng đợi, chưa có worker nào lấy ra xử lý.
   - **`Unacked` (Unacknowledged)**: Số lượng message đã được giao cho worker xử lý nhưng chưa nhận được tín hiệu xác nhận hoàn thành (`BasicAck`). Nếu worker gặp sự cố trước khi ack, RabbitMQ sẽ đưa message quay lại trạng thái `Ready` để worker khác xử lý, tránh mất dữ liệu.

3. **Nhiều worker cùng đọc một hàng đợi và mở rộng `Notification.Worker`:**
   - **Nhiều `Grading.Worker` cùng đọc một hàng đợi (Competing Consumers):** RabbitMQ tự phân phối message cho từng worker (round-robin kết hợp `prefetch`), giúp chia tải và chấm bài song song mà mỗi bài nộp chỉ được xử lý bởi đúng 1 worker.
   - **Mở rộng thêm `Notification.Worker`:** Không cho đọc chung queue chấm bài (sẽ tranh mất message của `Grading.Worker`). Thay vào đó dùng **Exchange** (`fanout` hoặc `topic`) để định tuyến cùng một sự kiện sang 2 queue riêng (`grading_queue` và `notification_queue`), hoặc để `Grading.Worker` phát tiếp sự kiện đã chấm xong sang queue riêng cho `Notification.Worker`.

## Bảng phá thử

| Mã | Kịch bản phá thử | Kết quả quan sát | Ảnh minh chứng |
|---|---|---|---|
| PT1 | Tắt Worker, gửi bài qua API | API vẫn trả 202, message nằm chờ ở trạng thái `Ready` trong RabbitMQ | ![PT1](anh/PT1.png) |
| PT2 | Khởi động lại Worker khi có message tồn | Worker tự động lấy các message đang `Ready` ra xử lý hết | ![PT2](anh/PT2.png) |
| PT3 | Gửi request với `priority` không hợp lệ | API từ chối và trả về `400 Bad Request`, không đẩy vào queue | ![PT3](anh/PT3.png) |
| PT4 | Worker gặp lỗi khi đang chấm bài | Message không bị mất mà được đưa lại vào hàng đợi (requeue) | ![PT4](anh/PT4.png) |

## Ảnh chạy được

- **CD1 (Terminal các project chạy đúng):**
  ![CD1](anh/CD1.png)
- **CD2 (RabbitMQ Queues thấy Ready/Unacked):**
  ![CD2](anh/CD2.png)

## Giải thích

1. **Vì sao API trả về `202 Accepted` chứ không phải `200 OK`?**
   - `200 OK` biểu thị yêu cầu đã được xử lý xong hoàn toàn và trả về kết quả cuối cùng.
   - Trong kiến trúc bất đồng bộ dùng RabbitMQ, `Submission.Api` chỉ kiểm tra hợp lệ và đẩy message vào hàng đợi, còn việc chấm bài do `Grading.Worker` xử lý nền sau đó. Trả về `202 Accepted` để báo cho client biết hệ thống đã tiếp nhận yêu cầu xử lý nền, tránh chờ lâu hoặc timeout.

2. **Ý nghĩa của `Ready` và `Unacked` trong RabbitMQ:**
   - **`Ready`**: Số lượng message đang nằm chờ sẵn trong hàng đợi, chưa có worker nào lấy ra xử lý.
   - **`Unacked` (Unacknowledged)**: Số lượng message đã được giao cho worker xử lý nhưng chưa nhận tín hiệu xác nhận (`BasicAck`). Nếu worker gặp sự cố trước khi ack, RabbitMQ đưa message quay lại `Ready` để tránh mất dữ liệu.

3. **Nhiều worker cùng đọc một hàng đợi và mở rộng `Notification.Worker`:**
   - **Nhiều `Grading.Worker` cùng đọc một hàng đợi (Competing Consumers):** RabbitMQ tự phân phối message cho từng worker (round-robin kết hợp `prefetch`), giúp chia tải và chấm bài song song mà mỗi bài nộp chỉ được xử lý bởi đúng 1 worker.
   - **Mở rộng thêm `Notification.Worker`:** Không cho đọc chung queue chấm bài vì sẽ tranh mất message của `Grading.Worker`. Thay vào đó dùng **Exchange** (`fanout` hoặc `topic`) để định tuyến sang 2 queue riêng (`grading_queue` và `notification_queue`), hoặc để `Grading.Worker` phát sự kiện đã chấm xong sang queue riêng cho `Notification.Worker`.

## Bảng phá thử

| Mã | Kịch bản phá thử | Kết quả quan sát | Ảnh minh chứng |
|---|---|---|---|
| PT1 | Tắt Worker, gửi bài qua API | API vẫn trả 202, message nằm chờ ở trạng thái `Ready` trong RabbitMQ | ![PT1](anh/PT1.png) |
| PT2 | Khởi động lại Worker khi có message tồn | Worker tự động lấy các message đang `Ready` ra xử lý hết | ![PT2](anh/PT2.png) |
| PT3 | Gửi request với `priority` không hợp lệ | API từ chối và trả về `400 Bad Request`, không đẩy vào queue | ![PT3](anh/PT3.png) |
| PT4 | Worker gặp lỗi khi đang chấm bài | Message không bị mất mà được đưa lại vào hàng đợi (requeue) | ![PT4](anh/PT4.png) |

## Ảnh chạy được

- **CD1 (Terminal các project chạy đúng):**
  ![CD1](anh/CD1.png)
- **CD2 (RabbitMQ Queues thấy Ready/Unacked):**
  ![CD2](anh/CD2.png)
