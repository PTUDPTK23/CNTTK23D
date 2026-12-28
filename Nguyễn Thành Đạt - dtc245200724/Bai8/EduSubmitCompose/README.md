# EduSubmitCompose — phần EduSubmit của Bài 8

Source được lấy từ bài Bài 7 của `dtc245200724`. Nghiệp vụ nộp bài, grading, event và SignalR được giữ lại; cấu hình đã đổi để RabbitMQ nằm trong mạng Compose, hai API có `/health` và các image được build nhiều giai đoạn.

## Chạy hệ thống

Yêu cầu Docker Desktop đang chạy. Tại thư mục này:

```powershell
docker compose --profile client build
docker compose up -d
docker compose ps
```

Chờ RabbitMQ báo healthy rồi các dịch vụ .NET sẽ khởi động. Các URL trên máy:

- Submission.Api: `http://localhost:5200`
- Notification.Api: `http://localhost:5300`
- RabbitMQ Management: `http://localhost:15672` (guest/guest)
- Grading.Worker runs in the background. Optional `analytics` profile starts the Bài 7 Analytics.Worker.

Chạy các request trong `requests.http` bằng REST Client của VS Code. Job đầu tiên dùng mã `72401`. Notification.Api nhận sự kiện grading độc lập với Submission.Api.

Chạy thử máy khách trong container:

```powershell
docker compose --profile client run --rm realtime-client
```

Dừng dịch vụ:

```powershell
docker compose down
```

## Cấu hình

`.env` đặt `MSSV=dtc245200724`; Compose truyền giá trị đó vào `BAI7_MSSV`. Trong mạng Compose, ứng dụng kết nối RabbitMQ bằng hostname service `rabbitmq` và cổng nội bộ `5672`. `localhost` trong một container chỉ chính container đó.

Health check API kiểm tra tiến trình HTTP. Readiness của dịch vụ được kiểm tra riêng bằng RabbitMQ health check và thứ tự `depends_on: condition: service_healthy`.

## Bốn ca kiểm tra lỗi

Các ca đã chạy thực tế; kết quả quan sát và ảnh được lưu trong bảng này và thư mục `../anh/`.

| Ca | Dự đoán trước khi chạy | Kết quả quan sát |
|---|---|---|
| PT1a — Backend lưu task nhưng làm mất phản hồi, POST không có key | WebApi trả lỗi; Backend vẫn có task thứ nhất. | POST trả 500; danh sách backend vẫn có task đã lưu. |
| PT1b — Cùng lỗi nhưng POST có `Idempotency-Key` | WebApi retry; Backend trả task cũ với `Replay=true`, số task không tăng thêm. | Log backend ghi `replay=True`; số task trước/sau cùng bằng 3. |
| PT2 — Dừng Grading.Worker | Submission.Api vẫn nhận bài; hàng đợi `edusubmit.grading.jobs` tăng. Bật worker lại thì hàng đợi được xử lý. | Queue có 1 message Ready khi worker dừng; sau khi bật lại, worker xử lý các submission đang chờ. |
| PT3 — Dừng RabbitMQ | Health API vẫn trả lời; nộp bài lỗi khi broker tắt. Sau khi bật RabbitMQ và chờ hồi phục, nộp bài mới được chấm. | `/health` vẫn healthy, POST trả 503; sau khi bật broker và đợi 30 giây, submission 72406 được chấm Graded. |
| PT4 — Đặt `RabbitMQ__HostName=localhost` cho Grading.Worker | Worker trong container không kết nối được broker; đổi lại thành `rabbitmq` rồi `compose up` thì worker chạy. | Log ghi `BrokerUnreachableException`; đã khôi phục `rabbitmq` và worker đang lắng nghe queue. |

Thao tác theo hướng dẫn: PT1 dùng các request 12–16; PT2 dừng worker, chạy `docker compose run --rm --no-deps realtime-client`, gửi request 4 hai lần, xem tab Queues rồi bật worker; PT3 dừng RabbitMQ, gửi request 9 và 1, xem trạng thái, bật lại và chờ 25–30 giây; PT4 sửa tạm hostname của worker rồi khôi phục `rabbitmq` ngay sau khi chụp ảnh.

PT3 thêm request 6 với mã submission trả về ở request 9 để xem trạng thái `Failed`. Khi RabbitMQ hoạt động lại, bài mới phải được chấm bình thường.

## Phần cộng điểm tùy chọn

- Grading.Worker thử kết nối RabbitMQ tối đa 5 lần, chờ tăng dần 1, 2, 4, 8 giây và thêm jitter; sau đó thoát để Compose `restart: on-failure` thử khởi động lại.
- Submission.Api ghi trạng thái `Failed` và trả HTTP 503 kèm lý do nếu không xác nhận được publish.
- Chạy Analytics.Worker của Bài 7 bằng `docker compose --profile analytics up -d --build analytics-worker`.

## Ảnh và kết quả

Ghi kết quả thật và lưu ảnh vào `../anh/` sau khi chạy Docker: trạng thái 4 container, kết quả request nộp bài/nhận điểm và thử dừng RabbitMQ. Không lưu `bin/`, `obj/` hoặc `.vs/`.


