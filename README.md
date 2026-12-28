# Bài 8 – Đóng gói, vận hành cơ bản và điều phối bằng Docker Compose

- **Họ và tên:** Nguyễn Ngọc Ánh
- **MSSV:** DTC245200932
- **Lớp:** CNTT K23D

---

## 1. Danh mục ảnh minh chứng (`Bai8/anh/`)

| STT | Tên tệp ảnh | Nội dung minh chứng | Trạng thái |
|---|---|---|---|
| 1 | `anh/B1.png` | Build image `ops-webapi:1.0`, `ops-backend:1.0` và chạy thành công 2 container độc lập | Đã hoàn thành |
| 2 | `anh/B2.png` | Chạy `OpsDemo` bằng `docker compose up -d`, `docker compose ps` lên đủ 2 dịch vụ | Đã hoàn thành |
| 3 | `anh/B3.png` | Kiểm thử Timeout + Retry (`HttpClient` resilience): Backend lỗi 503 x 2 lần nhưng WebApi tự thử lại và trả `200 OK` | Đã hoàn thành |
| 4 | `anh/PT1a.png` | Phá thử PT1a: Gửi trùng request không có `Idempotency-Key` -> tạo 2 task trùng lặp | Đã hoàn thành |
| 5 | `anh/PT1b.png` | Phá thử PT1b: Gửi trùng request kèm `Idempotency-Key` -> chỉ tạo 1 task duy nhất, trả lại kết quả cũ | Đã hoàn thành |
| 6 | `anh/B4.png` | Chạy toàn bộ hệ thống `EduSubmitCompose` bằng Docker Compose (`rabbitmq`, `submission-api`, `notification-api` đạt `healthy`) | Đã hoàn thành |
| 7 | `anh/B5.png` | Chạy `realtime-client` trong container nhận điểm qua SignalR + kiểm tra kết nối trên RabbitMQ Management | Đã hoàn thành |
| 8 | `anh/B6.png` | Kiểm thử luồng nộp bài và tra cứu trạng thái `EduSubmitCompose` bằng `requests.http` | Đã hoàn thành |
| 9 | `anh/PT2.png` | Phá thử PT2: Scale `grading-worker=3`, gửi 6 bài nộp -> 3 worker chia đều việc (round-robin), không chấm trùng | Đã hoàn thành |
| 10 | `anh/PT3.png` | Phá thử PT3: Dừng `grading-worker`, gửi thêm bài vẫn nhận `202 Accepted`; bật lại worker tự động chấm hết bài chờ | Đã hoàn thành |
| 11 | `anh/PT4.png` | Phá thử PT4: Khởi động lại `rabbitmq` khi có bài chờ trong hàng đợi -> dữ liệu không mất nhờ `durable` + `Persistent` + volume | Đã hoàn thành |

---

## 2. Kết quả thực nghiệm & Giải thích các bài Phá thử (PT1 – PT4)

### Phá thử PT1 – Gửi trùng yêu cầu tạo job (Không có vs Có `Idempotency-Key`)
- **Dự đoán trước khi chạy:**
  - *PT1a (không có khóa):* Khi client gửi lại 2 lần cùng nội dung, hệ thống coi là 2 yêu cầu độc lập và tạo ra 2 task trùng lặp.
  - *PT1b (có `Idempotency-Key`):* Server nhận diện được khóa đã xử lý trước đó nên không tạo thêm task mới mà trả về ngay kết quả cũ.
- **Kết quả thực tế:**
  - *PT1a:* Backend tạo 2 bản ghi task khác nhau cho cùng 1 `jobId`.
  - *PT1b:* Log hiện `(TRUNG KHOA - tra lai ket qua cu)` và danh sách task chỉ tăng thêm đúng 1 bản ghi duy nhất.
- **Giải thích cơ chế:** Header `Idempotency-Key` giúp biến thao tác `POST` (vốn không lũy đẳng) thành thao tác an toàn khi thử lại (retry), tránh lỗi tạo trùng giao dịch/công việc trong hệ thống phân tán.

### Phá thử PT2 – Phóng to `grading-worker` thành 3 bản sao (`--scale grading-worker=3`)
- **Dự đoán trước khi chạy:** 3 container worker cùng lắng nghe chung hàng đợi `edusubmit.grading` sẽ chia nhau xử lý các bài nộp theo cơ chế điều phối vòng tròn (round-robin), mỗi bài chỉ được chấm 1 lần.
- **Kết quả thực tế:** Gửi 6 bài (`93203`–`93208`), `worker-1` chấm `93203, 93206`; `worker-2` chấm `93204, 93207`; `worker-3` chấm `93205, 93208`.
- **Giải thích cơ chế:** Mô hình **Competing Consumers** trên RabbitMQ phân phối mỗi tin nhắn trong một hàng đợi tới duy nhất một consumer rảnh, giúp tăng thông lượng xử lý song song mà không gây xung đột dữ liệu.

### Phá thử PT3 – Dừng `grading-worker` giữa chừng rồi khởi động lại
- **Dự đoán trước khi chạy:** `Submission.Api` vẫn tiếp nhận bài nộp bình thường vì chỉ giao tiếp qua RabbitMQ; các bài nộp sẽ nằm chờ an toàn trong hàng đợi cho đến khi worker bật lại.
- **Kết quả thực tế:** Khi `grading-worker` tắt, gửi bài `93209` và `93210` vẫn trả về `202 Accepted`. Ngay khi chạy `docker compose start grading-worker`, worker tự động nhận và chấm xong cả 2 bài.
- **Giải thích cơ chế:** Nhờ tách rời (decoupling) qua hàng đợi bất đồng bộ và cơ chế xác nhận thủ công (`BasicAck` sau khi chấm xong), hệ thống chịu lỗi tốt khi dịch vụ xử lý nền tạm ngừng hoạt động.

### Phá thử PT4 – Khởi động lại `rabbitmq` (`docker compose restart rabbitmq`)
- **Dự đoán trước khi chạy:** Các tin nhắn đang chờ trong hàng đợi không bị mất sau khi RabbitMQ khởi động lại, và các dịch vụ .NET vẫn tiếp tục hoạt động bình thường.
- **Kết quả thực tế:** Bài nộp `93211` gửi trước khi restart RabbitMQ vẫn được `grading-worker` lấy ra chấm thành công sau khi broker khởi động lại.
- **Giải thích cơ chế:** Tin nhắn được giữ nguyên nhờ sự kết hợp của 3 yếu tố: hàng đợi khai báo bền vững (`durable: true`), tin nhắn đánh dấu lưu đĩa (`Persistent = true`), và dữ liệu RabbitMQ được gắn ra ngoài container thông qua Docker Volume (`rabbitmq-data`).
