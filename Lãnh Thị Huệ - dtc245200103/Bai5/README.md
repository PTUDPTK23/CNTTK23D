# Bài 5 - gRPC

Bài thực hành được chia thành hai solution riêng theo nội dung giáo trình:

- [Phần 2 - CalcGrpc](CalcGrpc/README.md): phép tính unary, server streaming, deadline và cancellation.
- [Phần 3 - GrpcSubmissionSystem](GrpcSubmissionSystem/README.md): REST gateway chuyển JSON thành gRPC/Protobuf, service chấm bài, BT1 lịch sử và các bài mở rộng BT2-BT4.

Mỗi solution có README riêng, lệnh chạy và minh chứng chạy. Phần 3 dùng service gRPC cổng 5101, REST API cổng 5000 và client console; benchmark BT3 mở thêm API ở cổng 5102.

## Chạy bộ kiểm tra 24 ca của Phần 3

Khởi động `Grading.GrpcService` và `Submission.GrpcApi` theo README Phần 3, rồi mở terminal tại thư mục `Bai5` và chạy:

```powershell
dotnet run --project KiemThu/KiemThu.csproj -- http://localhost:5000
```

Bộ kiểm tra xác nhận REST health, chấm và lịch sử BT1, các ngưỡng điểm, dữ liệu thiếu/rỗng, JSON sai và HTTP method/content type.
