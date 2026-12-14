# Bài 5 – Giao tiếp giữa các dịch vụ với gRPC

## CalcGrpc – Bước 1

Tạo solution `CalcGrpc.slnx` với hai project .NET 10. `CalcGrpcService` dùng mẫu ASP.NET Core Empty và gói `Grpc.AspNetCore` 2.85.0. `CalcGrpcClient` là ứng dụng console, dùng `Google.Protobuf` 3.36.2, `Grpc.Net.Client` 2.85.0 và `Grpc.Tools` 2.86.0.

Chạy `dotnet build CalcGrpc.slnx --nologo` trong thư mục `CalcGrpc`. Cả hai project build thành công, 0 lỗi.

![CalcGrpc Bước 1 – Kết quả build trong CMD](docs/calcgrpc-buoc1-build.png)
