# Bài 5 – Giao tiếp giữa các dịch vụ với gRPC

## Chạy và kiểm tra nhanh

Mở CMD tại thư mục `Bai5` và build hai solution bằng .NET 10.

```cmd
dotnet build CalcGrpc/CalcGrpc.slnx
dotnet build GrpcSubmissionSystem/GrpcSubmissionSystem.slnx
```

Chạy từng lệnh máy chủ trong một cửa sổ CMD riêng, từ cùng thư mục `Bai5`.

```cmd
dotnet run --project CalcGrpc/src/CalcGrpcService --urls http://localhost:5200
dotnet run --project GrpcSubmissionSystem/src/Grading.GrpcService --urls http://localhost:5101
dotnet run --project GrpcSubmissionSystem/src/Submission.GrpcApi --urls http://localhost:5000
```

Dùng cửa sổ CMD khác để chạy hai máy khách. Với lịch sử EduSubmit, trước hết gửi ca nộp bài hợp lệ cho `SV001` trong `GrpcSubmissionSystem/requests.http`.

```cmd
dotnet run --project CalcGrpc/src/CalcGrpcClient
dotnet run --project GrpcSubmissionSystem/src/Submission.GrpcClient
dotnet run --project GrpcSubmissionSystem/src/Submission.GrpcClient -- history SV001
```

Nếu đã nhận bộ kiểm thử của lớp, chạy `dotnet run KichBanTest.cs` từ thư mục `KiemThu`.

## CalcGrpc – Bước 1

Tạo solution `CalcGrpc.slnx` với hai project .NET 10. `CalcGrpcService` dùng mẫu ASP.NET Core Empty và gói `Grpc.AspNetCore` 2.85.0. `CalcGrpcClient` là ứng dụng console, dùng `Google.Protobuf` 3.36.2, `Grpc.Net.Client` 2.85.0 và `Grpc.Tools` 2.86.0.

Chạy `dotnet build CalcGrpc.slnx --nologo` trong thư mục `CalcGrpc`. Cả hai project build thành công, 0 lỗi.

![CalcGrpc Bước 1 – Kết quả build trong CMD](docs/calcgrpc-buoc1-build.png)

## CalcGrpc – Bước 2

Khai báo hợp đồng `proto3` trong `CalcGrpc/src/CalcGrpcService/Protos/calculator.proto`, với package `calc` và namespace C# `CalcGrpc`.

- **Câu ②.** `Calculator` có 5 RPC. `Add`, `Subtract`, `Multiply` và `Divide` là unary, dùng chung `CalcRequest` và `CalcReply`. `MultiplicationTable` là server streaming, nhận một `TableRequest` và trả nhiều `TableRow`.
- **Câu ③.** Hợp đồng có 4 message. `CalcRequest` có hai trường kiểu `double`, gồm `a` mang số 1 và `b` mang số 2.

`protoc` kiểm tra cú pháp thành công. Ảnh từ CMD hiển thị lệnh `type calculator.proto` và nội dung tệp.

![CalcGrpc Bước 2 – Lệnh type calculator.proto và nội dung hợp đồng trong CMD](docs/calcgrpc-buoc2-proto.png)

## CalcGrpc – Bước 3

Khai báo `<Protobuf>` trong hai tệp `.csproj`. Máy chủ dùng `GrpcServices="Server"`. Máy khách dùng `GrpcServices="Client"` và trỏ tới cùng tệp `calculator.proto` trong project máy chủ. `ProtoRoot` của máy khách giúp giữ thư mục `Protos` trong đường dẫn mã sinh.

Chạy `dotnet build` trong thư mục `CalcGrpc`. Cả hai project build thành công với 0 cảnh báo, 0 lỗi. Mỗi project sinh `Calculator.cs` và `CalculatorGrpc.cs` bên dưới `obj/Debug/net10.0`. Đã kiểm tra `Calculator.CalculatorBase` được sinh cho máy chủ và `Calculator.CalculatorClient` được sinh cho máy khách.

![CalcGrpc Bước 3 – Lệnh build và danh sách tệp C# được sinh trong CMD](docs/calcgrpc-buoc3-build.png)

![CalcGrpc Bước 3 – Lệnh tìm CalculatorBase và CalculatorClient trong mã sinh](docs/calcgrpc-buoc3-generated-types.png)

## CalcGrpc – Bước 4

`CalculatorService` kế thừa `Calculator.CalculatorBase` và triển khai bốn RPC unary gồm `Add`, `Subtract`, `Multiply` và `Divide`. Các phép tính trả `CalcReply` qua `Task.FromResult`. Nếu mẫu số bằng 0, `Divide` ném `RpcException` với mã `InvalidArgument`.

Đã thử tạm đổi `Add` thành `Cong` trong `calculator.proto`. Build báo `CS0115` vì phương thức `Add` trong dịch vụ không còn phương thức tương ứng trong lớp cơ sở. Sau khi khôi phục `Add`, build thành công với 0 cảnh báo và 0 lỗi.

![CalcGrpc Bước 4 – Lệnh build và kết quả 0 lỗi trong CMD](docs/calcgrpc-buoc4-build.png)

## CalcGrpc – Bước 5

`AddGrpc()` đăng ký dịch vụ gRPC. `MapGrpcService<CalculatorService>()` ánh xạ các RPC vào tuyến `/calc.Calculator/*`, lấy tên từ package và service trong hợp đồng. Cấu hình Kestrel đặt giao thức `Http2` để chạy gRPC qua HTTP/2 tại địa chỉ HTTP cục bộ.

Trong thư mục `CalcGrpc/src/CalcGrpcService`, chạy:

```cmd
dotnet run --urls http://localhost:5200
```

Máy chủ lắng nghe tại `http://localhost:5200`. Gọi qua HTTP/2 xác nhận `Add(10, 20) = 30`, `Subtract(10, 3) = 7`, `Multiply(6, 7) = 42`, `Divide(20, 4) = 5` và `Divide(20, 0)` trả `InvalidArgument`.

![CalcGrpc Bước 5 – Lệnh chạy máy chủ và cổng 5200 trong CMD](docs/calcgrpc-buoc5-server.png)

## CalcGrpc – Bước 6

Máy khách mở `GrpcChannel` tới `http://localhost:5200` theo mặc định, tạo `CalculatorClient` từ mã sinh và gọi các RPC unary bằng `await`. Chạy `dotnet run` trong thư mục `CalcGrpc/src/CalcGrpcClient` khi máy chủ đang chạy. Kết quả là `Add(10, 20) = 30` và `Multiply(7, 8) = 56`.

![CalcGrpc Bước 6 – Lệnh chạy máy khách và kết quả unary trong CMD](docs/calcgrpc-buoc6-unary.png)

## CalcGrpc – Bước 7

`Divide(100, 4)` trả 25. Ba ca lỗi được xử lý bằng `RpcException` và máy khách tiếp tục chạy sau mỗi ca:

| Thao tác | Kết quả thực tế |
|---|---|
| `Divide(10, 0)` | `InvalidArgument` kèm thông báo `Khong the chia cho 0.` |
| `Add` với deadline đã qua | `DeadlineExceeded` |
| `Add` với token đã hủy | `Cancelled` |

![CalcGrpc Bước 7 – Lệnh chạy và ba trạng thái lỗi gRPC trong CMD](docs/calcgrpc-buoc7-loi-rpc.png)

## CalcGrpc – Bước 8

Máy chủ ghi từng `TableRow` vào luồng và dùng `ServerCallContext.CancellationToken` để dừng khi cuộc gọi bị hủy. Máy khách đọc phản hồi bằng `await foreach`. Trong lần chạy minh chứng, bảng 7 gửi đủ 10 dòng, mỗi dòng cách nhau 200 ms. Bảng 9 có deadline 700 ms, máy khách nhận 4 dòng trước khi báo `DeadlineExceeded`. Số dòng nhận trước deadline có thể thay đổi theo thời gian thực thi.

![CalcGrpc Bước 8 – Lệnh khởi động máy chủ trong CMD](docs/calcgrpc-buoc8-startup.png)

![CalcGrpc Bước 8 – Nhật ký máy chủ gửi từng dòng và dừng luồng hết hạn](docs/calcgrpc-buoc8-server.png)

![CalcGrpc Bước 8 – Lệnh chạy máy khách, bảng 7 đủ 10 dòng và bảng 9 hết hạn](docs/calcgrpc-buoc8-client.png)

## Phá thử CalcGrpc

| Thao tác | Dự đoán trước khi chạy | Kết quả thật | Giải thích |
|---|---|---|---|
| Dừng máy chủ rồi chạy máy khách ở cổng 5200 | `Unavailable` | `Unavailable`, thông báo `Error connecting to subchannel.` | Không có máy chủ nhận kết nối ở cổng 5200. |
| Gọi `curl.exe -i http://localhost:5200` với Kestrel chỉ nhận HTTP/2 | HTTP 400 | HTTP 400, thông báo yêu cầu HTTP/1.x được gửi đến endpoint chỉ hỗ trợ HTTP/2. | Máy chủ từ chối HTTP/1.1. |
| Chạy máy chủ HTTP/1 trên cổng 5201 rồi gọi bằng máy khách gRPC | Lỗi giao thức vì máy khách cần HTTP/2 | `Internal`, chi tiết `HTTP_1_1_REQUIRED`. | Cấu hình ghi đè `Kestrel:EndpointDefaults:Protocols=Http1` trên tiến trình thử khiến máy chủ không nhận kết nối gRPC qua HTTP/2. |
| Gọi `Divide(10, 0)` | `InvalidArgument` | `InvalidArgument`, thông báo `Khong the chia cho 0.` (ảnh CMD Bước 7). | Máy chủ kiểm tra mẫu số trước khi thực hiện phép chia. |

## EduSubmit gRPC

### Năm câu hỏi thiết kế

1. **Ai gọi ai?** Sinh viên gửi bài bằng REST vào `Submission.GrpcApi` ở cổng 5000. API gọi dịch vụ chấm nội bộ bằng gRPC và đợi có điểm trước khi trả JSON.
2. **Chọn thủ tục nào?** `GradeSubmission` là unary vì mỗi lượt gửi bài cần một kết quả chấm. Bài tập bắt buộc `GetSubmissionHistory` cũng là unary và trả danh sách lịch sử trong một phản hồi.
3. **Gửi dữ liệu gì?** Yêu cầu chấm gồm `submission_id = 1`, `assignment_id = 2`, `student_id = 3`, `answer_text = 4`. Phản hồi gồm `submission_id = 1`, `score = 2`, `feedback = 3`, `grader = 4`.
4. **Xử lý lỗi và thời gian chờ ra sao?** API đặt deadline 3 giây khi gọi dịch vụ chấm. Nếu dịch vụ không kết nối được hoặc cuộc gọi quá hạn, API trả HTTP 503 cùng thông tin lỗi phù hợp.
5. **Kết nối và dùng chung hợp đồng thế nào?** `GradingUrl` trong cấu hình API trỏ tới `http://localhost:5101`. Tệp `grading.proto` sẽ nằm ở project chấm bài. Project này sinh mã Server, còn API và console sinh mã Client từ cùng hợp đồng.

### EduSubmit gRPC – Bước 1

Tạo solution `GrpcSubmissionSystem.slnx` với ba project .NET 10.

| Project | Kiểu project | Gói NuGet trực tiếp |
|---|---|---|
| `Grading.GrpcService` | ASP.NET Core Empty, dịch vụ chấm nội bộ, dự kiến cổng 5101 | `Grpc.AspNetCore` 2.85.0 |
| `Submission.GrpcApi` | ASP.NET Core Empty, API REST và máy khách gRPC, dự kiến cổng 5000 | `Google.Protobuf` 3.36.2, `Grpc.Net.Client` 2.85.0, `Grpc.Tools` 2.86.0 |
| `Submission.GrpcClient` | Console gọi trực tiếp dịch vụ chấm | Cùng ba gói máy khách như API |

Chạy `dotnet build --tl:off` trong thư mục `GrpcSubmissionSystem`. Cả ba project build thành công với 0 cảnh báo và 0 lỗi.

![EduSubmit Bước 1 – Lệnh CMD và kết quả build ba project](docs/edusubmit-grpc-buoc1-build.png)

### EduSubmit gRPC – Bước 2

Tạo một hợp đồng `grading.proto` với package `edusubmit.grading` và namespace C# `EduSubmit.Grpc`. RPC unary `GradeSubmission` nhận `GradeSubmissionRequest` và trả `GradeSubmissionReply`. Số thứ tự trong mỗi message là định danh của trường trong dữ liệu Protobuf, nên cần giữ ổn định khi các dịch vụ đã dùng hợp đồng.

Máy chấm khai báo `GrpcServices="Server"` để sinh `GradingServiceBase`. API và console cùng tham chiếu tệp hợp đồng của máy chấm với `GrpcServices="Client"` để sinh `GradingServiceClient`. Build 0 lỗi và đã tìm thấy đủ ba lớp trong mã sinh.

![EduSubmit Bước 2 – Lệnh build và tìm các lớp gRPC trong CMD](docs/edusubmit-grpc-buoc2-proto.png)

### EduSubmit gRPC – Bước 3

`GradingService` kế thừa `GradingServiceBase` và chấm theo độ dài câu trả lời sau `Trim()`. Từ 80 ký tự đạt 10 điểm, từ 40 đạt 8, từ 12 đạt 6 và ngắn hơn đạt 3. Kết quả trả mã bài nộp, điểm, nhận xét và tên dịch vụ chấm.

Dùng `AddGrpc()`, `MapGrpcService<GradingService>()` và cấu hình Kestrel chỉ dùng HTTP/2. Từ project máy chấm, chạy `dotnet run --urls http://localhost:5101`. Máy chủ đã lắng nghe ở cổng 5101. Gọi thử bằng `curl.exe -i http://localhost:5101/` qua HTTP/1.1 trả HTTP 400 vì endpoint chỉ nhận HTTP/2.

![EduSubmit Bước 3 – Lệnh chạy máy chấm và cổng 5101 trong CMD](docs/edusubmit-grpc-buoc3-grading.png)

### EduSubmit gRPC – Bước 4

`Submission.GrpcApi` đọc `GradingUrl` từ cấu hình. API đăng ký `GrpcChannel` và `GradingServiceClient` dạng singleton để các yêu cầu có thể dùng chung kênh HTTP/2 tới máy chấm. Từ project API, chạy `dotnet run --urls http://localhost:5000`. Lệnh `curl.exe -i http://localhost:5000/` trả HTTP 200 và dòng chào chỉ địa chỉ máy chấm. Tuyến POST nộp bài thuộc Bước 5.

![EduSubmit Bước 4 – Lệnh chạy API và cổng 5000 trong CMD](docs/edusubmit-grpc-buoc4-api.png)

### EduSubmit gRPC – Bước 5

`POST /api/submissions` nhận JSON, tạo `GradeSubmissionRequest` rồi gọi máy chấm với deadline 3 giây. Kết quả gRPC được đổi thành JSON. Lỗi dịch vụ chấm trả HTTP 503. Thiếu `answerText` trả HTTP 400 trước khi gán dữ liệu vào trường chuỗi Protobuf. Ở bước này mã bài nộp tạm là 1001.

![EduSubmit Bước 5 – Lệnh chạy API trong CMD](docs/edusubmit-grpc-buoc5-api.png)

### EduSubmit gRPC – Bước 6

Chạy máy chấm ở cổng 5101 và API ở cổng 5000. Từ CMD thứ ba, gửi JSON bằng `curl.exe --json`. Câu trả lời mẫu đạt 8 điểm, `ok` đạt 3 điểm và câu dài 80 ký tự đạt 10 điểm. Phản hồi có `grader = "Grading.GrpcService"`, đồng thời cửa sổ máy chấm có log `[Grading]` cho các lượt gọi. Tệp `GrpcSubmissionSystem/requests.http` có 6 ca REST để chạy lại, kể cả ca dừng máy chấm.

![EduSubmit Bước 6 – Lệnh gửi JSON và kết quả chấm trong CMD](docs/edusubmit-grpc-buoc6-rest.png)

![EduSubmit Bước 6 – Log dịch vụ chấm trong CMD](docs/edusubmit-grpc-buoc6-grading-log.png)

### EduSubmit gRPC – Bước 7

Chạy `dotnet run` trong `Submission.GrpcClient` để gọi trực tiếp máy chấm ở `http://localhost:5101`. Mẫu thử nhận 8 điểm. Cùng một nội dung được đo bằng độ dài JSON UTF-8 và `CalculateSize() + 5` byte khung gRPC.

| Nội dung | JSON | Protobuf + khung gRPC |
|---|---:|---:|
| Yêu cầu | 134 B | 79 B |
| Phản hồi | 127 B | 84 B |
| Tổng | 261 B | 163 B |

Protobuf dùng số trường thay cho tên khóa. Số đo trên tính phần nội dung và khung gRPC của một lượt gọi, chưa tính header HTTP hoặc thời gian truyền.

![EduSubmit Bước 7 – Lệnh gọi gRPC trực tiếp và số đo JSON/Protobuf](docs/edusubmit-grpc-buoc7-compare.png)

### EduSubmit gRPC – Bước 8

BT1 bổ sung RPC unary `GetSubmissionHistory`. Máy chấm lưu các lượt đã chấm trong bộ nhớ theo mã sinh viên. Kết quả chứa mã bài nộp, mã bài tập, mã sinh viên, điểm, nhận xét và thời điểm UTC. Mã bài nộp REST tăng từ 1001 trong mỗi tiến trình API. Lịch sử được xóa khi khởi động lại máy chấm.

| Thao tác | Dự đoán trước khi chạy | Kết quả thực tế | Giải thích |
|---|---|---|---|
| Dừng máy chấm rồi gửi POST | HTTP 503 | HTTP 503, `gRPC Unavailable: Error connecting to subchannel.` | API chuyển lỗi kết nối gRPC thành HTTP 503. |
| POST JSON thiếu `answerText` | HTTP 400 | HTTP 400 | API kiểm tra trường chuỗi trước khi tạo thông điệp Protobuf. |
| POST JSON bị cắt | HTTP 400 | HTTP 400 | ASP.NET Core từ chối JSON sai cú pháp khi đọc yêu cầu. |
| POST JSON với `Content-Type: text/plain` | HTTP 415 | HTTP 415 | API yêu cầu kiểu nội dung JSON. |
| GET `/api/submissions` | HTTP 405 | HTTP 405 | Tuyến nộp bài chỉ nhận POST. |
| Gọi HTTP/1.1 vào cổng 5101 | HTTP 400 | HTTP 400, endpoint chỉ nhận HTTP/2 | Máy chấm được cấu hình chỉ nhận HTTP/2. |

Chạy `dotnet run -- history SV001` từ console. Thử nộp xen kẽ hai bài của SV001 với một bài của SV002, lịch sử SV001 trả đúng hai lượt của mình (8 và 10 điểm), còn SV002 chỉ thấy lượt 3 điểm. Sinh viên chưa nộp có danh sách rỗng. Thiếu mã sinh viên trả `InvalidArgument`.

![EduSubmit Bước 8 – Lệnh POST khi tắt máy chấm và phản hồi HTTP 503](docs/edusubmit-grpc-buoc8-503.png)

![EduSubmit Bước 8 – Gọi trực tiếp GetSubmissionHistory trong CMD](docs/edusubmit-grpc-buoc8-history.png)
