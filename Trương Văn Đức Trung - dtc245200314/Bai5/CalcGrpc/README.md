# CalcGrpc

Máy chủ `CalcGrpcService` chạy HTTP/2 không TLS tại `http://localhost:5200`; client console dùng cùng `calculator.proto` để sinh stub.

## Chạy

Terminal 1:

```powershell
dotnet run --project src/CalcGrpcService --urls http://localhost:5200
```

Terminal 2:

```powershell
dotnet run --project src/CalcGrpcClient -- http://localhost:5200
```

## Hợp đồng và kết quả

`calculator.proto` có bốn RPC unary `Add`, `Subtract`, `Multiply`, `Divide`, cùng RPC server streaming `MultiplicationTable`. `Divide` báo `InvalidArgument` khi chia cho 0; phép streaming kiểm tra số trong khoảng 1–9. Client minh họa deadline quá hạn, cancellation và deadline cắt luồng sau bốn dòng.

Kết quả chạy thật: Add = 30, Subtract = 7, Multiply = 56, Divide = 25; chia 0 và bảng số 10 đều nhận `InvalidArgument`; deadline unary và stream nhận `DeadlineExceeded`; cancellation nhận `Cancelled`. Log: [`calcgrpc-client.txt`](../docs/evidence/calcgrpc-client.txt).

## Phá thử

| Dự đoán trước | Kết quả chạy thật | Giải thích |
|---|---|---|
| Chia cho 0 sẽ bị từ chối bằng lỗi đầu vào | `InvalidArgument - Khong the chia cho 0.` | Service ném `RpcException` với mã phù hợp |
| Yêu cầu bảng cửu chương số 10 sẽ bị từ chối | `InvalidArgument - So phai tu 1 den 9.` | Service kiểm tra miền giá trị trước khi stream |
| Deadline unary đã ở quá khứ sẽ hết hạn | `DeadlineExceeded` | Deadline được truyền theo lời gọi gRPC |
| Deadline 700 ms khi mỗi dòng chờ 200 ms sẽ cắt luồng | Nhận 4 dòng rồi `DeadlineExceeded` | Các dòng đã nhận vẫn được client giữ lại |
