# Bài 5 – gRPC

## Minh chứng CalcGrpc
![Kết quả client](callc-client.png)

![Log server](calc-server.png)
## Phần 3 – EduSubmit gọi dịch vụ chấm qua gRPC

### Cách chạy

Mở PowerShell tại `Bai5/GrpcSubmissionSystem`:

- Terminal 1: `dotnet run --project src/Grading.GrpcService --urls http://localhost:5101`
- Terminal 2: `dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000`
- Terminal 3: chạy các ca trong `src/Submission.GrpcApi/requests.http` hoặc chạy `dotnet run --project src/Submission.GrpcClient -- http://localhost:5101`.

### Giải thích thiết kế

1. **Ranh giới:** Máy khách bên ngoài gửi JSON tới API REST ở cổng 5000. API gọi nội bộ tới dịch vụ chấm gRPC ở cổng 5101 và đợi kết quả để trả điểm.
2. **Thủ tục:** `GradeSubmission` nhận một bài và trả một kết quả chấm. BT1 `GetSubmissionHistory` nhận mã sinh viên và trả danh sách bài đã chấm.
3. **Thông điệp:** `GradeSubmissionRequest` gồm mã bài nộp, mã bài tập, mã sinh viên và câu trả lời. `GradeSubmissionReply` gồm mã bài nộp, điểm, nhận xét và tên dịch vụ chấm. Số thứ tự trường trong `.proto` là một phần của hợp đồng truyền dữ liệu.
4. **Lỗi và thời gian:** API đặt deadline 3 giây cho lời gọi gRPC. Khi dịch vụ chấm không hoạt động, API trả HTTP 503. Thiếu `answerText` được kiểm tra và trả 400.
5. **Kết nối:** API dùng `GrpcChannel` tới địa chỉ `GradingUrl` trong `appsettings.json`. Server dùng `GrpcServices="Server"` để sinh lớp cơ sở; API và client dùng `GrpcServices="Client"` để sinh lớp gọi dịch vụ. Cả ba đọc chung một tệp `grading.proto`.

### Kết quả đo kích thước

| Nội dung | JSON | Protobuf + khung gRPC |
| --- | ---: | ---: |
| Yêu cầu | 134 B | 79 B |
| Phản hồi | 127 B | 84 B |
| Tổng | 261 B | 163 B |

Với dữ liệu đã thử, Protobuf dùng ít byte hơn vì không lặp lại tên trường như JSON. Đây là số byte của nội dung đo trong client, chưa phải toàn bộ dữ liệu truyền trên mạng.

### Kiểm tra REST

| Ca | Kết quả |
| --- | --- |
| GET `/` | 200 |
| Nộp bài hợp lệ | 200, 8 điểm |
| Câu trả lời `"ok"` | 200, 3 điểm |
| Thiếu `answerText` | 400 |
| JSON hỏng | 400 |
| Thiếu `Content-Type` | 415 |
| GET `/api/submissions` | 405 |
| Tắt dịch vụ chấm rồi nộp bài | 503 |

### Phá thử

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
| --- | --- | --- | --- |
| Tắt server chấm rồi gửi POST | 503 | 503 | API nhận lỗi kết nối gRPC và trả lỗi dịch vụ không sẵn sàng. |
| POST thiếu `answerText` | 400 | 400 | API kiểm tra dữ liệu trước khi tạo yêu cầu gRPC. |
| POST JSON hỏng | 400 | 400 | API không đọc được nội dung JSON. |
| POST thiếu `Content-Type` | 415 | 415 | API yêu cầu kiểu nội dung JSON. |
| GET vào đường dẫn chỉ hỗ trợ POST | 405 | 405 | Đường dẫn tồn tại nhưng không hỗ trợ phương thức GET. |

### BT1 – Lịch sử bài nộp

`GetSubmissionHistory("SV001")` trả bài 1001 được 8 điểm. Gọi với `student_id` rỗng nhận lỗi gRPC `InvalidArgument`. Lịch sử hiện được lưu trong bộ nhớ và sẽ mất khi khởi động lại server.
### Ảnh minh chứng phần 3

![Server gRPC chấm bài](grading-server.png)

![API REST trả điểm](submission-rest.png)

![So sánh JSON và Protobuf](grpc-size.png)

![BT1 lịch sử bài nộp](history.png)

![API trả 503 khi dịch vụ chấm tắt](error-503.png)