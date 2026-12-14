# Bài 5 gRPC – Trả lời ba câu hỏi đầu giờ

## 1. Gọi hàm ở máy khác vẫn chỉ một dòng?

Có. Máy khách có thể gọi `await gradingClient.GradeSubmissionAsync(request)`. Client stub sinh từ `grading.proto` đóng gói yêu cầu thành Protobuf, gửi yêu cầu qua mạng và giải mã phản hồi. Trong EduSubmit, API đặt deadline 3 giây cho lời gọi và bắt `RpcException` để xử lý lỗi gRPC.

## 2. Vì sao trình duyệt không gọi thẳng dịch vụ chấm?

`Grading.GrpcService` là dịch vụ nội bộ ở cổng `5101`, nhận lời gọi gRPC qua HTTP/2 với dữ liệu Protobuf. Khi gửi yêu cầu HTTP/1.1 đến cổng đó, máy chủ trả `400 Bad Request` vì endpoint chỉ hỗ trợ HTTP/2. Trình duyệt gửi JSON đến `POST /api/submissions` ở cổng `5000`. `Submission.GrpcApi` chuyển yêu cầu sang gRPC, gọi dịch vụ chấm và trả kết quả về JSON.

## 3. JSON hay Protobuf nhỏ hơn, bao nhiêu?

Với yêu cầu mẫu của EduSubmit, JSON chiếm **134 byte**, còn Protobuf chiếm **79 byte** khi tính cả 5 byte khung gRPC. Con số 79 byte bằng khoảng **59%** kích thước JSON. Protobuf dùng số thứ tự trường nên tiết kiệm phần dung lượng dành cho tên trường.

Trong phép đo tham khảo của bài giảng với 100 lần gọi, tính cả dữ liệu trên kết nối, gRPC dùng **43.500 byte** so với **53.584 byte** của REST, tức khoảng **81%**. Bảng đo yêu cầu và phản hồi của bài nằm trong [README EduSubmit](GrpcSubmissionSystem/README.md#bước-7--gọi-grpc-trực-tiếp).
