# CalcGrpc — Bài 5

**Đinh Hà Ngọc Minh · dtc245200843**

## Cách chạy

Mở terminal trong thư mục `CalcGrpc`. Cần .NET SDK 10.

```powershell
dotnet build CalcGrpc.slnx
```

Mở hai terminal. Chạy máy chủ trước, rồi chạy máy khách.

```powershell
# Terminal 1
dotnet run --project src/CalcGrpcService
# Terminal 2
dotnet run --project src/CalcGrpcClient -- http://localhost:5200
```

### Các bước thực hiện

1. Tạo solution và hai project ASP.NET Core, console.
2. Viết [calculator.proto](src/CalcGrpcService/Protos/calculator.proto) với bốn phép tính unary và luồng bảng nhân. Thêm `Sqrt` và `Countdown`.
3. Khai báo `Protobuf` ở hai project để build sinh lớp cơ sở và client stub.
4. Viết `CalculatorService` và báo `InvalidArgument` cho chia 0 hoặc tham số ngoài phạm vi.
5. Đăng ký `AddGrpc`, ánh xạ dịch vụ và đặt cổng 5200 dùng HTTP/2.
6. Tạo `GrpcChannel`, tạo client stub và gọi các phép tính.
7. Thử deadline đã hết, hủy lời gọi và kiểm tra mã lỗi.
8. Đọc bảng nhân và luồng đếm ngược bằng `await foreach`. Đặt deadline để thử dừng giữa luồng.

### Kết quả chạy

![Kết quả CalcGrpc chạy thật, gồm bốn phép tính, bảng nhân 7 và mã lỗi gRPC](anh/ket-qua-calcgrpc.jpg)

Cả hai project CalcGrpc build với 0 lỗi, 0 cảnh báo. Trích kết quả:

```text
Add(10, 20) = 30
Subtract(10, 3) = 7
Multiply(7, 8) = 56
Divide(100, 4) = 25
Sqrt(16) = 4
Sqrt(-4) -> InvalidArgument
Divide(10, 0) -> InvalidArgument
Deadline qua khu -> DeadlineExceeded
Huy Add -> Cancelled
Bang nhan 7: nhan du 10 dong, dong cuoi 7 x 10 = 70
Bang 9 voi deadline 700 ms: nhan 4 dong, sau do DeadlineExceeded
Countdown(5): nhan 5, 4, 3, sau do DeadlineExceeded
```

### Luyện tập mã lỗi

| Tình huống | Mã dự kiến |
| --- | --- |
| Có `Sqrt` trong hợp đồng nhưng máy chủ chưa override | `Unimplemented` |
| Hủy `Countdown(5)` sau 100 ms | `Cancelled` |
| Handler ném exception thường | `Unknown` |
| Máy chủ đang tắt | `Unavailable` |

### Thí nghiệm

| Thao tác | Dự đoán | Kết quả thực tế | Giải thích |
| --- | --- | --- | --- |
| CalcGrpc chia cho 0 | `InvalidArgument` | `InvalidArgument` | Máy chủ kiểm tra mẫu số trước khi chia. |
| Đọc bảng 9, delay 200 ms và deadline 700 ms | Có một số dòng rồi `DeadlineExceeded` | Luồng dừng giữa chừng với `DeadlineExceeded` | Máy chủ gửi từng phần tử và tôn trọng hủy khi hết deadline. |
| Gửi HTTP/1.1 đến cổng CalcGrpc | HTTP 400 | HTTP 400 | Điểm cuối chỉ nhận HTTP/2. |
| Tắt CalcGrpc rồi gọi máy khách | `Unavailable` | `Unavailable` | Không có máy chủ gRPC lắng nghe tại địa chỉ đã cấu hình. |
