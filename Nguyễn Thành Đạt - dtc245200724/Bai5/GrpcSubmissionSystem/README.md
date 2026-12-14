# EduSubmit gRPC

## Chạy ba tiến trình

Mở ba terminal trong thư mục `GrpcSubmissionSystem`, chạy theo thứ tự.

```powershell
# Terminal 1
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101

# Terminal 2
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000

# Terminal 3
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101 dtc245200724
```

Nếu đổi cổng dịch vụ chấm, truyền thêm `--GradingUrl http://localhost:<cổng>` cho REST API. Chạy các yêu cầu trong [requests.http](requests.http) với REST API. Riêng ca 8, dừng dịch vụ chấm và giữ REST API hoạt động. Nếu Bài 3 hoặc Bài 4 còn dùng cổng 5000, dừng tiến trình tương ứng trước khi chạy Bài 5.

Để thử BT2, chạy máy khách với tham số `watch` rồi gửi lượt nộp của `dtc245200724` và một sinh viên khác trong vòng 10 giây:

```powershell
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101 dtc245200724 watch
```

## Các bước thực hiện

1. Tạo solution với `Grading.GrpcService`, `Submission.GrpcApi` và `Submission.GrpcClient`.
2. Viết [grading.proto](src/Grading.GrpcService/Protos/grading.proto). Máy chủ sinh lớp cơ sở và cả hai tiến trình gọi RPC sinh stub.
3. Viết dịch vụ chấm dựa trên độ dài câu trả lời sau khi bỏ khoảng trắng đầu cuối. Lưu lịch sử theo mã sinh viên và trả kết quả qua HTTP/2.
4. Cấu hình `GradingUrl`, đăng ký `GrpcChannel` và client stub trong DI của REST API.
5. Đọc JSON tại `POST /api/submissions`. Kiểm tra đầu vào, gọi gRPC với deadline 3 giây rồi đưa điểm về JSON.
6. Gửi câu trả lời hợp lệ và câu trả lời ngắn. Kiểm tra `grader` và số điểm trả về.
7. Dùng console gọi thẳng gRPC. Đo số byte của cùng thông điệp dưới dạng JSON UTF-8 và Protobuf, cộng 5 byte khung cho mỗi thông điệp khi tính payload gRPC.
8. Chạy các ca lỗi, kiểm tra BT1 `GetSubmissionHistory` và BT2 `WatchSubmissions`. Lịch sử trong RAM được xóa khi dịch vụ chấm khởi động lại.

## Năm câu hỏi thiết kế

| Câu hỏi | Cách áp dụng |
| --- | --- |
| Ranh giới | Bên ngoài gọi REST tại cổng 5000. REST gọi Grading nội bộ tại cổng 5101 và chờ điểm trước khi trả lời. |
| Thủ tục | `GradeSubmission` và `GetSubmissionHistory` dùng unary vì mỗi yêu cầu nhận một kết quả. `WatchSubmissions` dùng server streaming để nhận nhiều lượt chấm mới qua một lời gọi. |
| Thông điệp | Yêu cầu chấm có mã lượt nộp, bài tập, sinh viên và câu trả lời. Kết quả có mã lượt nộp, điểm, nhận xét và tên dịch vụ. BT1 trả danh sách bản ghi theo đúng mã sinh viên. |
| Lỗi và thời gian | REST kiểm tra đầu vào trước khi gán trường Protobuf. Deadline của RPC là 3 giây. Khi dịch vụ chấm không sẵn sàng, REST trả 503. |
| Kết nối | REST dùng chung một kênh HTTP/2. Cấu hình `Server` sinh lớp cơ sở cho handler, còn `Client` sinh stub gọi từ REST và console. |

## Kết quả kiểm tra và phá thử

[Nhật ký chạy](ket-qua.txt) ghi mã phản hồi của 8 ca, kết quả RPC trực tiếp, số byte và lịch sử. Số byte dùng cùng yêu cầu và phản hồi cho cả hai cách mã hóa. Phép đo chưa tính header, trailer hay các khung HTTP/2.

| Thông điệp | JSON UTF-8 | Protobuf | Protobuf + khung gRPC |
| --- | ---: | ---: | ---: |
| Yêu cầu | 147 B | 85 B | 90 B |
| Phản hồi | 104 B | 54 B | 59 B |
| Tổng | 251 B | 139 B | 149 B |

Payload Protobuf kèm khung giảm khoảng **40,6%** trong lần đo này. Khi nộp thêm một bài cho mã sinh viên khác, lịch sử của `dtc245200724` vẫn chỉ chứa ba lượt nộp của mã đó.

BT2 ghi nhận lượt 1001 và 1003 của `dtc245200724`. Lượt 1002 thuộc sinh viên khác nên không xuất hiện trong luồng. Khi gỡ lỗi, kiểm tra kết quả theo từng lần đọc vì luồng có thể kết thúc sau khi đã nhận một số phần tử.

| Thao tác | Dự đoán | Kết quả | Giải thích |
| --- | --- | --- | --- |
| Chia cho 0 ở CalcGrpc | `InvalidArgument` | `InvalidArgument` | Handler từ chối mẫu số 0. |
| Cắt bảng nhân 9 bằng deadline 700 ms | Nhận một phần rồi `DeadlineExceeded` | Có dòng bảng nhân trước `DeadlineExceeded` | Lời gọi streaming có thể kết thúc sau khi đã gửi một số phần tử. |
| Dùng HTTP/1.1 vào cổng gRPC | `400` | `400` | Kestrel được cấu hình chỉ dùng HTTP/2 trên cổng này. |
| Thiếu `answerText` | `400` | `400` | REST kiểm tra trường bắt buộc trước khi tạo thông điệp Protobuf. |
| Gửi JSON hỏng hoặc bỏ `Content-Type` | `400` hoặc `415` | Lần lượt `400`, `415` | ASP.NET Core kiểm tra cú pháp và kiểu nội dung. |
| Tắt Grading khi REST vẫn chạy | REST `503` | `503`, gRPC `Unavailable` | REST chuyển lỗi kết nối nội bộ thành phản hồi HTTP. |
