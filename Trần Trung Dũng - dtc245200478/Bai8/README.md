# Bài 8 · Vận hành hệ thống phân tán bằng Docker Compose

**Trần Trung Dũng · dtc245200478 · CNTT K23D**

## Dự đoán trước khi chạy

| Ca | Thao tác | Dự đoán |
|---|---|---|
| PT1 | Giả lập mất phản hồi khi tạo task, lần lượt bỏ và thêm khóa | Job đầu tạo hai task vì WebApi gửi lại. Job sau chỉ tạo một task vì hai lần gửi có cùng khóa. |
| PT2 | Dừng worker, gửi ba bài rồi khởi động lại | API vẫn trả 202, ba job chờ trong hàng đợi. Một worker sẽ chấm lần lượt sau khi khởi động. |
| PT3 | Dừng broker, thử nộp bài và kiểm tra sức khỏe | POST lỗi 500, health vẫn 200. Sau khi broker trở lại và consumer kết nối lại, bài mới nhận điểm. |
| PT4 | Đặt host của worker thành localhost | Worker thoát khi khởi động. Hai API và RabbitMQ vẫn chạy. |
