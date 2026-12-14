# Bài 5 – Giao tiếp giữa các dịch vụ với gRPC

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
