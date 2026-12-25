# BÀI 7 – RABBITMQ
- **Sinh viên:** Hà Yến Giang
- **MSSV:** DTC245200643

## 1. Minh chứng
## B1. Khởi chạy RabbitMQ
![RabbitMQ Overview](anh/RabbitMQ Overview.png)

## Phần 2 – PubSubDemo: một bên phát, nhiều bên nhận
### B1. Tạo solution PubSubDemo
![P1-1 Build solution](anh/P1-1.png)
![P1-2: Kiểm tra solution](anh/P1-2.png)

### B2. Hợp đồng sự kiện và MSSV
![P2-1 - Cấu trúc EventContracts](anh/P2-1-cau-truc-EventContracts.png)
![P2-2 - Publisher tham chiếu EventContracts](anh/P2-2-publisher-tham-chieu-EventContracts.png)
![P2-3 - Kết quả chạy thử hợp đồng](anh/P2-3-ket-qua.png)

### B3. Publisher kết nối RabbitMQ và khai báo Exchange
![P3-1 - Publisher khai báo exchange demo.events](anh/P3-1-publisher-khai-bao-exchange.png)
![P3-2 - Exchange demo.events kiểu topic và durable](anh/P3-2-exchange-demo-events.png)
![P3-3 - Connection Publisher hiển thị MSSV](anh/P3-3-connection-publisher.png)
![P3-4 - RabbitMQ từ chối khai báo exchange sai loại fanout](anh/P3-4-loi-exchange-fanout.png)
![P3-5 - Publisher không kết nối được khi RabbitMQ dừng](anh/P3-5-loi-rabbitmq-khong-ket-noi.png)

### B4. Publisher phát 5 sự kiện
![P4-1 - Publisher phát thành công 5 sự kiện](anh/P4-1-publisher-phat-5-su-kien.png)
![P4-2 - RabbitMQ không có hàng đợi nào khi chưa có subscriber](anh/P4-2-khong-co-queue.png)
- P4-3. Hỏi: 5 sự kiện vừa phát đi đâu?
Mất hẳn.
Giải thích: Exchange `demo.events` không lưu trữ sự kiện mà chỉ có nhiệm vụ định tuyến thông điệp đến các Queue thông qua Binding. Tại thời điểm Publisher phát 5 sự kiện, chưa có Queue và Binding nào được tạo nên không có nơi nhận và lưu trữ các sự kiện này. Vì vậy, cả 5 sự kiện đều bị mất và không thể nhận lại sau đó.

### B5. Subscriber tạo hàng đợi và Binding
![P5-1 - Hai Subscriber tạo hai hàng đợi riêng](anh/P5-1-hai-subscriber-tao-queue.png)
![P5-2 - Exchange demo.events có hai Binding](anh/P5-2-exchange-co-hai-binding.png)
![P5-3 - Kiểm tra số tin trong hai Queue](anh/P5-3-kiem-tra-so-tin-trong-queue.png)
![P5-4 - Hai Queue tự động xóa sau khi Subscriber thoát](anh/P5-4-queue-tu-dong-xoa.png)

### B6. Subscriber nhận tin và ACK
![P6-1 - Publisher phát 5 sự kiện và 3 Subscriber nhận tin](anh/P6-1-publisher-phat-5-su-kien-3-subscriber-nhan-tin.png)
![P6-2 - Exchange demo.events có 3 Binding](anh/P6-2-exchange-demo-events-co-3-binding.png)

### B7. Chống xử lý trùng và các chế độ phát
![P7-1 - Subscriber bỏ qua sự kiện trùng EventId](anh/P7-1-subscriber-bo-qua-su-kien-trung-eventid.png)
![P7-2 - Subscriber nhận sự kiện phiên bản 2.0 có Priority](anh/P7-2-subscriber-nhan-su-kien-v2.png)
![P7-3 - Kiểm tra hàng đợi độc quyền Exclusive](anh/P7-3-kiem-tra-hang-doi-exclusive.png)
