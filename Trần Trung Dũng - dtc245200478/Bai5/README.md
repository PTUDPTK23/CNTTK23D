# Bài 5 - Giao tiếp giữa các dịch vụ với gRPC

Bài nộp gồm hai solution độc lập: `CalcGrpc` minh họa unary, lỗi, deadline, hủy và server streaming; `GrpcSubmissionSystem` nối API REST bên ngoài với dịch vụ chấm gRPC nội bộ. Các project dùng .NET 10 và phiên bản gói theo giáo trình.

## Build

Chạy từ thư mục `Bai5`:

```powershell
dotnet build .\CalcGrpc\CalcGrpc.slnx
dotnet build .\GrpcSubmissionSystem\GrpcSubmissionSystem.slnx
```

## CalcGrpc

`calculator.proto` là hợp đồng dùng chung. Máy chủ lắng nghe HTTP/2 không TLS ở cổng 5200; client gọi `Add`, `Subtract`, `Multiply`, `Divide` và `MultiplicationTable`.

Terminal 1:

```powershell
dotnet run --project .\CalcGrpc\src\CalcGrpcService --urls http://localhost:5200
```

Terminal 2:

```powershell
dotnet run --project .\CalcGrpc\src\CalcGrpcClient -- http://localhost:5200
```

Client minh họa `InvalidArgument` khi chia cho 0, `DeadlineExceeded`, `Cancelled`, 10 dòng của bảng cửu chương và một luồng bị ngắt sau 4 dòng bởi deadline 700 ms. Chi tiết nằm trong [CalcGrpc/README.md](./CalcGrpc/README.md).

## EduSubmit gRPC

```mermaid
flowchart LR
  C[Máy khách] -->|REST / JSON| A[Submission.GrpcApi :5000]
  A -->|gRPC / Protobuf, HTTP/2| G[Grading.GrpcService :5101]
```

Terminal 1 - dịch vụ gRPC (HTTP/2):

```powershell
dotnet run --project .\GrpcSubmissionSystem\src\Grading.GrpcService --urls http://localhost:5101
```

Terminal 2 - API REST:

```powershell
dotnet run --project .\GrpcSubmissionSystem\src\Submission.GrpcApi --urls http://localhost:5000
```

Terminal 3 - gửi các request trong [GrpcSubmissionSystem/requests.http](./GrpcSubmissionSystem/requests.http), hoặc gọi dịch vụ gRPC trực tiếp:

```powershell
dotnet run --project .\GrpcSubmissionSystem\src\Submission.GrpcClient -- grade http://localhost:5101
```

### BT1 - GetSubmissionHistory

`GetSubmissionHistory` là unary và giữ chính xác package, tên thủ tục, tên trường cùng số thứ tự từ đề bài. Nó trả về các `GradeRecord` của một `student_id`; `student_id` rỗng trả `InvalidArgument`. Dữ liệu mẫu được giữ trong bộ nhớ của dịch vụ chấm, nên mất khi khởi động lại.

```powershell
dotnet run --project .\GrpcSubmissionSystem\src\Submission.GrpcClient -- history SV001 http://localhost:5101
```

### BT2 - WatchSubmissions

`WatchSubmissions` đăng ký một luồng theo dõi theo `student_id`. Mỗi lần có bài mới được chấm cho đúng sinh viên, server đẩy một `GradeRecord` vào luồng. Khi nhấn Ctrl+C ở client, token hủy kết thúc lời gọi và server gỡ subscriber.

Terminal 3:

```powershell
dotnet run --project .\GrpcSubmissionSystem\src\Submission.GrpcClient -- watch SV001 http://localhost:5101
```

Trong terminal khác, gửi request có `studentId: "SV001"` từ `requests.http`. Log `[luong]` ở client và server cho thấy sự kiện được đẩy sau khi lời gọi đã bắt đầu. Khi gỡ lỗi streaming, lỗi hoặc hủy có thể xuất hiện giữa luồng; các thông điệp client đã nhận trước đó vẫn đọc được.

### BT3 - so sánh REST và gRPC

`POST /api/grading` chấm trực tiếp bằng cùng `GradingRules` để làm đường REST đối chiếu. Dùng máy chủ REST ở cổng 5000 và dịch vụ gRPC ở cổng 5101:

```powershell
dotnet run --project .\GrpcSubmissionSystem\src\Submission.GrpcClient -- benchmark http://localhost:5000 http://localhost:5101
```

Client làm ấm mỗi kết nối một lần, sau đó đo 100 request tuần tự. `ConnectCallback` bọc `NetworkStream` để đếm byte đọc/ghi trên socket TCP; số đo gồm header, khung giao thức, request và response, không dùng TLS. Số đo nội dung của payload mẫu:

| Phần | JSON | Protobuf | Khung gRPC |
|---|---:|---:|---:|
| Request | 134 byte | 74 byte | 79 byte (thêm tiền tố 5 byte) |
| Response | 127 byte | 79 byte | 84 byte (thêm tiền tố 5 byte) |

Một lần chạy 100 request trên máy này:

| Giao thức | Gửi | Nhận | Tổng socket | Thời gian |
|---|---:|---:|---:|---:|
| REST | 23.900 byte | 28.600 byte | 52.500 byte | 28,2 ms |
| gRPC | 32.390 byte | 11.651 byte | 44.041 byte | 61,7 ms |

Ba lần chạy tuần tự giữ cùng số byte; thời gian quan sát được lần lượt là REST 28,2 / 24,5 / 24,8 ms và gRPC 61,7 / 42,1 / 39,0 ms. Byte gRPC có thể chênh vài chục byte do khung điều khiển HTTP/2. Trong mẫu nhỏ này, gRPC dùng khoảng 84% tổng byte REST nhưng gửi nhiều byte hơn ở chiều request và chậm hơn trên loopback. Payload Protobuf gọn hơn không có nghĩa gRPC luôn nhanh hơn; header, frame, máy chủ, mạng và kích thước thông điệp đều ảnh hưởng.

### BT4 - NotificationService

Hợp đồng thiết kế ở [design/notification.proto](./GrpcSubmissionSystem/design/notification.proto). `SendNotification` là unary để bên gửi nhận `notification_id` và xác nhận đã nhận; `WatchNotifications` là server streaming để client đăng ký một lần rồi nhận nhiều sự kiện. Enum có giá trị 0 `UNSPECIFIED` theo quy ước proto3. File này là thiết kế, chưa được biên dịch vào solution.

## Năm câu hỏi thiết kế gRPC

1. **Ranh giới:** máy khách bên ngoài gọi REST ở cổng 5000; `Submission.GrpcApi` gọi `Grading.GrpcService` bên trong và phải chờ điểm để trả kết quả.
2. **Thủ tục:** `GradeSubmission` và `GetSubmissionHistory` là unary; `WatchSubmissions` là server streaming.
3. **Thông điệp:** `grading.proto` định nghĩa request, reply, lịch sử và `GradeRecord`; số thứ tự trường là định danh trên dây, không đổi số đã dùng.
4. **Lỗi và thời gian:** dữ liệu sai trả `InvalidArgument`; REST trả 400 cho request sai, 503 nếu lời gọi gRPC thất bại hoặc quá deadline. API đặt deadline 3 giây.
5. **Kết nối:** API đọc `GradingUrl` từ `appsettings.json`; một tệp `grading.proto` ở project dịch vụ chấm được chia sẻ khi build cả hai client.

`GrpcServices="Server"` sinh `GradingServiceBase` để máy chủ kế thừa; `GrpcServices="Client"` sinh `GradingServiceClient` cho API và console. Máy chủ đăng ký bằng `AddGrpc`/`MapGrpcService`; client tạo `GrpcChannel` và stub. Kestrel của dịch vụ gRPC đặt `Protocols` thành `Http2` vì endpoint không TLS.

## Phá thử đã chạy

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| Thiếu `answerText` trong REST | 400 | 400, `answerText la truong bat buoc.` | API kiểm tra trường trước khi chuyển sang Protobuf. |
| Gửi JSON hỏng | 400 | 400, `JSON khong hop le.` | API đọc JSON rõ ràng và trả lỗi gọn. |
| Dừng dịch vụ chấm rồi nộp bài | 503 | 503 sau khoảng 3 giây, gRPC `DeadlineExceeded` | Deadline hết hạn được đổi thành lỗi 503 ở biên REST. |
| Gửi HTTP/1.1 tới `:5101` | 400 | 400, `An HTTP/1.x request was sent to an HTTP/2 only endpoint.` | Dịch vụ gRPC chỉ nhận HTTP/2. |
| Chia `10 / 0` trong CalcGrpc | `InvalidArgument` | `InvalidArgument: Khong the chia cho 0.` | Lỗi nghiệp vụ được trả bằng `RpcException`. |
| Bảng 9 với deadline 700 ms, mỗi dòng 200 ms | `DeadlineExceeded` giữa luồng | Nhận 4 dòng rồi `DeadlineExceeded` | Client giữ các dòng đã nhận; server dừng chờ bằng cancellation token. |

`Bai5/.gitignore` loại `bin/` và `obj/` khỏi bài nộp.
