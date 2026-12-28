# Bài 8 – Vận hành bằng Docker Compose

**Trương Văn Đức Trung – dtc245200314**

## Thành phần

- `OpsDemo` gồm WebApi và BackendWorker. WebApi đọc cấu hình nhiều lớp, kiểm tra liveness/readiness, gọi HTTP có timeout và retry. Backend có công tắc lỗi, hàng task trong bộ nhớ và dịch vụ xử lý nền.
- `EduSubmitCompose` đóng gói EduSubmit từ Bài 7. Submission.Api gửi công việc vào RabbitMQ, Grading.Worker chấm và phát sự kiện, Notification.Api nhận sự kiện rồi thông báo qua SignalR. Máy khách chạy theo profile `client`. Profile `analytics` bổ sung Analytics.Worker.
- Mỗi thư mục có `.env` chứa MSSV. Trong mạng Compose, các dịch vụ gọi nhau qua tên dịch vụ và cổng nội bộ.

## Chạy bằng Compose

Tại `OpsDemo` chạy `docker compose up -d --build`, sau đó `docker compose ps` và mở `requests.http`. Dùng `docker compose logs -f webapi` để xem các lần thử lại. Dừng bằng `docker compose down`.

Tại `EduSubmitCompose` chạy `docker compose --profile client build`, `docker compose up -d`, `docker compose ps` và `docker compose run --rm realtime-client`. Có thể xem hàng đợi ở trang quản trị RabbitMQ tại cổng 15672. Dừng bằng `docker compose down`.

## Dự đoán trước khi thử

| Ca | Dự đoán |
| --- | --- |
| PT1a | Backend đã tạo task nhưng trả lỗi. WebApi thử lại POST và có thể tạo thêm task cho cùng job vì thiếu khóa. |
| PT1b | Khi gửi lại cùng khóa, Backend trả task cũ với replay=true và chỉ tạo một task. |
| PT2a/b | Khi worker dừng, các job còn trong hàng đợi bền. Khi worker chạy lại, các job được chấm lần lượt. |
| PT3a/b | Khi RabbitMQ dừng, liveness của API vẫn có thể trả 200, còn gửi bài sẽ thất bại. Sau khi broker hoạt động lại, bài mới có thể được chấm. |
| PT4 | Trong container, localhost trỏ về chính worker. Worker sẽ không kết nối được RabbitMQ ở container khác. |

## Cách kiểm tra phá thử bằng Compose

- PT1 dùng các ca 12–16 của OpsDemo, so sánh số task theo jobId.
- PT2 dừng `grading-worker`, chạy `docker compose run --rm --no-deps realtime-client` và gửi thêm hai bài. Xem Ready/Consumers trong Queues, sau đó bật worker và xem log.
- PT3 dừng `rabbitmq`, gửi ca 9 và ca 1, xem `docker compose ps`. Bật lại broker, đợi dịch vụ sẵn sàng rồi gửi bài mới.
- PT4 đổi riêng `RabbitMq__HostName` của worker sang `localhost`, chạy lại và xem `docker compose ps -a` cùng log worker. Khôi phục giá trị `rabbitmq` sau thử nghiệm.

## Ba câu giải thích

1. Image là gói dùng để tạo container. Container là một lần chạy image với tiến trình và trạng thái riêng. Dùng `docker images` và `docker compose ps` để đối chiếu khi Docker hoạt động.
2. `localhost` bên trong worker chỉ chính container worker. Tên `rabbitmq` được Compose phân giải tới dịch vụ RabbitMQ. Khi chạy .NET trực tiếp trên máy, `localhost` có thể trỏ tới broker chạy trên cùng máy.
3. PT1 mô phỏng mất phản hồi sau khi xử lý. Thử lại POST có thể tạo trùng. Idempotency-Key giúp Backend nhận lại kết quả đã lưu cho cùng khóa.

## Kết quả kiểm tra

Chưa ghi kết quả thực nghiệm.

## Bằng chứng

Ảnh được lưu trong thư mục `anh`. Chỉ sử dụng ảnh từ lần chạy thực tế và ghi rõ chế độ chạy.
