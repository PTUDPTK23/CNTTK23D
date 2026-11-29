# Phân tích và thiết kế
## Căn cứ
File đề tài 12: 6 API, bốn trạng thái, lưu lịch sử, phát sự kiện, thông báo, tra cứu. Bài thực hành 1-3 cung cấp cách tổ chức API/Client/SignalR; không phải bảng giao việc dự án từng tuần.
## Người dùng và dữ liệu
Người tạo lập tài liệu và gửi duyệt. Người duyệt được chỉ định phê duyệt hoặc từ chối. Hệ thống lưu id, tiêu đề, nội dung, loại, người tạo, người duyệt, hạn xử lý, trạng thái, thời điểm và lịch sử. Báo cáo cần nội dung ít nhất 20 ký tự; lý do từ chối ít nhất 10 ký tự; được gửi lại sau từ chối.
## Hợp đồng
POST /documents -> 201 + Location; GET /documents -> 200; GET /documents/{id} -> 200/404.
POST /documents/{id}/submit|approve|reject -> 200/400/403/404/409.
Input tạo mới không có Id/Status/History. Địa chỉ thao tác và actor nằm trong mỗi yêu cầu, không dựa phiên nhớ giữa hai request (stateless).
## Kiến trúc theo mốc
Tuần 1: Client -> HTTP -> API -> memory.
Tuần 2: Client -> HTTP -> API -> SQLite.
Tuần 3: Client -> API -> SQLite(documents + outbox) -> RabbitMQ -> Notification Service -> SQLite notifications -> SignalR -> Client.
API trả sau khi lưu dữ liệu; không chờ thông báo đến máy khách. EventId khác DocumentId: một tài liệu có nhiều sự kiện. Mất kết nối SignalR không mất trạng thái tài liệu trong SQLite.
## Câu hỏi tự kiểm
Vì sao 201 có Location? Vì sao 404 khác 409? Tại sao DTO riêng vẫn trao đổi được? Nếu broker ngừng, trạng thái có được lưu không? Vì sao outbox có thể giao trùng? Phân biệt trường actor demo với xác thực thật.
## Tham khảo kỹ thuật
- https://www.rabbitmq.com/tutorials/tutorial-two-dotnet
- https://www.rabbitmq.com/tutorials/tutorial-seven-dotnet
- https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/transactions
- https://learn.microsoft.com/en-us/aspnet/core/signalr/dotnet-client
