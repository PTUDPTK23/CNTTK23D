# Ảnh minh chứng

- `01-api-health.jpg`: API phản hồi trạng thái `running`.
- `02-validation.jpg`: hai request sai dữ liệu đều trả HTTP 400.
- `build.txt`, `api-validation.txt`: log build và các kết quả kiểm tra API.

Docker/RabbitMQ không có sẵn trên máy tại thời điểm thực hiện, nên chưa có ảnh broker, Ready/Unacked hay log nhiều worker. Chạy `docker compose up --build` theo README để thực hiện các bước tích hợp.
