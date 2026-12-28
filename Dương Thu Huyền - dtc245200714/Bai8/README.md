# Bài 8 – Vận hành Docker Compose

**Dương Thu Huyền – dtc245200714**

## Cấu trúc

- `OpsDemo` gồm WebApi, BackendWorker và Shared. Hai dịch vụ giao tiếp HTTP, có health, retry và khóa lũy đẳng.
- `EduSubmitCompose` gồm Submission.Api, Grading.Worker, Notification.Api, máy khách SignalR, RabbitMQ và Analytics.Worker tùy chọn.
- `anh` chứa ảnh dựng từ mã nguồn. Ảnh kết quả chạy Docker cần bổ sung trên máy có Docker.

## Chạy OpsDemo

Cần .NET 10 và Docker Compose. Từ thư mục `Bai8`, vào `OpsDemo`.

1. Chạy riêng hai tiến trình bằng `dotnet run --project src/BackendWorker` và `dotnet run --project src/WebApi` trong hai terminal. Gửi ca 4 trong `requests.http`.
2. Dừng hai tiến trình bằng Ctrl+C. Chạy `docker compose up -d --build`, sau đó `docker compose ps`. Ca 3 trả `runMode=docker-compose`.
3. Xem log bằng `docker compose logs -f webapi`. Để thử timeout và retry, sửa `LoseReply` của backendworker thành `"true"`, chạy lại `docker compose up -d`. Gửi ca 13, xem ca 16, khởi động lại backend để đặt lại lần mất phản hồi rồi gửi ca 15 và 16. Khôi phục `LoseReply` về `"false"`.
4. Dừng bằng `docker compose down`.

## Chạy EduSubmit

Vào `EduSubmitCompose`, chạy `docker compose up -d --build` rồi `docker compose ps`. Gửi ca 4 và ca 5 trong `requests.http`, cập nhật `@id` theo mã trả về. Chạy máy khách bằng `docker compose run --rm realtime-client`. Trang RabbitMQ tại http://localhost:15672 dùng tài khoản mặc định của image trên máy cục bộ. Bật thống kê bằng `docker compose --profile analytics up -d --build`. Xem log bằng `docker compose logs grading-worker notification-api`. Dừng bằng `docker compose down`.

## Dự đoán và phá thử

Các dự đoán dưới đây chưa được xác nhận bằng Docker. Sau khi chạy, bổ sung kết quả và ảnh thật vào `anh`.

| Ca | Thao tác | Dự đoán | Kết quả và giải thích cần đối chiếu |
|---|---|---|---|
| PT1 | Bật LoseReply, gửi ca 13 rồi 16, khởi động lại backend, gửi 15 rồi 16 | POST không khóa trả 504 và có một task đã tạo. POST có khóa thử lại và chỉ tạo một task. | Mất phản hồi xảy ra sau khi xử lý. WebApi chỉ tự thử lại POST có khóa. Ghi mã và số task thực tế. |
| PT2 | `docker compose stop grading-worker`, gửi ba ca 4, rồi `docker compose start grading-worker` | Bài được xếp hàng và chấm khi worker trở lại. | Hàng đợi durable và thông điệp persistent giúp giữ job khi worker dừng. Ghi Ready, mã bài và thứ tự thực tế. |
| PT3 | `docker compose stop rabbitmq`, gửi ca 9 và 1, rồi `docker compose start rabbitmq` | Nộp bài có thể trả 503, health vẫn 200. Sau khi broker sẵn sàng có thể nộp bài mới. | Health chỉ kiểm tra tiến trình. Ghi trạng thái và mã bài thực tế. |
| PT4 | Tạm đổi RabbitMq__HostName của grading-worker thành localhost rồi `docker compose up -d` | Worker không kết nối được broker. | localhost trỏ vào chính container worker. Khôi phục rabbitmq và chạy lại. |

## Ba câu giải thích

1. Image chứa bản đóng gói để chạy. Container là một phiên chạy từ image. Dùng `docker images` và `docker compose ps` để bổ sung số liệu trên máy chạy.
2. Các container trong cùng mạng Compose gọi nhau bằng tên service. `localhost` trong worker chỉ đến worker. PT4 sẽ cho thấy lỗi kết nối khi dùng địa chỉ đó.
3. Khi phản hồi POST bị mất, máy khách không biết tác vụ đã tạo chưa. Khóa Idempotency-Key cho phép backend trả lại kết quả cũ. Ghi số task và mã thực tế của PT1 để đối chiếu.

## Ảnh và kiểm chứng

Hai solution đã build .NET 10 thành công. Docker chưa có trên máy soạn bài nên chưa xác nhận Compose hoặc các ca RabbitMQ. Xem `anh/README.md` để bổ sung ảnh chạy B1–B6 và PT1–PT4. Ảnh code được dựng từ tệp nguồn, không phải ảnh chạy Docker.
