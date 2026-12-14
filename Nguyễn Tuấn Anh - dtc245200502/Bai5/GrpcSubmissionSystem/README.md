# EduSubmit gRPC – Bài 5
Bai5 - dtc245200502 - Nguyễn Tuấn Anh
## Chạy bài

### Cách chạy

```powershell
# CalcGrpc: 2 cửa sổ, đứng trong Bai5/CalcGrpc
dotnet run --project src/CalcGrpcService --urls http://localhost:5200
dotnet run --project src/CalcGrpcClient -- http://localhost:5200

# EduSubmit: 3 cửa sổ, đứng trong Bai5/GrpcSubmissionSystem
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101    # cửa sổ 1: dịch vụ chấm (gRPC)
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000      # cửa sổ 2: API nộp bài (REST)
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101       # cửa sổ 3: gọi gRPC trực tiếp, đo byte JSON/Protobuf
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101 SV001 # BT1: xem lịch sử nộp bài của SV001
```

---
```

API nhận JSON ở cổng `5000`, dùng client sinh từ `grading.proto` để gọi dịch vụ chấm qua gRPC ở cổng `5101`, rồi trả điểm bằng JSON.

## Thiết kế gRPC (5 câu hỏi)

1. **Ranh giới:** `Submission.GrpcApi` đứng ở biên ngoài nhận yêu cầu REST/JSON từ máy khách, sau đó gọi nội bộ sang `Grading.GrpcService` qua gRPC. Vì người nộp bài cần nhận điểm ngay trong phản hồi nên chọn RPC đồng bộ về logic (`await`).
2. **Thủ tục:** Dùng tên động từ theo kiểu thủ tục gồm `GradeSubmission` (unary, chấm một bài nộp) và `GetSubmissionHistory` (unary, lấy lịch sử các bài đã chấm của một sinh viên).
3. **Thông điệp:**
   - `GradeSubmissionRequest`: `submission_id = 1`, `assignment_id = 2`, `student_id = 3`, `answer_text = 4`.
   - `GradeSubmissionReply`: `submission_id = 1`, `score = 2`, `feedback = 3`, `grader = 4`.
   - `HistoryRequest` (`student_id = 1`), `HistoryReply` (`student_id = 1`, `repeated GradeRecord records = 2`), và `GradeRecord` (`submission_id = 1`, `assignment_id = 2`, `student_id = 3`, `score = 4`, `feedback = 5`, `graded_at = 6`).
   - Số thứ tự trường là định danh nhị phân trên dây nên giữ cố định giữa hai phía.
4. **Lỗi và thời gian:** Mọi lời gọi gRPC đều đặt `deadline` 3 giây. Dữ liệu đầu vào thiếu `studentId` hoặc `answerText` bị API chặn và trả `400`; phía gRPC trả `InvalidArgument` nếu `student_id` trống khi xem lịch sử. Khi dịch vụ chấm tắt hoặc quá hạn, API bắt `RpcException` và trả `503` thay vì để lỗi `500`.
5. **Kết nối:** `Submission.GrpcApi` đọc địa chỉ dịch vụ chấm từ cấu hình `GradingUrl` (`http://localhost:5101`), đăng ký `GrpcChannel` và `GradingServiceClient` dạng `Singleton` trong DI. Tệp hợp đồng duy nhất đặt tại `src/Grading.GrpcService/Protos/grading.proto` để cả ba project dùng chung.

## Vai trò `GrpcServices="Server"` và `GrpcServices="Client"`

Cả hệ thống chỉ dùng một tệp `grading.proto`, công cụ `Grpc.Tools` tự sinh mã C# vào thư mục `obj/` mỗi khi build:
- `Grading.GrpcService` khai báo `GrpcServices="Server"` để sinh các lớp message và lớp cơ sở `GradingService.GradingServiceBase` cho dịch vụ chấm kế thừa và ghi đè (`override`).
- `Submission.GrpcApi` và `Submission.GrpcClient` trỏ tới cùng tệp `.proto` với `GrpcServices="Client"` để sinh các lớp message và client stub `GradingService.GradingServiceClient` dùng để gọi từ xa (không sinh lớp `Base`).
- Nhờ dùng chung hợp đồng, nếu đổi tên hoặc kiểu trong `.proto` mà một bên chưa cập nhật thì lỗi sẽ lộ ngay lúc biên dịch.

## API hướng máy khách (bên ngoài) và API nội bộ (bên trong)

- **API hướng máy khách (`Submission.GrpcApi`, cổng `5000`):** Dùng REST + JSON qua HTTP/1.1 hoặc HTTP/2 để trình duyệt, ứng dụng di động, PowerShell hoặc REST Client gọi dễ dàng, dữ liệu dạng văn bản dễ đọc và dễ gỡ lỗi.
- **API nội bộ (`Grading.GrpcService`, cổng `5101`):** Dùng gRPC (HTTP/2 + Protobuf nhị phân) cho giao tiếp giữa các dịch vụ phía sau. Trình duyệt không gọi thẳng cổng `5101` vì dịch vụ chỉ chấp nhận HTTP/2 (trình duyệt gọi HTTP/1.1 nhận `400`), dữ liệu nhị phân cần `.proto` mới đọc được, và dịch vụ nội bộ không nên mở trực tiếp ra ngoài.
- Hai lớp API bổ trợ nhau: REST giữ cửa trước thân thiện với máy khách, gRPC lo trao đổi nhanh, gọn và chặt kiểu dữ liệu ở phía sau.

## Bước 6 – Kiểm tra REST

Gửi mẫu trong `requests.http`. Bài mẫu của `SV001` trả `200`, `score: 8` và `grader: Grading.GrpcService`. Câu `ok` được 3 điểm, câu 80 ký tự được 10 điểm. Terminal dịch vụ chấm ghi mã lượt nộp, mã sinh viên và điểm.

## Bước 7 – Gọi gRPC trực tiếp

```powershell
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101
```

| Thông điệp | JSON UTF-8 | Protobuf + khung gRPC |
| --- | ---: | ---: |
| Yêu cầu | 134 byte | 79 byte |
| Phản hồi | 127 byte | 84 byte |
| Tổng | 261 byte | 163 byte |

Phép đo dùng cùng các trường ở hai định dạng. Cột gRPC cộng 5 byte khung cho mỗi thông điệp. Protobuf dùng số thứ tự thay cho tên trường nên yêu cầu ngắn hơn. Các số trên đo kích thước thông điệp và không bao gồm header HTTP hay thời gian gọi.

## Bước 8 – Phá thử

| Thao tác | Dự đoán | Kết quả chạy thật | Giải thích |
| --- | --- | --- | --- |
| Dừng dịch vụ chấm sau khi đã gửi bài thành công | HTTP 503 | HTTP 503, gRPC `DeadlineExceeded` | Kênh đang giữ kết nối, lời gọi chờ đến deadline 3 giây. |
| Đặt `GradingUrl` thành cổng `5999` | HTTP 503 | HTTP 503, gRPC `DeadlineExceeded` | Cổng sai nên API không kết nối được trước deadline. |
| Gửi bài thiếu `answerText` | HTTP 400 | HTTP 400 | API chặn giá trị `null` trước khi gán vào trường chuỗi Protobuf. |
| JSON hỏng, thiếu `Content-Type`, hoặc dùng GET để nộp | 400, 415, 405 | 400, 415, 405 | ASP.NET kiểm tra JSON, kiểu nội dung và phương thức HTTP. |
| Gửi HTTP/1.1 đến cổng `5101` | HTTP 400 | HTTP 400, `HTTP/2 only endpoint` | Cổng chấm bài được cấu hình chỉ nhận HTTP/2. |
| Chạy bản cấu hình dịch vụ chấm thiếu khối `Kestrel` | HTTP 503 | HTTP 503, gRPC `Internal` với `HTTP_1_1_REQUIRED` | Kestrel không nhận kết nối gRPC HTTP/2 không TLS theo cấu hình mặc định. |
| Đổi `GrpcServices="Client"` thành `"Server"` trong bản sao `Submission.GrpcApi` | Lỗi build | `CS0426`, thiếu `GradingServiceClient` | Chế độ `Server` chỉ sinh lớp phục vụ phía máy chủ. |
| Đổi số thứ tự trường trong `.proto` phía client (`CalcGrpc`: đổi `a = 2; b = 1`) | Kết quả sai im lặng | `Subtract(10, 3) = -7`, `Divide(100, 4) = 0.04` | Protobuf chỉ gửi số thứ tự trường trên dây, không gửi tên trường, nên hai tham số bị tráo giá trị mà không báo lỗi. |

## BT1 – Lịch sử nộp bài

Gửi bài trong `requests.http` cho `SV001`, rồi gọi `GetSubmissionHistory` bằng console client.

```powershell
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101 SV001
```

Kết quả chứa các lượt chấm của đúng sinh viên. Mã sinh viên trống trả `InvalidArgument`, mã hợp lệ chưa từng nộp trả danh sách rỗng. Dịch vụ chấm giữ lịch sử trong bộ nhớ và dùng thời điểm UTC cho `graded_at`. Lịch sử mất khi khởi động lại dịch vụ chấm. API cấp mã lượt nộp tăng dần từ `1001` trong mỗi lần chạy.

## Trả lời 3 câu hỏi đầu giờ

1. **Hàm chấm bài chuyển sang máy khác — chỗ gọi có vẫn viết một dòng "gọi hàm" được không?**
   Có: với gRPC, phía gọi chỉ cần viết `await gradingClient.GradeSubmissionAsync(req, deadline: ...)`. Phần đóng gói, gửi qua HTTP/2 và mở gói do client stub (`GradingServiceClient`) và server stub (`GradingServiceBase`) sinh từ `grading.proto` đảm nhiệm. Điểm khác với gọi hàm cục bộ là phải xử lý lỗi mạng qua `RpcException`, đặt `deadline` và hỗ trợ hủy (`CancellationToken`).
2. **Vì sao trình duyệt không gọi thẳng dịch vụ chấm bài mà phải đi qua API nộp bài?**
   `Grading.GrpcService` là dịch vụ nội bộ, chỉ chấp nhận HTTP/2 + Protobuf nhị phân (trình duyệt gọi HTTP/1.1 vào cổng `5101` sẽ nhận `400 HTTP/2 only endpoint`) và không nên mở trực tiếp ra ngoài. `Submission.GrpcApi` đứng ở biên làm cổng nhận REST/JSON từ trình duyệt, kiểm tra dữ liệu rồi mới gọi gRPC vào trong.
3. **Cùng một bài nộp, JSON (REST) và Protobuf (gRPC) bên nào nhỏ hơn, nhỏ hơn bao nhiêu phần trăm?**
   Protobuf nhỏ hơn vì mã hóa nhị phân và chỉ gửi số thứ tự trường thay vì tên trường. Theo số đo của bài, nội dung yêu cầu Protobuf + 5 byte khung gRPC là **79 byte** so với JSON **134 byte** (nhỏ hơn khoảng **41%**, bằng ~59% JSON); tổng yêu cầu + phản hồi là **163 byte** so với **261 byte** (nhỏ hơn khoảng **37.5%**). Nếu tính cả header HTTP/2 trên 100 lần gọi thì tổng lưu lượng gRPC bằng khoảng **81%** so với REST (nhỏ hơn ~19%).
