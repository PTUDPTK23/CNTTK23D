# Bài 5 – EduSubmit gRPC

**Nguyễn Việt Đô – DTC245200604** · .NET 10

## Cách chạy

Từ thư mục `GrpcSubmissionSystem`:

```powershell
dotnet build GrpcSubmissionSystem.slnx
# Terminal 1: dịch vụ chấm, HTTP/2 cổng 5101
dotnet run --project src/Grading.GrpcService
# Terminal 2: API nộp bài, REST cổng 5000
dotnet run --project src/Submission.GrpcApi
# Terminal 3: gọi gRPC trực tiếp, đo kích thước và đọc lịch sử
dotnet run --project src/Submission.GrpcClient
```

Chạy năm ca đầu trong [`requests.http`](../requests.http) khi cả hai dịch vụ đang chạy. Với ca 6, dừng terminal 1 nhưng giữ API ở terminal 2. Nếu muốn xem lịch sử chứa các bài nộp qua REST, chạy ca nộp bài trước khi chạy console.

## Thiết kế: năm câu hỏi

1. **Ai gọi ai?** Máy khách nộp bài bằng REST/JSON tới `Submission.GrpcApi`. API nội bộ mới gọi `Grading.GrpcService` bằng gRPC; máy khách ngoài không cần biết dịch vụ chấm đặt ở đâu.
2. **Gọi thủ tục nào?** `GradeSubmission` là unary vì gửi một bài, chờ một kết quả. `GetSubmissionHistory` cũng là unary: gửi mã sinh viên, nhận một danh sách kết quả.
3. **Gửi và nhận dữ liệu gì?** Yêu cầu chấm mang `submission_id = 1`, `assignment_id = 2`, `student_id = 3`, `answer_text = 4`. Phản hồi có `submission_id = 1`, `score = 2`, `feedback = 3`, `grader = 4`. BT1 dùng `HistoryReply.records = 2` để chứa nhiều `GradeRecord`.
4. **Lỗi, hạn chót và hủy thế nào?** Dữ liệu REST thiếu trường được trả `400` trước khi gọi gRPC. Hạn chót nội bộ là 3 giây; API truyền token hủy của yêu cầu HTTP xuống. Dịch vụ chấm không kết nối được hoặc quá hạn thì API trả `503`.
5. **Hai bên dùng chung hợp đồng thế nào?** Chỉ có một [`grading.proto`](src/Grading.GrpcService/Protos/grading.proto). Dịch vụ chấm đặt `GrpcServices="Server"` để sinh lớp cơ sở; API và console dùng `GrpcServices="Client"` để sinh stub gọi. API đọc `GradingUrl` từ cấu hình và tái sử dụng một `GrpcChannel`.

## Nhật ký thực hành

| Bước | Việc thực hiện | Kết quả kiểm tra |
|---:|---|---|
| E1 | Tạo solution với hai ứng dụng web và một console. | Cả ba project build, 0 cảnh báo, 0 lỗi. |
| E2 | Viết `grading.proto`, khai báo sinh mã Server/Client. | Cùng một hợp đồng được dùng cho cả ba project. |
| E3 | Viết dịch vụ chấm theo độ dài `answerText` sau `Trim()`. | Cổng 5101 chỉ nhận HTTP/2; gọi gRPC nhận đúng điểm theo ngưỡng. |
| E4 | Đăng ký kênh và gRPC client vào DI. | `GET /` ở cổng 5000 trả `200`. |
| E5 | Thêm `POST /api/submissions` và ánh xạ JSON ↔ Protobuf. | Bài hợp lệ trả `200`, bài thiếu nội dung trả `400`. |
| E6 | Chạy hai dịch vụ và gửi yêu cầu REST. | API trả bài `1001`, điểm `8`; máy chủ chấm ghi log đúng mã bài. |
| E7 | Chạy console gọi gRPC: chấm, đo, đọc lịch sử. | Yêu cầu mẫu: JSON 134 B, gRPC 79 B kể cả khung. |
| E8 | Phá thử và thêm BT1. | Dừng dịch vụ chấm: REST `503`. Lịch sử lọc theo sinh viên, bỏ trống mã nhận `InvalidArgument`. |

## Kết quả chạy

`POST /api/submissions` với dữ liệu ca 2 trả `200`:

```json
{"submissionId":1001,"score":8,"feedback":"Bai nop co cau tra loi ro rang, du thong tin chinh.","grader":"Grading.GrpcService"}
```

Máy chủ chấm ghi `[Grading] cham bai 1001 cua SV001: 8 diem`. Bài `ok` được `3` điểm; câu trả lời dài đúng 80 ký tự được `10`. `GetSubmissionHistory` trả các bài đã chấm của đúng mã sinh viên; mã chưa có bài trả danh sách rỗng. Lịch sử chỉ nằm trong RAM và mất khi khởi động lại dịch vụ chấm. Không có xác thực; các dịch vụ chỉ nghe trên localhost để thực hành.

### Số đo JSON và Protobuf

| Thông điệp mẫu | JSON (UTF-8) | Protobuf + 5 B khung gRPC |
|---|---:|---:|
| Yêu cầu chấm | 134 B | 79 B |
| Phản hồi chấm | 127 B | 84 B |
| Cả lượt | 261 B | 163 B |

Console đo cùng trường dữ liệu của yêu cầu và phản hồi gRPC, không phải kích thước JSON của POST ngoài biên (POST không có `submissionId`). Protobuf gửi số thứ tự trường thay vì lặp tên trường. Số đo không tính HTTP header, TCP hay độ trễ; ít byte hơn không chứng minh chương trình chạy nhanh hơn.

## Phá thử

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| Thiếu `answerText` (ca 4) | `400` | `400` | Kiểm tra ở REST, không đưa `null` vào message Protobuf. |
| Gửi JSON sai cú pháp (ca 5) | `400` | `400` | ASP.NET Core từ chối trước khi chạy handler. |
| Dừng dịch vụ chấm rồi gửi lại (ca 6) | `503` | `503`, `gRPC DeadlineExceeded` trong lượt kiểm tra | Kênh cũ có thể chờ nối lại đến hết hạn; cả `Unavailable` và `DeadlineExceeded` đều được API chuyển thành `503`. |
| Gửi HTTP/1.1 tới cổng 5101 | `400` | `400`, chỉ hỗ trợ HTTP/2 | Cổng nội bộ không phải REST endpoint. |

Đã phát lại cả 6 ca REST qua HTTP thật; mã theo thứ tự: `200`, `200`, `200`, `400`, `400`, `503`.
