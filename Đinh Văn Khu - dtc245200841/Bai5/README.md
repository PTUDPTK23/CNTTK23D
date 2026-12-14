# Bài 5 - gRPC và giao tiếp giữa dịch vụ

## Thành phần

- `CalcGrpcService` (HTTP/2, cổng 5200): bốn phép tính unary và `MultiplicationTable` server streaming.
- `Grading.GrpcService` (HTTP/2, cổng 5101): chấm bài, lưu lịch sử trong bộ nhớ, trả lịch sử unary và theo dõi bài mới bằng server streaming.
- `Submission.GrpcApi` (HTTP/1.1/HTTP/2, cổng 5000): nhận JSON, gọi gRPC với deadline 3 giây và trả JSON. Khi dịch vụ chấm không sẵn sàng, API trả 503.
- `CalcGrpcClient` và `Submission.GrpcClient`: ví dụ gọi gRPC trực tiếp.

## Chạy

Cần .NET 10 SDK và kết nối NuGet ở lần build đầu.

```powershell
dotnet build Bai5.slnx
```

Mở ba terminal tại thư mục `Bai5`:

```powershell
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000
dotnet run --project src/Submission.GrpcClient
```

Gọi API bằng `requests.http`. Chạy máy tính gRPC trong hai terminal khác:

```powershell
dotnet run --project src/CalcGrpcService --urls http://localhost:5200
dotnet run --project src/CalcGrpcClient -- http://localhost:5200
```

## Giải thích thiết kế

1. **Ranh giới dịch vụ:** máy khách bên ngoài chỉ gọi REST tại `Submission.GrpcApi`. API này gọi nội bộ `Grading.GrpcService` qua gRPC. Trình duyệt và công cụ REST không cần biết hợp đồng Protobuf.
2. **Kiểu lời gọi:** `GradeSubmission` và `GetSubmissionHistory` dùng unary vì mỗi yêu cầu cần một phản hồi hoàn chỉnh. `WatchSubmissions` và `MultiplicationTable` dùng server streaming để gửi nhiều kết quả sau một yêu cầu.
3. **Hợp đồng và field number:** `.proto` là nguồn sinh kiểu C# cho máy chủ lẫn máy khách. Số thứ tự như `submission_id = 1` là định danh nhị phân trên dây; không đổi số đã phát hành. Có thể thêm trường mới bằng số chưa dùng.
4. **Lỗi và thời hạn:** API đặt deadline 3 giây. `RpcException` từ dịch vụ nội bộ được ánh xạ thành HTTP 503. Dữ liệu thiếu được kiểm tra ở biên; `answerText` vắng mặt được coi là chuỗi rỗng để không gây lỗi null.
5. **Server và Client:** `GrpcServices="Server"` sinh lớp cơ sở để dịch vụ kế thừa; `GrpcServices="Client"` sinh client stub. API là ứng dụng web nhưng vẫn cần gói client vì nó gọi dịch vụ chấm.

## Kích thước JSON và Protobuf

`Submission.GrpcClient` in kích thước request JSON và kích thước thông điệp Protobuf cộng tiền tố gRPC 5 byte cho dữ liệu mẫu đang gửi. Con số này chưa bao gồm HTTP/2 headers, TLS hay TCP. Trong ví dụ của bài giảng, payload mẫu là JSON 134 B và Protobuf 79 B; kích thước thay đổi theo nội dung. Protobuf thường gọn hơn vì truyền số định danh trường thay cho tên trường, nhưng số byte thấp hơn không tự chứng minh thời gian gọi nhanh hơn.

## Phá thử và dự đoán

| Thao tác | Dự đoán | Giải thích |
|---|---|---|
| Tắt Grading.GrpcService rồi nộp bài | HTTP 503 | API bắt lỗi gRPC nội bộ và báo dịch vụ chưa sẵn sàng. |
| Bỏ `answerText` trong JSON | HTTP 200, điểm 3 | Giá trị null được chuẩn hóa thành chuỗi rỗng trước khi gửi Protobuf. |
| Gửi JSON sai cú pháp | HTTP 400 | ASP.NET Core không bind được body JSON. |
| Mở `http://localhost:5101` bằng trình duyệt | HTTP 400 / HTTP/2 only | Endpoint nội bộ chỉ bật HTTP/2 để phục vụ gRPC. |
| Đặt `number=10` cho `MultiplicationTable` | gRPC `InvalidArgument` | Dịch vụ kiểm tra miền bảng cửu chương từ 1 đến 9. |
| Chia cho 0 qua CalcGrpcClient | gRPC `InvalidArgument` | Máy chủ không thực hiện phép chia không hợp lệ. |

Các dòng trên là kết quả dự kiến theo xử lý trong mã; cần chạy từng ca tại máy có .NET SDK để ghi nhận kết quả thực tế và chụp ảnh minh chứng.

## Gọi trực tiếp và lịch sử

`Submission.GrpcClient` gọi `GradeSubmission` và `GetSubmissionHistory` trực tiếp trên cổng 5101. Có thể truyền mã sinh viên và câu trả lời:

```powershell
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101 SV001 "Noi dung bai lam"
```

Lịch sử được lưu trong bộ nhớ của tiến trình dịch vụ; khởi động lại dịch vụ sẽ xóa dữ liệu. `WatchSubmissions` là phần mở rộng streaming: mỗi luồng chỉ nhận các bài mới của đúng mã sinh viên và kết thúc khi client hủy lời gọi.

## Các ca REST

Sáu ca kiểm tra nằm trong [`requests.http`](requests.http): GET health, nộp hợp lệ, câu trả lời ngắn, thiếu trường, JSON hỏng và tình huống dịch vụ chấm tắt.
