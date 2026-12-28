# Bài 5 – Giao tiếp giữa các dịch vụ với gRPC
## Chạy trên Windows (.NET 10 SDK)
Mở thư mục Bai5 trong VS Code. Cần Internet để restore NuGet. Phiên bản gói lấy theo trang 27 của bài giảng.
```powershell
dotnet build CalcGrpc/CalcGrpc.slnx
dotnet build GrpcSubmissionSystem/GrpcSubmissionSystem.slnx
```
Mỗi lệnh run dưới đây mở một terminal riêng, từ thư mục Bai5:
```powershell
dotnet run --project CalcGrpc/src/CalcGrpcService
dotnet run --project CalcGrpc/src/CalcGrpcClient
dotnet run --project GrpcSubmissionSystem/src/Grading.GrpcService
dotnet run --project GrpcSubmissionSystem/src/Submission.GrpcApi
dotnet run --project GrpcSubmissionSystem/src/Submission.GrpcClient
```
Dùng REST Client mở requests.http, chạy lần lượt; ca 6 phải tắt Grading trước rồi bật lại. BT2: chạy client với `-- watch SV001`, gửi POST từ requests.http và thử thay SV002 để kiểm tra lọc. BT3: chạy client với `-- bench`. BT4: hợp đồng ở BT4/notification.proto, Send unary cần ID xác nhận; Watch streaming nhận nhiều thông báo sau một lần đăng ký. Enum 0 biểu thị chưa đặt.
## Năm câu hỏi thiết kế
1. Ranh giới: trình duyệt gọi REST JSON cổng 5000; API gọi dịch vụ nội bộ gRPC cổng 5101; phải chờ điểm.
2. Thủ tục: GradeSubmission và GetSubmissionHistory unary; WatchSubmissions server streaming. CalcGrpc có bốn phép unary và bảng cửu chương streaming.
3. Thông điệp: grading.proto dùng int32/string, số trường cố định; lịch sử repeated GradeRecord. Không đổi số trường đã phát hành.
4. Lỗi: chia 0 hoặc student_id rỗng trả InvalidArgument; deadline 3 giây cho API; truyền CancellationToken; RpcException nội bộ trả 503. Thiếu answerText trả 400 thay vì 500 như lỗi mẫu trang 59.
5. Kết nối: một GrpcChannel dùng chung qua DI; một proto đặt ở server, client tham chiếu tương đối. Server sinh Base để override; Client sinh stub để gọi. HTTP/2 không TLS chỉ dùng local lab.
## So sánh số đo
| Chỉ số | JSON | Protobuf có khung | Nguồn |
|---|---:|---:|---|
| Một request | 134 B | 79 B | Bài giảng trang 58 |
| Một reply | 127 B | 84 B | Bài giảng trang 58 |
| 100 lần, socket | 53584 B | 43500 B | Bài giảng trang 58,62 |

Protobuf không gửi tên trường; 79/134 khoảng 59%, giảm 41%. Header và framing làm tỷ lệ socket khoảng 81%. Không kết luận gRPC luôn nhanh hơn. Client in số đo payload thực tế khi chạy; BT3 hiện đo payload và thời gian, chưa đếm byte socket/header. Số trong bảng là số liệu tham khảo từ giảng viên, không phải kết quả chạy của mã nguồn này.
## Phá thử
| Thao tác | Dự đoán | Kết quả thực tế của bài này | Giải thích |
|---|---|---|---|
| Tắt Grading | 503 | Chưa chạy | Unavailable |
| Đổi GradingUrl sang 5999 | 503 | Chưa chạy | Sai cổng |
| Đổi a=2, b=1 trong bản proto riêng của client | Subtract(10,3)=-7 | Chưa chạy | Field number là định danh trên dây |
| Đổi listener 5101 sang Http1 | 503 | Chưa chạy | gRPC cần HTTP/2 |
| Thiếu answerText | 400 | Chưa chạy | Kiểm tra null trước khi tạo protobuf |
| JSON hỏng | 400 | Chưa chạy | ASP.NET không đọc được JSON |

BT2: lỗi có thể xuất hiện giữa vòng ReadAllAsync; đặt breakpoint ở vòng đọc/ghi, kiểm tra token và unsubscribe. Lịch sử lưu RAM, mất khi khởi động lại; ID tăng trong tiến trình API.
## Nộp bài
Chỉ đưa thư mục Bai5 vào thư mục cá nhân trong repo lớp. PR `Bai5 - MSSV - Họ tên`. Cần tối thiểu 8 commit theo bước thực hiện; không commit bin/obj. Chưa tạo PR, chưa có lịch sử commit; cần thực hiện trên repo thật. Điền kết quả phá thử sau khi chạy. Môi trường tạo file không có SDK .NET nên chưa xác nhận build/run. File KiemThu/KichBanTest.cs là kiểm tra REST tự viết, không phải công cụ chấm gốc của giảng viên (PDF không cung cấp mã nguồn công cụ đó).
