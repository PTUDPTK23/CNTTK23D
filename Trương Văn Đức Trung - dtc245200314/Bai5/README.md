# Bài 5 - gRPC

## Nội dung

- [`CalcGrpc`](CalcGrpc/README.md): bốn phép toán unary, lỗi gRPC, deadline, cancellation và server streaming.
- [`EduSubmit`](EduSubmit/GrpcSubmissionSystem/README.md): REST gateway ở cổng 5000 gọi grading service bằng gRPC/HTTP2 ở cổng 5101; BT1 `GetSubmissionHistory`.
- [`KiemThu/KichBanTest.cs`](KiemThu/KichBanTest.cs): 24 kiểm tra HTTP cho API nộp bài.

## Kiểm tra đã chạy

- `CalcGrpc.slnx`: build thành công, 0 warning, 0 error.
- `GrpcSubmissionSystem.slnx`: build thành công, 0 warning, 0 error.
- `dotnet run .\KichBanTest.cs` trong thư mục `KiemThu`: 24/24 đạt.
- JSON request mẫu: 134 byte; Protobuf payload cộng khung gRPC 5 byte: 79 byte.

Log stdout thật nằm trong [`docs/evidence`](docs/evidence/). Máy hiện không có Visual Studio/VS Code để chụp giao diện hai cửa sổ theo slide; thư mục evidence có log văn bản chạy thực tế, chưa có ảnh chụp màn hình.
