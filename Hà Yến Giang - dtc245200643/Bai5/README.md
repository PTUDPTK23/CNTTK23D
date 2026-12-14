## Bài 5
- **Họ tên:** Hà Yến Giang
- **MSSV:** DTC245200643
- **Lớp:** CNTT K23D

## PHẦN 1
## bước 1
![Build succeeded, 0 Error(s) ](CalcGrpc/img/buoc1-build.png)

## bước 2
Trả lời câu hỏi thiết kế
Câu ②: Có mấy thủ tục, thủ tục nào là streaming?
- Có 5 thủ tục RPC. Trong đó, MultiplicationTable sử dụng Server Streaming, cho phép máy chủ gửi nhiều kết quả TableRow sau một yêu cầu từ máy khách

Câu ③: CalcRequest có mấy trường?
- CalcRequest có 2 trường là a và b, đều sử dụng kiểu dữ liệu double

## bước 3
- Khai báo `calculator.proto` trong `CalcGrpcService.csproj` với `GrpcServices="Server"`
- Khai báo đường dẫn dùng chung `calculator.proto` trong `CalcGrpcClient.csproj` với `GrpcServices="Client"`
- Chạy `dotnet build` để sinh mã C# tự động
- Máy chủ có lớp `Calculator.CalculatorBase`
- Máy khách có lớp `Calculator.CalculatorClient`.
![Kết quả build và mã C# được sinh](CalcGrpc/img/buoc3.png)

## bước 4
Tạo lớp CalculatorService kế thừa Calculator.CalculatorBase
Ghi đè 4 phương thức Add, Subtract, Multiply và Divide
Sử dụng Task.FromResult để trả kết quả
Sử dụng RpcException với StatusCode.InvalidArgument để xử lý lỗi chia cho 0
Chạy dotnet build kiểm tra mã nguồn
![Kết quả build](CalcGrpc/README.mdimg/buoc4.png)

## bước 5
- Đăng ký dịch vụ gRPC bằng `builder.Services.AddGrpc()`
- Ánh xạ `CalculatorService` bằng `app.MapGrpcService<CalculatorService>()`
- Tạo endpoint GET `/` giới thiệu dịch vụ
- Cấu hình Kestrel sử dụng giao thức HTTP/2 trong `appsettings.json`
- HTTP/2 là giao thức cần thiết cho giao tiếp gRPC
![Cấu hình Program.cs](CalcGrpc/img/buoc5-program.png)

## bước 6
- Tạo kênh kết nối tới máy chủ bằng `GrpcChannel.ForAddress()`
- Khởi tạo `CalculatorClient` từ mã được sinh bởi file `.proto`
- Gọi hai thủ tục `AddAsync()` và `MultiplyAsync()`
- Các lời gọi mạng sử dụng bất đồng bộ với hậu tố `Async`
- Không cần tự chuyển đổi dữ liệu JSON hoặc viết URL cho từng thủ tục
![Kết quả chạy máy khách và máy chủ](CalcGrpc/img/buoc6.png)

## bước 7
- Xử lý lỗi InvalidArgument khi thực hiện phép chia cho 0
- Sử dụng Deadline để giới hạn thời gian thực hiện yêu cầu
- Sử dụng CancellationToken để chủ động hủy yêu cầu
- Bắt RpcException và kiểm tra StatusCode để xác định nguyên nhân lỗi
![Kết quả chạy kiểm tra lỗi](CalcGrpc/img/buoc7.png)

## bước 8
- Xây dựng phương thức MultiplicationTable để máy chủ gửi dữ liệu theo luồng
- Sử dụng IServerStreamWriter<TableRow> để gửi từng dòng kết quả
- Sử dụng Task.Delay() để tạo khoảng thời gian giữa các lần gửi
- Máy khách sử dụng ResponseStream.ReadAllAsync() và await foreach để nhận dữ liệu
- Kiểm tra chức năng gửi và nhận bảng cửu chương 7 gồm 10 dòng
![Kết quả cài đặt Server Streaming – gửi bảng cửu chương](CalcGrpc/img/buoc8.png)

## bước 9
- Kiểm tra Deadline 700 ms với Server Streaming, mỗi dòng cách nhau 200 ms
- Máy khách vẫn sử dụng được dữ liệu đã nhận trước khi luồng bị hủy
- Máy chủ ghi log khi phương thức Streaming bị hủy
![Kết quả chạy đồng thời Server và Client](CalcGrpc/img/buoc8-ket-qua-server-client.png)

Kiểm thử | Kết quả mong đợi | Trạng thái
Mở http://localhost:5200 bằng trình duyệt | 400, thông báo endpoint chỉ hỗ trợ HTTP/2 | Đã kiểm tra
Xóa khối Kestrel trong appsettings.json | Lỗi kết nối do cấu hình HTTP/2 không phù hợp | Cần kiểm tra
Tắt máy chủ rồi chạy máy khách | Unavailable, không thể kết nối đến máy chủ | Đã kiểm tra
Thay đổi số thứ tự trường trong file .proto phía Client | Dữ liệu trả về có thể bị giải mã sai | Cần kiểm tra
Đổi tên trường trong .proto nhưng giữ nguyên số thứ tự | Dữ liệu vẫn được truyền đúng | Cần kiểm tra
Gọi MultiplicationTable với Number = 10 | InvalidArgument, thông báo số phải từ 1 đến 9 | Cần kiểm tra  
Đổi RPC Add thành Cong ở phía Server | Lỗi biên dịch CS0115 do không khớp phương thức | Cần kiểm tra

## PHẦN 2. Xây dựng hệ thống nộp bài và chấm điểm bằng gRPC

## bước 1
![Build succeeded, 0 Error(s) ](GrpcSubmissionSystem/img/buoc1.png)

# bước 2. Tạo hợp đồng grading.proto và cấu hình Protobuf
- Tạo file `grading.proto` trong thư mục `Grading.GrpcService/Protos`
- Khai báo dịch vụ `GradingService` với RPC `GradeSubmission`
- Khai báo thông điệp `GradeSubmissionRequest` và `GradeSubmissionReply`
- Cấu hình `GrpcServices="Server"` cho `Grading.GrpcService`
- Cấu hình `GrpcServices="Client"` cho `Submission.GrpcApi` và `Submission.GrpcClient`
- Build Solution thành công, không có lỗi
![Kết quả build](GrpcSubmissionSystem/img/buoc2-build.png)

## bước 3. Xây dựng dịch vụ chấm bài bằng gRPC
- Tạo lớp `GradingService` kế thừa `GradingServiceBase` được sinh từ Protobuf
- Cài đặt RPC `GradeSubmission` để nhận thông tin bài nộp và trả về kết quả chấm điểm
- Giả lập điểm số theo độ dài câu trả lời sau khi loại bỏ khoảng trắng đầu và cuối
- Cấu hình `Program.cs` đăng ký và ánh xạ dịch vụ gRPC
- Cấu hình Kestrel sử dụng HTTP/2
- Khởi chạy dịch vụ thành công tại `http://localhost:5101`
![Dịch vụ Grading chạy thành công](GrpcSubmissionSystem/img/buoc3-running.png)

## Bước 4. Cấu hình Submission.GrpcApi kết nối đến GradingService
- Tạo kênh kết nối gRPC bằng `GrpcChannel.ForAddress(gradingUrl)`
- Đọc địa chỉ dịch vụ chấm bài từ cấu hình `GradingUrl` trong `appsettings.json`
- Đăng ký `GrpcChannel` vào Dependency Injection với vòng đời Singleton
- Đăng ký `GradingServiceClient` vào DI để các endpoint có thể sử dụng khi cần
- Cấu hình API trả về thông báo tại đường dẫn `/`
- Khởi chạy `Submission.GrpcApi` tại `http://localhost:5000`
- Kiểm tra endpoint `/` bằng trình duyệt
![Kết quả kiểm tra bằng trình duyệt](GrpcSubmissionSystem/img/buoc4-browser.png)

## Bước 5. Xây dựng API POST /api/submissions tích hợp gRPC
- Xây dựng endpoint `POST /api/submissions` trong `Submission.GrpcApi`
- Nhận dữ liệu JSON thông qua `SubmitAssignmentRequest`
- Tạo đối tượng `StoredSubmission` với mã bài nộp cố định là `1001`
- Chuyển dữ liệu JSON thành thông điệp Protobuf `GradeSubmissionRequest`
- Gọi RPC `GradeSubmissionAsync()` của `GradingServiceClient` để gửi bài đến dịch vụ chấm điểm
- Thiết lập thời hạn chờ phản hồi gRPC là 3 giây
- Chuyển kết quả chấm điểm thành JSON thông qua `SubmissionResult`
- Xử lý lỗi RPC và trả về HTTP 503 khi dịch vụ chấm bài không phản hồi.
![Kết quả gửi POST và nhận điểm](GrpcSubmissionSystem/img/buoc5-post.png)

## Bước 6. Chạy thử hệ thống với ba cửa sổ PowerShell
- Khởi chạy `Grading.GrpcService` tại cổng 5101
- Khởi chạy `Submission.GrpcApi` tại cổng 5000
- Sử dụng PowerShell gửi yêu cầu POST đến `/api/submissions`
- Kiểm tra kết quả JSON gồm mã bài nộp, điểm, phản hồi và tên dịch vụ chấm
- Kiểm tra log tại Grading.GrpcService để xác nhận lời gọi gRPC đã được thực hiện
- Thử nghiệm các câu trả lời có độ dài khác nhau để kiểm tra quy tắc tính điểm
![Chạy hệ thống với ba cửa sổ Terminal](GrpcSubmissionSystem/img/buoc6.png)

## Bước 7. Đo kích thước dữ liệu JSON và Protobuf
- Xây dựng chương trình gọi trực tiếp `GradingService` thông qua `GrpcChannel`
- Tạo yêu cầu `GradeSubmissionRequest` với cùng dữ liệu bài nộp
- Đo kích thước JSON bằng `JsonSerializer.SerializeToUtf8Bytes()`
- Đo kích thước Protobuf bằng `CalculateSize()` và cộng 5 byte khung gRPC
- Chuyển dữ liệu Protobuf sang chuỗi Hex để quan sát cách mã hóa
- So sánh kích thước yêu cầu và phản hồi giữa JSON và Protobuf
- Sử dụng `Stopwatch` để đo thời gian thực hiện 100 lần gọi REST và gRPC
![So sánh kích thước JSON và Protobuf, thời gian gọi REST và gRPC](GrpcSubmissionSystem/img/buoc7.png)

### Kiểm thử REST API bằng requests.http
file `requests.http` gồm 7 trường hợp:
1. Kiểm tra API bằng GET `/`
2. Nộp bài thành công
3. Nộp bài với câu trả lời ngắn
4. Nộp bài thiếu `answerText`
5. Gửi JSON sai cú pháp
6. Gửi yêu cầu thiếu Content-Type
7. Gửi GET đến endpoint chỉ hỗ trợ POST
Các trường hợp được sử dụng để kiểm tra phản hồi HTTP, khả năng xử lý dữ liệu đầu vào và lỗi của API