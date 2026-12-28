# Bài 8 — Docker Compose

MSSV: **dtc245200351**. Bài làm theo quy cách Bài 7, gồm hai demo độc lập.

## OpsDemo — phân tích

OpsDemo dùng hai dịch vụ .NET: WebApi nhận request và BackendWorker xử lý công việc. Compose nối service bằng DNS `backendworker`, cấu hình qua biến `DEMO_`, kiểm tra sức khỏe qua `/health` và `/health/ready`, đồng thời giới hạn thời gian và retry khi BackendWorker tạm lỗi. Các POST có thể dùng `Idempotency-Key` để tránh tạo việc trùng khi mất phản hồi.

Mã nguồn và minh chứng theo từng bước nằm trong `OpsDemo/` và `anh/`.
