## Bài 5

- **Họ tên:** Hà Yến Giang
- **MSSV:** DTC245200643
- **Lớp:** CNTT K23D

## bước 1
![Build succeeded, 0 Error(s) ](img/buoc1-build.png)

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
![Kết quả build và mã C# được sinh](img/buoc3.png)

## bước 4
Tạo lớp CalculatorService kế thừa Calculator.CalculatorBase
Ghi đè 4 phương thức Add, Subtract, Multiply và Divide
Sử dụng Task.FromResult để trả kết quả
Sử dụng RpcException với StatusCode.InvalidArgument để xử lý lỗi chia cho 0
Chạy dotnet build kiểm tra mã nguồn
![Kết quả build](img/buoc4.png)

## bước 5
- Đăng ký dịch vụ gRPC bằng `builder.Services.AddGrpc()`
- Ánh xạ `CalculatorService` bằng `app.MapGrpcService<CalculatorService>()`
- Tạo endpoint GET `/` giới thiệu dịch vụ
- Cấu hình Kestrel sử dụng giao thức HTTP/2 trong `appsettings.json`
- HTTP/2 là giao thức cần thiết cho giao tiếp gRPC
![Cấu hình Program.cs](img/buoc5-program.png)

## bước 6
- Tạo kênh kết nối tới máy chủ bằng `GrpcChannel.ForAddress()`
- Khởi tạo `CalculatorClient` từ mã được sinh bởi file `.proto`
- Gọi hai thủ tục `AddAsync()` và `MultiplyAsync()`
- Các lời gọi mạng sử dụng bất đồng bộ với hậu tố `Async`
- Không cần tự chuyển đổi dữ liệu JSON hoặc viết URL cho từng thủ tục
![Kết quả chạy máy khách và máy chủ](img/buoc6.png)

## bước 7
- Xử lý lỗi InvalidArgument khi thực hiện phép chia cho 0
- Sử dụng Deadline để giới hạn thời gian thực hiện yêu cầu
- Sử dụng CancellationToken để chủ động hủy yêu cầu
- Bắt RpcException và kiểm tra StatusCode để xác định nguyên nhân lỗi
![Kết quả chạy kiểm tra lỗi](img/buoc7.png)

## bước 8
- Xây dựng phương thức MultiplicationTable để máy chủ gửi dữ liệu theo luồng
- Sử dụng IServerStreamWriter<TableRow> để gửi từng dòng kết quả
- Sử dụng Task.Delay() để tạo khoảng thời gian giữa các lần gửi
- Máy khách sử dụng ResponseStream.ReadAllAsync() và await foreach để nhận dữ liệu
- Kiểm tra chức năng gửi và nhận bảng cửu chương 7 gồm 10 dòng
![Kết quả cài đặt Server Streaming – gửi bảng cửu chương](img/buoc8.png)

## bước 9
- Kiểm tra Deadline 700 ms với Server Streaming, mỗi dòng cách nhau 200 ms
- Máy khách vẫn sử dụng được dữ liệu đã nhận trước khi luồng bị hủy
- Máy chủ ghi log khi phương thức Streaming bị hủy
![Kết quả chạy đồng thời Server và Client](img/buoc8-ket-qua-server-client.png)

Kiểm thử | Kết quả mong đợi | Trạng thái
Mở http://localhost:5200 bằng trình duyệt | 400, thông báo endpoint chỉ hỗ trợ HTTP/2 | Đã kiểm tra
Xóa khối Kestrel trong appsettings.json | Lỗi kết nối do cấu hình HTTP/2 không phù hợp | Cần kiểm tra
Tắt máy chủ rồi chạy máy khách | Unavailable, không thể kết nối đến máy chủ | Đã kiểm tra
Thay đổi số thứ tự trường trong file .proto phía Client | Dữ liệu trả về có thể bị giải mã sai | Cần kiểm tra
Đổi tên trường trong .proto nhưng giữ nguyên số thứ tự | Dữ liệu vẫn được truyền đúng | Cần kiểm tra
Gọi MultiplicationTable với Number = 10 | InvalidArgument, thông báo số phải từ 1 đến 9 | Cần kiểm tra  
Đổi RPC Add thành Cong ở phía Server | Lỗi biên dịch CS0115 do không khớp phương thức | Cần kiểm tra