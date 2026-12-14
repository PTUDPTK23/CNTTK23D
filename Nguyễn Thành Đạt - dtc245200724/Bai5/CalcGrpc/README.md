# CalcGrpc

## Chạy máy chủ và máy khách

Mở hai terminal trong thư mục `CalcGrpc`. Đợi máy chủ hiện `Now listening on` rồi chạy máy khách.

```powershell
# Terminal 1
dotnet run --project src/CalcGrpcService --urls http://localhost:5200

# Terminal 2
dotnet run --project src/CalcGrpcClient -- http://localhost:5200
```

## Các bước thực hiện

1. Tạo solution với một project ASP.NET Core và một project console.
2. Khai báo bốn phép tính, bảng nhân, căn bậc hai và đếm ngược trong [calculator.proto](src/CalcGrpcService/Protos/calculator.proto).
3. Cấu hình `GrpcServices="Server"` để sinh lớp cơ sở cho dịch vụ và `GrpcServices="Client"` để sinh stub. Cả hai cấu hình trỏ về cùng một tệp hợp đồng.
4. Viết [CalculatorEndpoint](src/CalcGrpcService/CalculatorEndpoint.cs). Chia cho 0, căn của số âm và tham số bảng nhân không hợp lệ trả `InvalidArgument`.
5. Đăng ký `AddGrpc`, ánh xạ handler và cấu hình Kestrel chạy HTTP/2 trên cổng 5200.
6. Tạo kênh và gọi unary từ [máy khách console](src/CalcGrpcClient/Program.cs).
7. Gửi yêu cầu có deadline trong quá khứ và yêu cầu có token đã hủy để kiểm tra mã lỗi.
8. Dùng `await foreach` đọc từng dòng của bảng nhân 7. Đặt deadline 700 ms cho bảng nhân 9 và 2,5 giây cho luồng đếm ngược.

## Kết quả chạy

Xem [nhật ký máy khách và các ca lỗi](ket-qua.txt). Bảng nhân 7 trả đủ 10 dòng. Khi cắt luồng bằng deadline, máy khách nhận một phần kết quả rồi nhận `DeadlineExceeded`; token ở máy chủ cho phép dừng phần còn lại.

Với yêu cầu `Sqrt` chưa override, mã dự kiến là `Unimplemented`. Hủy khi đang đọc luồng cho `Cancelled`. Ngoại lệ thường từ handler được gRPC chuyển thành `Unknown`. Khi máy chủ tắt, cuộc gọi không kết nối được và nhận `Unavailable`.
