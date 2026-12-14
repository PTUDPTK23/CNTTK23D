# Bài 5 — gRPC với .NET 8

Solution này triển khai phần 2 (CalcGrpc) và phần 3 (EduSubmit) của tài liệu. Các project dùng .NET 8; `global.json` chọn SDK 8.0.427.

## Build

Từ thư mục gốc:

```powershell
dotnet build .\GrpcLearning.sln
```

## Phần 2 — CalcGrpc: đủ 8 bước

| Bước | Việc làm và kiểm tra |
|---|---|
| 1 | Tạo solution với `CalcGrpc.Server` và `CalcGrpc.Client`; cài gói gRPC. |
| 2 | Viết hợp đồng ở `CalcGrpc\CalcGrpc.Server\Protos\calculator.proto`: 5 RPC nền tảng, 4 message nền tảng. Client dùng lại đúng file proto này. |
| 3 | Khai báo `GrpcServices="Server"` và `"Client"`; build sinh `CalculatorBase` và `CalculatorClient`. |
| 4 | Cài đặt Add/Subtract/Multiply/Divide và xử lý chia 0 bằng `InvalidArgument`. Bài luyện tập thêm Sqrt và Countdown. |
| 5 | Đăng ký `AddGrpc`, `MapGrpcService`, ép Kestrel dùng HTTP/2; CalcGrpc chạy tại cổng 5200. |
| 6 | Client tạo `GrpcChannel`, `CalculatorClient`, gọi các unary RPC; ví dụ `Add(10, 20) = 30`. |
| 7 | Client minh họa `InvalidArgument`, `DeadlineExceeded`, `Cancelled`. |
| 8 | Server streaming gửi tuần tự 10 dòng bảng nhân; delay và deadline cho thấy luồng có thể bị cắt giữa chừng. |

Năm RPC nền tảng là Add, Subtract, Multiply, Divide (unary) và MultiplicationTable (server streaming). `CalcRequest` có hai trường `a`, `b`; `CalcReply` có `result`; bảng nhân trả 10 `TableRow`, mỗi dòng có `step` và `line`. Sqrt và Countdown là phần luyện tập bổ sung sau 8 bước nền tảng.

### Chạy CalcGrpc

Terminal 1:

```powershell
dotnet run --project .\CalcGrpc\CalcGrpc.Server --no-launch-profile --urls http://localhost:5200
```

Terminal 2:

```powershell
dotnet run --project .\CalcGrpc\CalcGrpc.Client
```

Client in cả bốn phép tính, Sqrt, lỗi chia 0, deadline hết hạn, hủy yêu cầu, bảng nhân và Countdown. Bảng nhân giới hạn `number` từ 1 đến 9; thử `number = 10` sẽ nhận `InvalidArgument`.

### Các câu hỏi và phá thử CalcGrpc

| Thao tác | Dự đoán | Kết quả | Giải thích |
|---|---|---|---|
| Divide(10, 0) | `InvalidArgument` | Client nhận `InvalidArgument` | Tham số chia không hợp lệ. |
| Deadline đã ở quá khứ | `DeadlineExceeded` | Client nhận `DeadlineExceeded` | Hết hạn trước khi lời gọi hoàn tất. |
| Truyền token đã hủy | `Cancelled` | Client nhận `Cancelled` | Hủy từ client được chuyển thành trạng thái RPC. |
| MultiplicationTable(number: 10) | `InvalidArgument` | Client nhận `InvalidArgument` | Server chỉ nhận số từ 1 đến 9. |
| Mở cổng gRPC bằng HTTP/1.1 | HTTP/2-only error | HTTP 400: “An HTTP/1.x request was sent to an HTTP/2 only endpoint.” | Endpoint gRPC chỉ bật HTTP/2. |
| Dừng CalcGrpc server rồi gọi client | `Unavailable` | Client nhận `Unavailable` | Không có tiến trình lắng nghe ở cổng 5200. |

Các câu hỏi luyện tập: Sqrt(16) trả 4; Sqrt(-4) trả `InvalidArgument`. Countdown(5), mỗi giây một phần tử và deadline 2,5 giây, dự kiến nhận 5, 4, 3 rồi `DeadlineExceeded`. Nếu client gọi RPC chưa được cài đặt thì trạng thái là `Unimplemented`; exception thường phía server thành `Unknown`; server tắt thì client nhận `Unavailable`.

**StatusCode cần nhớ:** dữ liệu sai → `InvalidArgument`; hết deadline → `DeadlineExceeded`; client hủy → `Cancelled`; RPC chưa cài đặt → `Unimplemented`; server không kết nối được → `Unavailable`.

**Năm câu hỏi thiết kế áp dụng cho CalcGrpc:** console client gọi CalcGrpc server trong ví dụ; bốn phép tính và Sqrt là unary, bảng nhân và Countdown là server streaming; request/reply dùng message protobuf có field number ổn định; chia 0/số âm/số bảng ngoài 1–9 trả `InvalidArgument`, deadline và cancellation dùng đúng status; client/server dùng cùng calculator.proto, sinh code lần lượt với `GrpcServices="Client"` và `"Server"`, endpoint HTTP/2 ở cổng 5200.

## Phần 3 — EduSubmit: đủ 8 bước

EduSubmit có đúng ba project:

- `Grading.GrpcService`: gRPC server, giữ proto và xử lý chấm/lịch sử.
- `Submission.GrpcApi`: REST API công khai, dùng gRPC client nội bộ qua DI.
- `Submission.GrpcClient`: client console gọi gRPC trực tiếp, xem lịch sử và đo payload.

| Bước | Việc làm và kiểm tra |
|---|---|
| 1 | Tạo ba project và cài package cho server, API client và console client. |
| 2 | `grading.proto` định nghĩa `GradeSubmission` và `GetSubmissionHistory`; server sinh code Server, hai client sinh code Client từ cùng hợp đồng. |
| 3 | Grading service tính điểm theo độ dài sau `Trim()`, ghi lịch sử trong bộ nhớ và log `[Grading]`. |
| 4 | API đăng ký một `GrpcChannel` và `GradingServiceClient` dùng chung trong DI; URL nằm trong `GradingUrl`. |
| 5 | `POST /api/submissions` nhận JSON, đổi thành protobuf, gọi gRPC với deadline 3 giây, trả JSON; lỗi dịch vụ nội bộ trả HTTP 503. |
| 6 | Chạy grading server ở 5101, API ở 5000; gửi request trong `EduSubmit\requests.http`. |
| 7 | `Submission.GrpcClient` gọi trực tiếp cổng 5101, lấy lịch sử, đo kích thước JSON/protobuf và thời gian 100 lần gọi. |
| 8 | Kiểm tra lỗi 400/415/405/503 và BT1 `GetSubmissionHistory`. |

### Chạy EduSubmit

Terminal 1 — grading gRPC:

```powershell
dotnet run --project .\EduSubmit\Grading.GrpcService
```

Terminal 2 — REST API:

```powershell
dotnet run --project .\EduSubmit\Submission.GrpcApi --no-launch-profile --urls http://localhost:5000
```

Terminal 3 — gọi gRPC trực tiếp, xem lịch sử và đo:

```powershell
dotnet run --project .\EduSubmit\Submission.GrpcClient
```

Gửi các ca REST trong `EduSubmit\requests.http` bằng REST Client trong VS Code. JSON nộp bài chỉ cần `assignmentId`, `studentId`, `answerText`; API tự cấp `submissionId`. Điểm mẫu: độ dài sau `Trim()` ≥80 → 10; ≥40 → 8; ≥12 → 6; còn lại → 3. Grader trả `"Grading.GrpcService"` và log mỗi lần chấm.

### Tự kiểm

Khi cả hai dịch vụ EduSubmit đang chạy:

```powershell
dotnet run --project .\KiemThu
```

Kết quả mong đợi: 7 ca REST pass. Để kiểm tra 503, dừng `Grading.GrpcService` nhưng giữ API chạy, rồi chạy:

```powershell
dotnet run --project .\KiemThu -- --expect-unavailable
```

Ca REST có trong `requests.http`: GET `/`; nộp bài hợp lệ; câu trả lời ngắn; thiếu `answerText`; JSON sai; sai Content-Type; sai HTTP method; tắt grading service để kiểm tra 503.

| Thao tác phá thử EduSubmit | Dự đoán | Kết quả kiểm tra | Giải thích |
|---|---|---|---|
| Bỏ `answerText` | HTTP 400 | HTTP 400 | API biên xác thực trước khi tạo protobuf. |
| Gửi JSON hỏng | HTTP 400 | HTTP 400 | JSON body không parse được. |
| Gửi Content-Type `text/plain` | HTTP 415 | HTTP 415 | Endpoint chỉ nhận JSON. |
| Dừng `Grading.GrpcService` rồi nộp bài | HTTP 503 | HTTP 503 | gRPC báo `Unavailable`; API chuyển lỗi nội bộ thành 503. |

### Đo JSON và Protobuf

`Submission.GrpcClient` đo kích thước payload cho cùng một bài nộp (`submissionId=1001`, `assignmentId=1`, `studentId=SV001`, câu trả lời 60 ký tự). `CalculateSize()` là kích thước protobuf; cộng 5 byte khung gRPC. Số đo chạy trong môi trường hiện tại:

| Nội dung | JSON | Protobuf + khung 5 byte |
|---|---:|---:|
| Request | 134 B | 79 B |
| Response | 127 B | 84 B |
| Tổng payload một lượt | 261 B | 163 B |

Một lần đo 100 request tuần tự ở máy hiện tại: REST khoảng 52 ms, gRPC khoảng 252 ms. Thời gian thay đổi giữa các lần chạy và không tính đầy đủ mọi HTTP/2/TCP header; không thể kết luận gRPC luôn nhanh hơn. Protobuf nhỏ hơn trong payload này vì không truyền tên trường, đồng thời hợp đồng `.proto` sinh kiểu dữ liệu cho hai phía.

## Trả lời câu hỏi thiết kế gRPC (5 câu)

1. **Ranh giới — ai gọi ai, nội bộ hay bên ngoài, có chờ kết quả không?** Máy khách bên ngoài gọi REST JSON vào `Submission.GrpcApi`; API bên trong gọi `Grading.GrpcService` bằng gRPC và chờ điểm để trả kết quả đồng bộ.
2. **Thủ tục — tên RPC và kiểu gọi?** `GradeSubmission` là unary vì một bài nộp cần một kết quả; `GetSubmissionHistory` là unary vì một truy vấn trả một danh sách. Bảng nhân và Countdown là server streaming vì một yêu cầu trả nhiều dòng theo thời gian.
3. **Thông điệp — trường, kiểu, số thứ tự?** `GradeSubmissionRequest`: `submission_id`/`assignment_id` là int32 ở field 1/2, `student_id`/`answer_text` là string ở field 3/4. Reply: submission_id và score là int32 ở field 1/2; feedback và grader là string ở field 3/4. Số field là định danh trên dây, không đổi tùy tiện.
4. **Lỗi và thời gian?** Dữ liệu sai → `InvalidArgument`; deadline gRPC là 3 giây; hủy theo `RequestAborted`; lỗi hoặc quá hạn ở grading service → REST API trả 503 thay vì 500.
5. **Kết nối và ai giữ proto?** Grading service sở hữu `grading.proto`; server khai báo `GrpcServices="Server"`, còn API và console client khai báo `"Client"`. API đọc `GradingUrl` và giữ một channel dùng chung trong DI. CalcGrpc dùng HTTP/2 ở cổng 5200.

## Câu hỏi ôn tập và thảo luận

- **Client stub và server stub làm gì?** Client stub biến lời gọi C# thành message protobuf, gửi qua HTTP/2 rồi chuyển reply về kiểu C#. Server stub nhận request, gọi method trong lớp kế thừa `ServiceBase`, rồi đóng gói response. Luồng: client → stub → HTTP/2/protobuf → server stub → service → server stub → client.
- **gRPC khác RPC cổ điển ở ba trụ cột nào?** HTTP/2 làm transport; Protocol Buffers làm hợp đồng/serialization; công cụ sinh stub giúp gọi có kiểu dữ liệu và hỗ trợ unary/streaming.
- **JSON/Protobuf khác nhau về kích thước, tốc độ, kiểm tra kiểu?** Số đo payload ở trên là 134/79 byte cho request và 127/84 cho reply. Kiểu protobuf được kiểm tra khi sinh/biên dịch; JSON linh hoạt hơn nhưng lỗi kiểu thường phát hiện lúc parse. Đo 100 lượt tại máy này không cho thấy gRPC nhanh hơn; lợi thế tốc độ phụ thuộc workload và mạng.
- **Field number có ý nghĩa gì?** Tag số được tuần tự hóa vào protobuf; đổi số sau khi triển khai có thể khiến client/server hiểu nhầm trường. Nếu đổi tag `a`/`b` phía client, server sẽ đọc hai giá trị đảo chỗ; đổi tên trường nhưng giữ tag thì dữ liệu trên dây không đổi. Thêm field mới bằng số chưa dùng; xóa field thì `reserved` số và tên; thay đổi không tương thích nên dùng package/version mới.
- **`GrpcServices="Server"` nghĩa là gì? API khai báo gì?** Server sinh `GradingServiceBase` để lớp service kế thừa. API là phía gọi nên sinh `GradingServiceClient` với `GrpcServices="Client"`.
- **Luồng REST → gRPC → REST?** Client gửi JSON đến API; API xác thực và tạo ID, đổi sang `GradeSubmissionRequest` protobuf; gRPC qua HTTP/2 gọi grader; kết quả protobuf đổi thành JSON trả cho client. Trình duyệt không gọi trực tiếp endpoint gRPC vì endpoint này dùng HTTP/2/protobuf và là nội bộ; nếu cần browser gRPC phải đặt gRPC-Web/proxy ở biên.
- **Nếu đổi kiểu/xóa field trong proto thì client cũ ra sao?** Có thể lỗi parse hoặc diễn giải sai nếu tái sử dụng tag/đổi kiểu. Giữ nguyên field number/type đã phát hành, chỉ thêm field tương thích, reserve field đã xóa và dùng package `v2` cho thay đổi phá vỡ tương thích.
- **Khi nào dùng REST, gRPC hay hàng đợi?** REST phù hợp API biên cho trình duyệt; gRPC phù hợp lời gọi nội bộ cần kết quả ngay như trả điểm; hàng đợi phù hợp tác vụ lâu hoặc cần tiếp tục xử lý khi worker tạm dừng.
- **BT2 WatchSubmissions?** Nếu triển khai, dùng `rpc WatchSubmissions(WatchRequest) returns (stream GradeRecord)` và `Channel` theo dõi từng student; client phải xử lý lỗi/hủy có thể xảy ra giữa luồng. BT1 `GetSubmissionHistory` là phần bắt buộc và đã được cài đặt.
- **BT4 Notification?** Thiết kế phù hợp là unary `SendNotification` để xác nhận một thông báo đã nhận, và server-streaming `WatchNotifications` để một lần đăng ký nhận nhiều thông báo. Enum nên có giá trị 0 `UNSPECIFIED` để tương thích mặc định proto3:

  ```proto
  syntax = "proto3";
  package edusubmit.notifications;

  service NotificationService {
    rpc SendNotification (SendNotificationRequest) returns (SendNotificationReply);
    rpc WatchNotifications (WatchNotificationsRequest) returns (stream Notification);
  }

  enum NotificationKind {
    NOTIFICATION_KIND_UNSPECIFIED = 0;
    NOTIFICATION_KIND_GRADED = 1;
    NOTIFICATION_KIND_DEADLINE = 2;
    NOTIFICATION_KIND_ANNOUNCEMENT = 3;
  }

  message SendNotificationRequest {
    string student_id = 1;
    NotificationKind kind = 2;
    string message = 3;
  }
  message SendNotificationReply {
    string notification_id = 1;
    bool accepted = 2;
  }
  message WatchNotificationsRequest { string student_id = 1; }
  message Notification {
    string notification_id = 1;
    NotificationKind kind = 2;
    string message = 3;
  }
  ```

## Giới hạn nộp Git

Mã nguồn và tự kiểm nằm trong solution này. Tiêu chí Git của tài liệu còn yêu cầu tối thiểu 8 commit, một PR theo tên `Bai5 - MSSV - Họ tên`, và chỉ thay đổi thư mục cá nhân; workspace hiện chưa phải Git clone nên các commit/PR đó cần được tạo khi đưa solution vào fork cá nhân.
