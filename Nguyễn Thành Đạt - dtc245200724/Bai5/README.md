# Bài 5 — gRPC

**Nguyễn Thành Đạt — dtc245200724**

Bài gồm [CalcGrpc](CalcGrpc/README.md) để thực hành gọi unary và server streaming, cùng [EduSubmit gRPC](GrpcSubmissionSystem/README.md) để nối API REST với dịch vụ chấm nội bộ. Các hợp đồng Protobuf bám theo bài giảng Bài 5.

## Build

Cài .NET 10 SDK. Từ thư mục `Bai5` hoặc `bai5`, chạy:

```powershell
dotnet build CalcGrpc/CalcGrpc.slnx
dotnet build GrpcSubmissionSystem/GrpcSubmissionSystem.slnx
```

## Ba câu hỏi đầu giờ

1. **Có thể gọi hàm chấm ở máy khác bằng một dòng không?** Có thể dùng `await grading.GradeSubmissionAsync(...)` thông qua stub được sinh từ `.proto`. Vì đây là lời gọi mạng, bên gọi vẫn cần deadline và xử lý ngoại lệ RPC.
2. **Vì sao trình duyệt đi qua API nộp bài?** REST nhận JSON và kiểm tra yêu cầu bên ngoài. API gọi Grading qua HTTP/2 và Protobuf ở phía nội bộ, sau đó trả điểm về dưới dạng JSON.
3. **JSON hay Protobuf nhỏ hơn?** Trong phép đo ở [EduSubmit](GrpcSubmissionSystem/README.md), Protobuf nhỏ hơn khi mã hóa cùng thông điệp vì truyền số thứ tự trường. Số đo chỉ tính nội dung và khung gRPC, không đo độ trễ hay toàn bộ lưu lượng HTTP/2.
