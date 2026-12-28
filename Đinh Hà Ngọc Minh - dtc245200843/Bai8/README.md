# Bài 8 – Vận hành hệ thống phân tán (Docker Compose)

- **Họ tên:** Đinh Hà Ngọc Minh
- **MSSV:** `dtc245200843`
- **Lớp:** CNTTK23D

## 1. Bảng ảnh các bước (B1–B6)

| Ảnh | Bước | Trạng thái |
| :--- | :--- | :--- |
| `anh/B1.png` | OpsDemo 2 tiến trình + ca 4 trả `200` | ![B1](anh/B1.png) |
| `anh/B2.png` | OpsDemo trong Compose + ca 3 `docker-compose` | ![B2](anh/B2.png) |
| `anh/B3.png` | Retry ca 6 + log `Thu lai lan 1, 2` | ![B3](anh/B3.png) |
| `anh/B4.png` | EduSubmit `docker compose ps` (4 container, 3 healthy) | ![B4](anh/B4.png) |
| `anh/B5.png` | Máy khách `compose run` + tab Connections RabbitMQ | ![B5](anh/B5.png) |
| `anh/B6.png` | `requests.http` ca 5: `200 Graded` | ![B6](anh/B6.png) |

## 2. Bảng phá thử bắt buộc (PT1–PT4)

| Ca | Thao tác | Dự đoán (viết TRƯỚC) | Kết quả thấy | Ảnh | Giải thích (vì sao) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **PT1** | OpsDemo `lose-reply`: POST không khóa (a) rồi có `Idempotency-Key` (b) | *(Điền trước khi chạy)* | *(Điền sau khi chạy)* | ![PT1a](anh/PT1a.png) ![PT1b](anh/PT1b.png) | *(Nhắc tới: bỏ sót khi gửi, thử lại POST, lũy đẳng, khóa cũ -> kết quả cũ)* |
| **PT2** | Dừng `grading-worker`, nộp 3 bài (`--no-deps`), rồi start lại | *(Điền trước khi chạy)* | *(Điền sau khi chạy)* | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) | *(Nhắc tới: hàng đợi durable, lỗi một phần, thứ tự)* |
| **PT3** | Dừng `rabbitmq`: ca 9 và ca 1; start lại, nộp bài mới | *(Điền trước khi chạy)* | *(Điền sau khi chạy)* | ![PT3a](anh/PT3a.png) ![PT3b](anh/PT3b.png) | *(Nhắc tới: phụ thuộc chung, `/health` nông, tự khôi phục kết nối)* |
| **PT4** | Đặt `RabbitMq__HostName: localhost` cho `grading-worker` | *(Điền trước khi chạy)* | *(Điền sau khi chạy)* | ![PT4](anh/PT4.png) | *(Nhắc tới: `localhost` trong container, tên service, `Exited`)* |

## 3. Ba câu giải thích

### Câu 1: Image và container khác nhau thế nào?
*(Dán kết quả thật của `docker images` và `docker compose ps` trên máy em để minh họa)*

### Câu 2: Vì sao trong `compose.yaml` phải viết `RabbitMq__HostName: rabbitmq` mà không phải `localhost`?
*(Giải thích và dẫn ảnh `anh/PT4.png` của em)*

### Câu 3: Ở PT1, một job thành hai task là dạng lỗi gì? `Idempotency-Key` sửa thế nào?
*(Nêu số task và mã job thật `843xx` trên máy em)*
