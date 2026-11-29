# Đề tài 12 - Tuần 3
Lê Nguyễn Ngọc Ánh | dtc245200405 | CNTT K23D

## Phạm vi
Thêm transactional outbox, RabbitMQ, Notification Service, hộp thông báo SQLite và SignalR.
Đây là tiến độ đề xuất, chưa có văn bản giao việc riêng theo tuần để đối chiếu. Cách viết theo bài học: Minimal API, DTO ở mỗi tiến trình, HttpClient kiểm tra status trước khi đọc body. Tên project dự án dùng Document.Api/Document.Client cho nghiệp vụ tài liệu; tên Submission.* thuộc bài thực hành EduSubmit, không có yêu cầu tên project dự án trong tài liệu được cung cấp.

## Chạy
Cần .NET 10 SDK. Mở terminal ngay trong Tuan3.
1. `dotnet build DocumentApproval.slnx`
2. `dotnet run --project src/Document.Api`
3. Terminal khác: `docker compose up -d` (cần Docker có sẵn; dùng broker riêng nếu không có Docker).
4. Terminal khác: `dotnet run --project src/Notification.Service`.
5. Chạy Client: `dotnet run --project src/Document.Client -- http://localhost:5220 http://localhost:5221`.

RabbitMQ demo dùng guest/guest và chỉ ánh xạ cổng loopback. Management: http://localhost:15672. Khi chạy nhiều bộ cùng máy, chỉ khởi động một broker; queue của mỗi người đã tách riêng. API và Notification.Service phải cùng cấu hình RabbitMq. Đổi broker bằng RabbitMq__Uri và RabbitMq__Queue.


API mặc định: http://localhost:5220. Client nhận địa chỉ qua tham số. Dừng bằng Ctrl+C. Không cần ảnh minh chứng để chạy gói này; nếu giảng viên yêu cầu bằng chứng khác thì bổ sung thật trước khi nộp.

## Nghiệp vụ
Báo cáo cần nội dung ít nhất 20 ký tự; lý do từ chối ít nhất 10 ký tự; được gửi lại sau từ chối.
Loại tài liệu: `BaoCao`, `KeHoach`. Người tạo và người duyệt khác nhau. Actor trong JSON chỉ để minh họa kiểm tra nghiệp vụ, có thể giả mạo; chưa phải đăng nhập hay phân quyền bảo mật.
Draft -> Submitted -> Approved hoặc Rejected. Rejected -> Submitted được phép để gửi lại báo cáo; lịch sử vẫn giữ.
Mỗi lần POST tạo tài liệu sinh GUID mới; không ghi cứng ID. POST chuyển trạng thái lặp trái phép trả 409.

## Kiểm thử
Mở requests.http bằng REST Client, chạy lần lượt. Có 200/201/400/403/404/409/405/415. Các ca do framework (JSON hỏng, sai route, sai method/content-type) có thể không trả ApiError. Lỗi nghiệp vụ do handler trả có Code/Message nhất quán.
Chạy tự động: `python tests/check_api.py http://localhost:5220` (Python 3, chỉ thư viện chuẩn). Xem docs/kiem-thu.md để phân biệt phần đã kiểm tra và chưa chạy.

## Dữ liệu và giới hạn
SQLite nằm tại src/Document.Api/data/documents.db theo content root. Đổi bằng biến DatabasePath. Lịch sử nằm trong JSON của aggregate DocumentDto; schema đơn giản cho bài thực hành. Chỉ hỗ trợ một instance Document.Api; khóa C# không phải khóa phân tán.
Outbox lưu cùng transaction với trạng thái, publisher confirm rồi đánh dấu sent; có thể giao lặp. Notification Store chống lưu trùng bằng EventId+Recipient; Client lọc push trùng bằng EventId. REST/hộp thông báo dùng để lấy lại dữ liệu sau mất kết nối. Không hứa exactly-once. Sự kiện JSON sai được nack không requeue, chưa có dead-letter queue.
Chưa hỗ trợ file upload, JWT, email thật hoặc triển khai production; đây không phải yêu cầu chi tiết được nêu trong đề tài đã cung cấp.

## Hồ sơ
docs/phan-tich.md: phân tích và thiết kế dự án; docs/kiem-thu.md: kết quả và phạm vi kiểm thử.
Nộp trong `Lê Nguyễn Ngọc Ánh - dtc245200405/DuAn/DT12_HeThongPheDuyetTaiLieuPhanTan/Tuan3/`.
README lớp ghi mẫu Tuần 1 `DuAn-Tuan1 - MSSV - Họ tên`; tuần 3 dự kiến `DuAn-Tuan3 - dtc245200405 - Lê Nguyễn Ngọc Ánh`, cần đối chiếu thông báo tuần tương ứng. Không kèm bin/obj/database runtime.
