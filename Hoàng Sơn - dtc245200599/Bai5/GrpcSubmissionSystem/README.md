# EduSubmit gRPC – Bài 5

## Chạy bài

Từ thư mục `GrpcSubmissionSystem`, chạy `dotnet build GrpcSubmissionSystem.slnx`. Mở hai Terminal riêng để chạy dịch vụ chấm và API.

```powershell
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000
```

API nhận JSON ở cổng `5000`, dùng client sinh từ `grading.proto` để gọi dịch vụ chấm qua gRPC ở cổng `5101`, rồi trả điểm bằng JSON. Hai phía dùng cùng số thứ tự trường Protobuf. `GrpcServices="Server"` sinh lớp cơ sở cho dịch vụ chấm, còn `GrpcServices="Client"` sinh client cho API và ứng dụng console.

## Bước 6 – Kiểm tra REST

Gửi mẫu trong `requests.http`. Bài mẫu của `SV001` trả `200`, `score: 8` và `grader: Grading.GrpcService`. Câu `ok` được 3 điểm, câu 80 ký tự được 10 điểm. Terminal dịch vụ chấm ghi mã lượt nộp, mã sinh viên và điểm.

## Bước 7 – Gọi gRPC trực tiếp

```powershell
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101
```

| Thông điệp | JSON UTF-8 | Protobuf + khung gRPC |
| --- | ---: | ---: |
| Yêu cầu | 134 byte | 79 byte |
| Phản hồi | 127 byte | 84 byte |
| Tổng | 261 byte | 163 byte |

Phép đo dùng cùng các trường ở hai định dạng. Cột gRPC cộng 5 byte khung cho mỗi thông điệp. Protobuf dùng số thứ tự thay cho tên trường nên yêu cầu ngắn hơn. Các số trên đo kích thước thông điệp và không bao gồm header HTTP hay thời gian gọi.

## Bước 8 – Phá thử

| Thao tác | Dự đoán | Kết quả chạy thật | Giải thích |
| --- | --- | --- | --- |
| Dừng dịch vụ chấm sau khi đã gửi bài thành công | HTTP 503 | HTTP 503, gRPC `DeadlineExceeded` | Kênh đang giữ kết nối, lời gọi chờ đến deadline 3 giây. |
| Đặt `GradingUrl` thành cổng `5999` | HTTP 503 | HTTP 503, gRPC `DeadlineExceeded` | Cổng sai nên API không kết nối được trước deadline. |
| Gửi bài thiếu `answerText` | HTTP 400 | HTTP 400 | API chặn giá trị `null` trước khi gán vào trường chuỗi Protobuf. |
| JSON hỏng, thiếu `Content-Type`, hoặc dùng GET để nộp | 400, 415, 405 | 400, 415, 405 | ASP.NET kiểm tra JSON, kiểu nội dung và phương thức HTTP. |
| Gửi HTTP/1.1 đến cổng `5101` | HTTP 400 | HTTP 400, `HTTP/2 only endpoint` | Cổng chấm bài được cấu hình chỉ nhận HTTP/2. |
| Chạy bản cấu hình dịch vụ chấm thiếu khối `Kestrel` | HTTP 503 | HTTP 503, gRPC `Internal` với `HTTP_1_1_REQUIRED` | Kestrel không nhận kết nối gRPC HTTP/2 không TLS theo cấu hình mặc định. |
| Đổi `GrpcServices="Client"` thành `"Server"` trong bản sao `Submission.GrpcApi` | Lỗi build | `CS0426`, thiếu `GradingServiceClient` | Chế độ `Server` chỉ sinh lớp phục vụ phía máy chủ. |

## BT1 – Lịch sử nộp bài

Gửi bài trong `requests.http` cho `SV001`, rồi gọi `GetSubmissionHistory` bằng console client.

```powershell
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101 SV001
```

Kết quả chứa các lượt chấm của đúng sinh viên. Mã sinh viên trống trả `InvalidArgument`, mã hợp lệ chưa từng nộp trả danh sách rỗng. Dịch vụ chấm giữ lịch sử trong bộ nhớ và dùng thời điểm UTC cho `graded_at`. Lịch sử mất khi khởi động lại dịch vụ chấm. API cấp mã lượt nộp tăng dần từ `1001` trong mỗi lần chạy.
