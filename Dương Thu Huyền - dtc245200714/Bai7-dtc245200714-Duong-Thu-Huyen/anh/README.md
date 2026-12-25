# Ảnh minh chứng

Các tệp `code-*.png` là ảnh trình bày từ mã nguồn hiện tại. Chúng giúp đối chiếu từng bước code.

Để có ảnh chạy thật theo tiêu chí bài giảng, mở Docker và chạy theo README rồi lưu thêm các ảnh sau

- B1.png – lệnh bật RabbitMQ và trang Overview có rmq-dtc245200714.
- B2.png – bốn terminal publisher, order.*, user.* và # với số dòng 3/2/5.
- B3.png – tab Exchanges → demo.events → Bindings khi ba subscriber đang chạy.
- B4.png – API, Notification API, worker và client nhận SignalR cùng mã bài.
- B5.png – tab Connections có tên worker và Notification API mang MSSV.
- B6.png – requests.http và phản hồi ca 5 có trạng thái Graded.
- PT1.png – kết quả order.*, order.# và # khi phát order.created.v2.
- PT2a.png và PT2b.png – queue thông báo chờ 2 rồi worker thông báo nhận lại.
- PT3.png – routing key sai, log worker và client hết thời gian chờ.
- PT4a.png và PT4b.png – phát trùng với và không với bước kiểm tra EventId.
- B7.png – Analytics nhận submission.received và submission.graded.

Chỉ dùng ảnh chụp phiên chạy thực tế cho các tên B và PT.

