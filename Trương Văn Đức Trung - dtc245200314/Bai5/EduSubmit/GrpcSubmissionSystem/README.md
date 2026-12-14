# EduSubmit gRPC

## Kiến trúc và 5 câu hỏi thiết kế

1. **Ranh giới:** trình duyệt/REST Client gọi `Submission.GrpcApi` bằng JSON ở cổng 5000; API gọi `Grading.GrpcService` nội bộ bằng HTTP/2 + Protobuf ở cổng 5101. Cần trả điểm ngay nên dùng RPC đồng bộ unary.
2. **Thủ tục:** `GradeSubmission` chấm một bài và `GetSubmissionHistory` (BT1) lấy lịch sử. Cả hai là unary vì mỗi yêu cầu cần đúng một kết quả.
3. **Thông điệp:** request chấm dùng `submission_id=1`, `assignment_id=2`, `student_id=3`, `answer_text=4`; reply dùng `submission_id=1`, `score=2`, `feedback=3`, `grader=4`. BT1 giữ nguyên số trường theo đề.
4. **Lỗi/thời gian:** API đặt deadline 3 giây, truyền `RequestAborted`; dữ liệu REST thiếu/sai trả 400, service unavailable hoặc deadline hết hạn trả 503. gRPC validation trả `InvalidArgument`.
5. **Kết nối:** `GradingUrl` cấu hình trong `appsettings.json`; hợp đồng duy nhất nằm tại `Grading.GrpcService/Protos/grading.proto`. Grading dùng `GrpcServices="Server"`; REST API và console client dùng `GrpcServices="Client"`.

## Chạy

Terminal 1:

```powershell
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101
```

Terminal 2:

```powershell
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000
```

Terminal 3 để gọi gRPC trực tiếp:

```powershell
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101
```

`POST /api/submissions` nhận JSON, chuyển sang `GradeSubmissionRequest`, gọi gRPC với deadline 3 giây và trả JSON. `GET /api/submissions/{studentId}/history` gọi BT1. Điểm giả lập theo độ dài sau `Trim`: dưới 12 ký tự = 3; từ 12 = 6; từ 40 = 8; từ 80 = 10. Dữ liệu lưu trong bộ nhớ của grading service.

## JSON và Protobuf

| Cùng request mẫu (60 ký tự) | Kích thước | Ghi chú |
|---|---:|---|
| JSON | 134 byte | Gồm tên trường và dấu câu |
| Protobuf + khung gRPC | 79 byte | `CalculateSize()` + 5 byte khung; bằng khoảng 59% JSON |

Đây là kích thước payload của một request mẫu, không gồm HTTP/2 headers. Protobuf nhỏ hơn vì gửi số thứ tự trường thay cho tên trường; không suy ra rằng gRPC luôn nhanh hơn ở mọi mạng.

## Kết quả phá thử

| Thao tác | Dự đoán trước | Kết quả chạy thật | Giải thích |
|---|---|---|---|
| Thiếu `answerText` | 400 | 400 | API kiểm tra trước khi gọi service |
| JSON hỏng | 400 | 400 | Bộ đọc JSON từ chối body không hợp lệ |
| Sai/thiếu `Content-Type` | 415 | 415 | Minimal API yêu cầu JSON cho body |
| Dừng Grading rồi gửi POST | 503 | 503 `gRPC Unavailable` | API biên chuyển lỗi nội bộ thành 503 |

## Kiểm tra

Từ thư mục `Bai5/KiemThu`, chạy `dotnet run .\KichBanTest.cs` khi hai service đang bật. Kết quả đã chạy: 24/24 đạt. Client trực tiếp in score 8, grader `Grading.GrpcService`, history và số byte tại [`edusubmit-grpc-client.txt`](../../docs/evidence/edusubmit-grpc-client.txt); bộ kiểm tra tại [`kichbantest.txt`](../../docs/evidence/kichbantest.txt); thử nghiệm service tắt tại [`grading-offline-503.txt`](../../docs/evidence/grading-offline-503.txt).
