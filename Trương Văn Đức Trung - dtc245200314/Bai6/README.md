# Bài 6 · RabbitMQ và Worker Service

Trương Văn Đức Trung · dtc245200314 · CNTT K23D

## Dự đoán trước khi chạy

| Ca | Thao tác | Dự đoán |
|---|---|---|
| PT1 | Thiếu answerText | Bản mô phỏng trả 202 và kẹt một Unacked. Bản sửa từ chối 400. |
| PT2 | Tắt RabbitMQ, gửi bài | Bản mô phỏng trả 500, bản sửa trả 503. |
| PT3 | Dừng worker đang xử lý | Một Unacked chuyển về Ready, worker mới nhận lại. |
| PT4 | Tắt worker và gửi ba bài | Ba bài Ready, mở lại worker thì Ready và Unacked về 0. |
| Demo | Gửi năm việc khi chưa mở bên nhận | Ready 5, Unacked 0. |
| Demo | Tên tam-thoi, rồi JSON hỏng | Việc tạm được giao lại, JSON hỏng bị loại. |
| Demo | Dừng broker rồi gửi | Bên gửi báo lỗi kết nối. |
| BT2 | Ba worker nhận mười bài | Một worker nhận bốn bài, hai worker còn lại mỗi bên ba bài nếu chạy gần đều. |
| BT4 | Hai loại worker dùng chung queue | Mỗi thông điệp chỉ tới một trong hai bên. |
