# Bài 5 — gRPC

**Sinh viên:** Trần Văn Thưởng — **MSSV:** dtc245200499

Bài gồm hai solution độc lập theo hướng dẫn: `CalcGrpc` và `GrpcSubmissionSystem`.

## 1. CalcGrpc

`CalcGrpc.slnx` có máy chủ `CalcGrpcService` và máy khách `CalcGrpcClient`. Hợp đồng duy nhất `src/CalcGrpcService/Protos/calculator.proto` sinh stub cho hai phía. Server dùng ASP.NET Core gRPC trên HTTP/2, địa chỉ mặc định `http://localhost:5200`.

Các RPC unary gồm `Add`, `Subtract`, `Multiply`, `Divide`, `Sqrt`; chia cho 0 và căn bậc hai số âm trả `InvalidArgument`. `MultiplicationTable` là server streaming. `Countdown` là server streaming có khoảng nghỉ giữa các số, dùng để quan sát deadline và cancellation. Client chạy ví dụ hợp lệ, lỗi, deadline quá hạn, hủy yêu cầu và nhận stream.

Chạy trong hai terminal:

```powershell
dotnet run --project src/CalcGrpcService --urls http://localhost:5200
dotnet run --project src/CalcGrpcClient
```

## 2. GrpcSubmissionSystem

`GrpcSubmissionSystem.slnx` có ba project:

- `Grading.GrpcService`: gRPC nội bộ tại `http://localhost:5101`, chấm bài và lưu lịch sử trong bộ nhớ.
- `Submission.GrpcApi`: REST bên ngoài tại `http://localhost:5000`, dùng một `GrpcChannel` singleton để gọi dịch vụ chấm. Deadline là 3 giây; lỗi RPC trả HTTP 503.
- `Submission.GrpcClient`: gọi trực tiếp gRPC, đọc lịch sử và so sánh kích thước thông điệp JSON/Protobuf.

Hợp đồng `grading.proto` sinh code phía server và hai client. Điểm theo độ dài câu trả lời sau khi trim: từ 80 ký tự được 10; từ 40 được 8; từ 12 được 6; ngắn hơn được 3. Lịch sử hiện là in-memory nên được làm mới khi dừng server.

Chạy lần lượt trong ba terminal từ thư mục `GrpcSubmissionSystem`:

```powershell
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000
dotnet run --project src/Submission.GrpcClient
```

Có thể gửi các request trong `requests.http`. API nhận JSON và gRPC dùng Protobuf để giao tiếp giữa các dịch vụ; client gRPC trực tiếp cho thấy cả hai payload theo cùng một phép đo serialize của ví dụ.

### Kích thước payload đo được

Đo trên một request grade và response grade trong lần chạy local:

| Nội dung | JSON | Protobuf | Chênh lệch |
|---|---:|---:|---:|
| Request | 134 byte | 79 byte | Protobuf ít hơn 55 byte (~41.0%) |
| Response | 113 byte | 70 byte | Protobuf ít hơn 43 byte (~38.1%) |
| Tổng hai chiều | 247 byte | 149 byte | Protobuf ít hơn 98 byte (~39.7%) |

Đây là kích thước phần thân serialize của đúng dữ liệu mẫu, không gồm HTTP headers, framing, TLS hay metadata. Kết quả thay đổi theo nội dung chuỗi và cách serialize.

## 3. Trả lời câu hỏi thiết kế

1. **Vì sao dùng `.proto`?** Đây là hợp đồng có kiểu dữ liệu và số field ổn định; `protoc` sinh message cùng client/server stub cho ngôn ngữ được hỗ trợ, giảm lỗi do hai phía tự viết kiểu không khớp.
2. **`GrpcServices="Server"` và `GrpcServices="Client"` khác gì?** `Server` sinh base class để hiện thực RPC; `Client` sinh stub để gọi RPC. Project server và mỗi project client đặt đúng vai trò trong file `.csproj`.
3. **JSON và Protobuf khác gì trong phép đo?** JSON dễ đọc nhưng lặp tên field và dùng biểu diễn văn bản. Protobuf mã hóa theo field number và kiểu dữ liệu nên payload mẫu nhỏ hơn. Đoạn mã demo so sánh bytes của nội dung serialize, không khẳng định mọi payload luôn có cùng tỷ lệ.
4. **Ranh giới REST/gRPC nằm ở đâu?** REST là giao diện bên ngoài cho client HTTP/JSON; `Submission.GrpcApi` chuyển dữ liệu sang lời gọi gRPC/Protobuf nội bộ tới `Grading.GrpcService`. Client gRPC minh họa có thể gọi service nội bộ trực tiếp.
5. **Deadline và cancellation giải quyết gì?** Deadline giới hạn thời gian chờ cho một RPC; cancellation dừng công việc khi caller bỏ yêu cầu. Hai hành vi được minh họa độc lập trong CalcGrpc, còn API đặt deadline và chuyển `RequestAborted` xuống gRPC.

## 4. Bảng phá thử và quan sát

| Thao tác | Dự đoán | Kết quả chạy | Giải thích |
|---|---|---|---|
| Gửi câu trả lời trên 80 ký tự qua REST | HTTP 200, 10 điểm | HTTP 200, score 10, grader `Grading.GrpcService` | REST API gọi unary gRPC và trả reply |
| Gửi câu trả lời rất ngắn | HTTP 200, 3 điểm | HTTP 200, score 3 | Service áp dụng ngưỡng điểm thấp nhất |
| Bỏ `answerText` | HTTP 400 | HTTP 400 | Request đầu vào thiếu trường bắt buộc |
| Gửi JSON sai định dạng | HTTP 400 | HTTP 400 | Bộ đọc JSON từ chối request trước khi gọi gRPC |
| Gọi GET vào endpoint chỉ nhận POST | HTTP 405 | HTTP 405 | Method không khớp route |
| Bỏ Content-Type JSON | HTTP 415 | HTTP 415 | API không nhận định dạng body này |
| Dừng grading service rồi gửi POST | HTTP 503 | API ánh xạ lỗi RPC thành HTTP 503 | REST gateway báo dịch vụ phụ thuộc chưa sẵn sàng |
| Chia cho 0 / căn số âm trong CalcGrpc | gRPC `InvalidArgument` | Client bắt được `InvalidArgument` | Server trả status có chủ đích thay vì kết quả sai |
| Đặt deadline countdown 2.5 giây | Stream dừng sau vài tick | Client nhận 5, 4, 3 rồi `DeadlineExceeded` | Deadline kết thúc lời gọi đang chạy |

## 5. Build và kiểm tra

Từ thư mục `Bai5`:

```powershell
dotnet build CalcGrpc/CalcGrpc.slnx
dotnet build GrpcSubmissionSystem/GrpcSubmissionSystem.slnx
```

Hai solution đã build không có cảnh báo hoặc lỗi. Đã chạy client CalcGrpc, client gRPC trực tiếp, API REST với request hợp lệ và các trường hợp HTTP lỗi nêu trên. Lịch sử và phép đo được xác nhận ở lần chạy local ngày 14/12/2026.

## 6. Commit theo tiến trình

Lịch sử nhánh ghi các mốc tạo solution, khai báo proto, hiện thực RPC, cấu hình HTTP/2, deadline/cancellation/streaming và các phần tiếp theo của Grading, API, client, request mẫu, README. Thư mục `bin/` và `obj/` không được đưa vào PR.
