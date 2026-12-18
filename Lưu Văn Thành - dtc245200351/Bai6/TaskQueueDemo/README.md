# TaskQueueDemo (Bài 6)

- Sinh viên: Lưu Văn Thành - dtc245200351
- Thành phần: `MessageSender`, `Messaging.Contracts`, `TaskProcessor`
- Minh chứng: `anh/b0_docker.png` – `anh/b7.png` (không kèm `bin/`, `obj/`)

## Phá thử

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
| :--- | :--- | :--- | :--- |
| Đặt `autoAck: true`, tắt worker khi đang xử lý | Tin đang xử lý bị mất khi worker tắt | Thông điệp MẤT (3 → 2) | Broker xóa ngay khi giao |
| Quên gọi `BasicAckAsync` | Tin kẹt ở `unacked`, tắt worker sẽ trả lại hàng đợi | Unacked tăng mãi; tắt worker → về Ready | Broker chờ xác nhận |
| Bên nhận gõ sai tên hàng đợi | Không báo lỗi ngay, tạo queue khác nên không nhận được tin | Không lỗi; worker chờ mãi; 2 hàng đợi | Khai báo = tạo mới |
| Khai báo lại `durable: false` | Broker báo lỗi xung đột cấu hình queue | 406 PRECONDITION_FAILED | Cùng tên phải cùng tham số |
| `docker restart` broker | Tin persistent còn, tin không persistent mất | Persistent còn; không Persistent mất | Chỉ thông điệp bền ghi đĩa |
| Tắt RabbitMQ rồi chạy `MessageSender` | Gửi thất bại do không kết nối được broker | BrokerUnreachableException | Không có broker thì không gửi được |
