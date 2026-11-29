# Kết quả kiểm tra kỹ thuật
Đây là kết quả chạy trong môi trường soạn gói; không phải nhật ký người học tự thực hành.

- Solution: build thành công.
- Kiểm tra API tự động: 24 ca đạt.
- Khởi động lại: HTTP mong đợi/thực tế 200/200.
- Client REST: Client SignalR đã biên dịch; chưa kiểm chứng nhận push qua broker thật.
- Kiểm tra cảnh báo khôi phục gói: không có cảnh báo NU1900 trong log build.
- Notification Service: health và bắt tay SignalR đạt.
- Khi broker không chạy: API vẫn lưu trạng thái và giữ sự kiện trong outbox; đã kiểm tra database thực tế.
- Chưa chạy kiểm thử đầu-cuối RabbitMQ -> Notification Service -> push SignalR do môi trường không có broker/Docker. Không coi mục này là đã đạt.
- Sau khi có broker, chạy `python tests/check_messaging.py <api-url> <notification-url>` để kiểm tra giao sự kiện tới hai người liên quan. Chạy Client để quan sát push SignalR.

Không kèm ảnh hoặc file database chạy thử. Mã kiểm tra ở tests/check_api.py có thể chạy lại độc lập khi API hoạt động.
