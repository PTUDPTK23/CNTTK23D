# GrpcSubmissionSystem (Bài 5, Phần 3)

Ví dụ API nhận bài REST, chuyển request thành Protobuf và gọi dịch vụ chấm điểm nội bộ qua gRPC. Gồm ba project: `Grading.GrpcService` (gRPC server, cổng 5101), `Submission.GrpcApi` (REST gateway, cổng 5000) và `Submission.GrpcClient` (client gRPC trực tiếp). `grading.proto` định nghĩa chấm bài/lịch sử; `notification.proto` định nghĩa BT4. Cả hai contract đều nằm trong project service và được sinh mã cho đúng phía client/server.

## Chạy ba tiến trình

Mở terminal thứ nhất ở thư mục `GrpcSubmissionSystem`:

```powershell
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101
```

Mở terminal thứ hai:

```powershell
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000
```

Mở terminal thứ ba để thử REST gateway:

```powershell
$body = @{
  assignmentId = 1
  studentId = 'SV001'
  answerText = 'gRPC dùng hợp đồng .proto để tạo client stub và server stub.'
} | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri http://localhost:5000/api/submissions `
  -ContentType 'application/json' -Body $body
Invoke-RestMethod -Method Get -Uri http://localhost:5000/api/submissions/history/SV001
```

Kết quả chấm dự kiến là 8 điểm; API cấp `submissionId` bắt đầu từ 1001. Lịch sử chỉ tồn tại trong bộ nhớ của tiến trình grading và mất khi khởi động lại server.

## Client gRPC trực tiếp

```powershell
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101
```

Client gọi `GradeSubmission`, đọc `GetSubmissionHistory`, và chạy ví dụ BT2/BT4. BT3 dùng chế độ `--bench` để đo 100 request qua REST và gRPC.

## BT2 - theo dõi bài vừa được chấm

`WatchSubmissions` là server streaming. `GradeHistoryStore` phát bản ghi mới qua `Channel` riêng cho từng `student_id`; khi client hủy hoặc hết deadline, server đọc `CancellationToken`, kết thúc stream và gỡ subscriber. Client console tự mở stream rồi gửi một bài để thấy sự kiện tới ngay.

## BT3 - so sánh 100 lần gọi REST/gRPC

Mở thêm một tiến trình API tại cổng 5102 để làm endpoint REST benchmark không ghi lịch sử:

```powershell
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5102
```

Khi service gRPC cổng 5101 và API benchmark cổng 5102 đang chạy, mở terminal khác:

```powershell
dotnet run --project src/Submission.GrpcClient -- --bench http://localhost:5101 http://localhost:5102/api/grading
```

Benchmark làm nóng kết nối trước, rồi dùng `SocketsHttpHandler.ConnectCallback` đếm byte đọc/ghi trên TCP trong 100 request tuần tự. `BenchmarkSubmission` và `/api/grading` dùng cùng phép tính, không ghi log nghiệp vụ hoặc lịch sử. Thời gian thay đổi theo máy; payload ví dụ của giáo trình là JSON 134 B và Protobuf cộng gRPC frame 79 B.

## BT4 - notification

`notification.proto` định nghĩa `SendNotification` unary, `WatchNotifications` server streaming và enum `NotificationKind` (graded, deadline, announcement). `NotificationHub` phân phối sự kiện qua `Channel` theo sinh viên; client console gửi một thông báo và nhận nó qua stream.

## Thiết kế

- **Ranh giới:** `Submission.GrpcApi` là cổng REST bên ngoài và gọi `Grading.GrpcService` nội bộ bằng gRPC.
- **Thủ tục:** `GradeSubmission` là unary; BT1 bắt buộc mở rộng bằng unary `GetSubmissionHistory`.
- **Contract:** request có `submission_id=1`, `assignment_id=2`, `student_id=3`, `answer_text=4`; reply có `submission_id=1`, `score=2`, `feedback=3`, `grader=4`.
- **Lỗi và thời gian:** client API đặt deadline 3 giây; lỗi gRPC được ánh xạ thành HTTP 503. Dữ liệu REST thiếu hoặc sai trả HTTP 400.
- **Kết nối:** API đọc `GradingUrl` từ `appsettings.json`; proto đặt ở project service và được tham chiếu từ cả hai client.

### Câu hỏi thiết kế

1. **Vì sao REST API gọi dịch vụ chấm qua gRPC thay vì gọi từ trình duyệt?** Trình duyệt và người dùng bên ngoài cần giao diện HTTP/JSON dễ gọi; dịch vụ chấm là chi tiết nội bộ. Để trình duyệt gọi thẳng gRPC cần hỗ trợ gRPC-Web/proxy và làm lộ thêm endpoint nội bộ.
2. **Vì sao dùng REST ở biên ngoài và gRPC ở bên trong?** REST/JSON tương thích rộng với trình duyệt và công cụ HTTP; gRPC/Protobuf có contract sinh mã, kiểu dữ liệu chặt và hỗ trợ streaming giữa các dịch vụ.
3. **Khi nào chọn unary, khi nào chọn server streaming?** Unary phù hợp một request/một response như `GradeSubmission` và `GetSubmissionHistory`; server streaming phù hợp gửi nhiều sự kiện liên tiếp như `WatchSubmissions` và `WatchNotifications`.
4. **Vì sao không đổi field number trong `.proto` sau khi triển khai?** Protobuf dùng số trường để mã hóa trên wire. Đổi hoặc tái sử dụng số có thể khiến client/server phiên bản khác nhau đọc nhầm dữ liệu; nên giữ số cũ, đánh dấu số đã xóa bằng `reserved`, và cấp số mới cho trường mới.
5. **`GrpcServices="Client"` và `GrpcServices="Server"` khác nhau thế nào?** `Client` sinh message và client stub để API gọi dịch vụ; `Server` sinh message và lớp base để service kế thừa, cài đặt RPC. API dùng nhầm `Server` sẽ không có `GradingServiceClient`; service dùng nhầm `Client` sẽ thiếu lớp base server cần override.

### Số đo JSON và Protobuf

Với request mẫu của bài, JSON là 134 byte; Protobuf cộng 5 byte gRPC frame là 79 byte. Mẫu Protobuf bằng khoảng 59% JSON, tức nhỏ hơn khoảng 41% (`(134-79)/134`). Trong lượt đo 100 request trên máy chạy thử, tổng byte TCP của gRPC là 47,741/57,400 = 83% REST; đây là tổng quan sát được gồm overhead truyền tải, không đồng nhất với tỷ lệ payload của một request.

## Chấm điểm và lịch sử

Dịch vụ Trim câu trả lời rồi cho 10 điểm nếu dài ít nhất 80 ký tự, 8 điểm nếu từ 40, 6 điểm nếu từ 12, còn lại 3 điểm. Mỗi kết quả được lưu vào `GradeHistoryStore` đồng thời an toàn và có thể truy vấn theo `student_id`. Server từ chối `GetSubmissionHistory` với `InvalidArgument` nếu `student_id` rỗng.

API kiểm tra `assignmentId`, `studentId`, `answerText` trước khi gọi gRPC. Cách này sửa lỗi trong mã giáo trình: thiếu `answerText` sẽ không gọi `.Trim()` trên null và gây HTTP 500; API trả HTTP 400 kèm thông báo dễ hiểu.

## Phá thử

Bảng có đủ bốn cột theo yêu cầu. Các kết quả đã chạy được đánh dấu rõ; những mục còn ghi “Chưa chạy” chỉ là dự đoán, không phải kết quả đã xác minh.

| Thao tác | Dự đoán trước khi chạy | Kết quả thật | Giải thích |
|---|---|---|---|
| Gửi POST hợp lệ qua REST | HTTP 200, score 8 | Đã chạy: HTTP 200, score 8, grader `Grading.GrpcService` | REST gateway gọi gRPC unary thành công |
| Bỏ `answerText` khỏi JSON | Mã mẫu giáo trình có thể lỗi 500 | Đã chạy: HTTP 400, thông báo trường bắt buộc | API kiểm tra null/rỗng trước khi gọi gRPC |
| Gọi cổng 5101 bằng HTTP/1.1 như trình duyệt | HTTP 400, endpoint chỉ nhận HTTP/2 | Đã chạy: HTTP 400 | Dịch vụ gRPC nội bộ chỉ bật HTTP/2 |
| Dừng `Grading.GrpcService`, rồi gửi POST | API trả HTTP 503 | Đã chạy: HTTP 503; lần này chi tiết gRPC là `DeadlineExceeded` sau deadline 3 giây | Gateway ánh xạ lỗi upstream thành 503; mã gRPC cụ thể có thể phụ thuộc thời điểm kết nối thất bại |
| Đặt `GradingUrl` thành `http://localhost:5999` | API trả HTTP 503 | Đã chạy: HTTP 503, gRPC `DeadlineExceeded` | API không nhận được phản hồi từ grading service |
| Gửi JSON sai cú pháp / thiếu Content-Type / GET nhầm route | HTTP 400 / 415 / 405 | Đã chạy trong `KichBanTest`: 400 / 415 / 405 | Bộ định tuyến và JSON binder của ASP.NET Core từ chối request |
| Bỏ `Protocols: Http2` ở grading service | Gateway trả HTTP 503, lỗi giao thức gRPC | Đã chạy bằng cấu hình tạm chỉ bật HTTP/1.1: HTTP 503, `HTTP_1_1_REQUIRED` | gRPC yêu cầu HTTP/2; Kestrel cần bật HTTP/2 cho endpoint h2c |
| Đổi `GrpcServices="Client"` của API thành `Server` | Build lỗi vì thiếu `GradingServiceClient` | Đã thử rồi khôi phục: build báo `CS0426`, không có `GradingServiceClient` | Project sinh server stub thay vì client stub |

Ba phép thử trên dùng cổng và cấu hình tiến trình tạm; project nộp được khôi phục nguyên trạng sau khi thử. Response và lỗi build được ghi ở [`evidence/part3-additional-checks.txt`](evidence/part3-additional-checks.txt).

## Kết quả đã kiểm chứng

- `dotnet build CalcGrpc/CalcGrpc.slnx`, `dotnet build GrpcSubmissionSystem/GrpcSubmissionSystem.slnx` và `dotnet build KiemThu/KiemThu.csproj` đều thành công với 0 cảnh báo, 0 lỗi trong lượt rà soát 2026-12-14.
- REST POST trả `submissionId=1001`, `score=8`, `grader=Grading.GrpcService`; GET lịch sử trả lại bản ghi cho `SV001`.
- Client gRPC trực tiếp gọi `GradeSubmission`, `GetSubmissionHistory`, BT2 `WatchSubmissions` và BT4 `SendNotification`/`WatchNotifications` thành công.
- BT3 đã chạy 100 lần: request mẫu JSON 134 B, Protobuf + frame 79 B; TCP tổng REST 57,400 B, gRPC 47,741 B (83%). Lần chạy này mất 39.3 ms và 52.6 ms; thời gian phụ thuộc máy.
- Bộ `KichBanTest` chạy lại đạt 24/24 ca trong lượt rà soát 2026-12-14.
- Ba phép phá thử cấu hình sai đều đã chạy; response HTTP và lỗi biên dịch được lưu trong [`evidence/part3-additional-checks.txt`](evidence/part3-additional-checks.txt).
- Ảnh tổng hợp kết quả để xem nhanh: [`evidence/part3-ket-qua.png`](evidence/part3-ket-qua.png). Đây là ảnh dựng từ log kiểm chứng, không phải ảnh chụp giao diện VS Code; log văn bản gốc ở các liên kết phía trên.
- Log tích hợp và benchmark nằm ở [`evidence/part3-verified-run.txt`](evidence/part3-verified-run.txt); kết quả 24 ca ở [`evidence/part3-24-tests.txt`](evidence/part3-24-tests.txt).
- Các request mẫu REST nằm ở [`requests.http`](requests.http).

## Build

```powershell
dotnet restore GrpcSubmissionSystem.slnx
dotnet build GrpcSubmissionSystem.slnx
```

`Grpc.Tools` sinh server/client stub và các message từ `.proto` trong `obj`; không sửa các tệp sinh tự động.

## Các mốc commit theo bài thực hành

1. `Bai5 - E1: tao solution`
2. `Bai5 - E2: grading.proto`
3. `Bai5 - E3: grading service`
4. `Bai5 - E4: gRPC client trong API`
5. `Bai5 - E5: REST submit va history`
6. `Bai5 - E6: chay ba tien trinh`
7. `Bai5 - E7: so sanh JSON va Protobuf`
8. `Bai5 - E8: pha thu va minh chung`

Các commit này là lịch sử cục bộ; thư mục hiện chưa cấu hình remote GitHub để tạo/push Pull Request.
