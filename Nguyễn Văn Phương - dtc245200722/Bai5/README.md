# Bài 5 – Giao tiếp giữa các dịch vụ với gRPC

| Phần | Thư mục | Nội dung |
|---|---|---|
| Phần 2 | [CalcGrpc](CalcGrpc/README.md) | Máy tính gRPC: 4 phép unary, server streaming, lỗi / deadline / hủy |
| Phần 3 | [GrpcSubmissionSystem](GrpcSubmissionSystem/README.md) | EduSubmit: REST :5000 gọi dịch vụ chấm gRPC :5101, đo JSON/Protobuf, BT1 |

Môi trường: .NET SDK 10.0.204, Windows, PowerShell 7. Gói: `Grpc.AspNetCore 2.85.0`, `Google.Protobuf 3.37.0`, `Grpc.Net.Client 2.85.0`, `Grpc.Tools 2.86.0`.

## Trả lời ba câu hỏi đầu giờ

1. **Gọi hàm chấm bài ở máy khác vẫn chỉ một dòng được không?** Được: `await client.GradeSubmissionAsync(req)`. Client stub sinh từ `.proto` lo đóng gói, gửi và mở gói. Nhưng khác gọi hàm cục bộ ở chỗ có thể hỏng (mạng, máy chủ tắt, quá hạn), nên phải bắt `RpcException` và đặt deadline.
2. **Vì sao trình duyệt không gọi thẳng dịch vụ chấm?** Dịch vụ chấm chỉ nói HTTP/2 + Protobuf (gọi bằng HTTP/1.1 thì nhận 400), và đó là API nội bộ, không nên lộ ra ngoài. `Submission.GrpcApi` đứng ở biên, nhận JSON rồi đổi sang gRPC.
3. **JSON hay Protobuf nhỏ hơn?** Protobuf: 79 byte so với 134 byte cho một yêu cầu nộp bài (59%), tính cả phản hồi là 163 so với 261 byte (62%). Lý do là Protobuf không gửi tên trường, chỉ gửi số thứ tự.
