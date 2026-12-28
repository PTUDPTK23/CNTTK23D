# Bài 8 – Vận hành với Docker Compose

Tạ Tuấn Anh – dtc245200697 – CNTT K23D

## Phá thử

Cột dự đoán được ghi và commit trước khi chạy.

| Ca | Thao tác | Dự đoán | Kết quả | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1a | Backend làm xong nhưng mất phản hồi; POST không có khóa | WebApi tưởng lỗi nên gửi lại, Backend tạo 2 task cho cùng một job | | | |
| PT1b | Như trên, POST có `Idempotency-Key` | WebApi vẫn gửi lại nhưng Backend nhận ra khóa cũ, chỉ có 1 task | | | |
| PT2 | Dừng Grading.Worker, nộp 3 bài, bật lại | Vẫn nộp được (202), máy khách hết giờ; 3 job chờ trong hàng đợi, bật lại thì chấm đủ theo thứ tự | | | |
| PT3 | Dừng RabbitMQ, nộp bài, bật lại | Nộp bài lỗi 500, `/health` vẫn 200; bật lại thì các dịch vụ tự kết nối, còn bài nộp lúc tắt không được chấm | | | |
| PT4 | Đặt `RabbitMq__HostName: localhost` cho worker | Worker không kết nối được và thoát, các container khác vẫn chạy | | | |
