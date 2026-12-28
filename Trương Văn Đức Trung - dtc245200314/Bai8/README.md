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

## Kết quả chạy thực tế

Hai solution biên dịch thành công với 0 lỗi và 0 cảnh báo. `docker compose config --quiet` trả mã 0 ở cả hai thư mục. Lệnh `docker compose up -d --build` ở cả hai thư mục trả mã 1 do không kết nối được Linux Engine. Docker Desktop khi mở báo thiếu khóa cài đặt. Vì vậy các kết quả dưới đây được đo bằng .NET và RabbitMQ chạy trực tiếp trên Windows. Chưa xác nhận được việc tạo container, image và mạng Compose.

- [OpsDemo – các ca HTTP](ket-qua-native/OpsDemo.txt) và [log retry](ket-qua-native/Retry.txt). Ca 6 trả 200 sau 3194 ms khi hai lần đầu trả 503. Ca 8 trả 200 sau 2993 ms khi một lần gọi bị chậm. Ca 10 trả 503 khi lỗi kéo dài.
- [EduSubmit – các ca HTTP](ket-qua-native/EduSubmit.txt). Bài 31407 được chấm 8 điểm, Notification.Api trả `Graded` còn Submission.Api giữ `Processing` theo thiết kế Bài 7. Ca không tồn tại trả 404 và JSON hỏng trả 400.
- [Phá thử và log](ket-qua-native/PhatThu.txt). Máy khách nhận điểm 8 qua SignalR cho bài 31401. Analytics.Worker cũng nhận sự kiện chấm bài 31408 khi chạy trực tiếp.

### Đối chiếu dự đoán

| Ca | Kết quả và giải thích |
| --- | --- |
| PT1a | Job 31401 tạo task 1 và 2. Backend trả 500 sau khi lưu task 1, WebApi thử lại POST rồi nhận 201. Đây là lỗi mất phản hồi sau khi xử lý. |
| PT1b | Job 31402 chỉ có task 3. Lần thử lại dùng cùng khóa `dtc245200314-bai-01`, nhận 200 với `replay=true`. Kết quả phù hợp dự đoán. |
| PT2a/b | Khi worker dừng, hàng `edusubmit.grading.jobs` có Ready 3 và Consumers 0. Máy khách hết thời gian chờ. Sau khi bật lại, log ghi lần lượt 31402, 31403 và 31404, mỗi bài 8 điểm. Hàng bền giữ các job trong khi worker ngừng. |
| PT3a/b | Khi broker dừng, POST trả 503. Cả hai đường `/health` vẫn trả 200 vì chỉ kiểm tra tiến trình API. Sau khi bật broker, bài 31406 nhận 8 điểm qua SignalR. Các thành phần còn chạy có trạng thái riêng và cùng phụ thuộc vào broker. |
| PT4 | Chưa chạy được thí nghiệm trong container vì Docker Engine không hoạt động. Trong Compose, `localhost` trỏ tới chính worker. Giá trị `rabbitmq` dùng tên dịch vụ trong mạng Compose. Cần kiểm tra bằng `docker compose ps -a` và log khi Engine hoạt động. |

## Ba câu giải thích

1. Image là gói dùng để tạo container. Container là một lần chạy image với tiến trình và trạng thái riêng. Trên máy này `docker images` và `docker compose ps` chưa lấy được dữ liệu vì Engine chưa chạy. Hai lần `docker compose config --quiet` đã thành công.
2. `localhost` trong container worker chỉ chính worker. Tên `rabbitmq` được Compose phân giải tới dịch vụ RabbitMQ. Trong lần chạy trực tiếp, cả worker và broker ở cùng máy nên `localhost` hoạt động. PT4 trong Compose còn cần kiểm tra khi Engine hoạt động.
3. PT1a là lỗi mất phản hồi sau khi đã xử lý. Job 31401 tạo hai task, số 1 và 2. Với cùng khóa ở PT1b, job 31402 chỉ tạo task 3 và trả lại kết quả đã lưu khi thử lại.

## Ảnh và giới hạn

Chưa có ảnh B1–B6 và PT1a–PT4. Hộp thoại Windows che bảng theo dõi lúc chụp, còn Docker Engine chưa khởi động được. Các kết quả chạy trực tiếp được lưu ở thư mục `ket-qua-native`. Khi Docker hoạt động, chạy theo hướng dẫn và lưu ảnh thật vào [anh](anh/).
