# EduSubmit gRPC — Bài 5

**Đinh Hà Ngọc Minh · dtc245200843**

## Cách chạy

Mở terminal trong thư mục `GrpcSubmissionSystem`. Cần .NET SDK 10.

```powershell
dotnet build GrpcSubmissionSystem.slnx
```

Mở ba terminal trong thư mục `GrpcSubmissionSystem`. Khởi động hai dịch vụ trước, rồi gửi bài hoặc chạy console ở terminal thứ ba.

```powershell
# Terminal 1 — dich vu cham noi bo
dotnet run --project src/Grading.GrpcService
# Terminal 2 — REST API
dotnet run --project src/Submission.GrpcApi
# Terminal 3 — nop bai qua REST
$body = @{
    assignmentId = 1
    studentId = 'dtc245200843'
    answerText = 'gRPC dung hop dong .proto de tao client stub va server stub.'
} | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri http://localhost:5000/api/submissions -ContentType 'application/json' -Body $body
# Terminal 3 — goi gRPC truc tiep, do byte va doc lich su
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101 dtc245200843
```

Nếu cổng 5000 hoặc 5101 đang được sử dụng, có thể đổi cổng khi chạy:

```powershell
dotnet run --project src/Grading.GrpcService -- --Kestrel:Endpoints:Grpc:Url http://localhost:15101
dotnet run --project src/Submission.GrpcApi -- --urls http://localhost:15000 --GradingUrl http://localhost:15101
```

Máy khách nhận URL máy chủ ở tham số đầu tiên. Đồng thời đổi `@host` trong [requests.http](requests.http) nếu đổi cổng REST.

### Các bước thực hiện

1. Tạo solution với dịch vụ chấm, REST API và console.
2. Viết [grading.proto](src/Grading.GrpcService/Protos/grading.proto). Cùng hợp đồng sinh lớp server trong dịch vụ chấm và client stub trong hai project gọi RPC.
3. Chấm điểm mô phỏng theo độ dài câu trả lời sau `Trim()`. Lưu từng lần chấm trong bộ nhớ.
4. Đọc `GradingUrl` từ cấu hình và đăng ký một kênh gRPC dùng chung trong DI.
5. Nhận JSON ở `POST /api/submissions`, kiểm tra đầu vào, gọi gRPC với deadline 3 giây và trả điểm dưới dạng JSON.
6. Gửi thử câu trả lời thông thường và câu rất ngắn. Xem `grader` và log `[Grading]` để đối chiếu.
7. Gọi thẳng gRPC trong console, đọc lịch sử của sinh viên và đo số byte. Thử luồng theo dõi bằng tham số `watch`.
8. Thực hiện các ca lỗi và ghi nhật ký. Dừng riêng Grading trước ca 503, giữ Submission API chạy.

### Kết quả chạy

![Kết quả EduSubmit chạy thật, gồm điểm qua REST, lời gọi gRPC, lịch sử chấm và số byte](anh/ket-qua-edusubmit.jpg)

Cả ba project EduSubmit build với 0 lỗi, 0 cảnh báo. Đã chạy đủ 8 yêu cầu HTTP. Mã phản hồi lần lượt là **200, 200, 200, 400, 400, 415, 405, 503**. Bài hợp lệ trả 8 điểm, câu trả lời `ok` trả 3 điểm. Hai phản hồi đều có `grader: Grading.GrpcService`.

Console gọi trực tiếp gRPC và nhận 8 điểm. Khi đọc lịch sử, console nhận 3 lượt của `dtc245200843`, gồm hai lượt từ REST và một lượt vừa tạo qua RPC. Luồng của `SV001` nhận hai bản ghi 6 và 10 điểm. Lượt chấm xen giữa của `SV002` không xuất hiện trong luồng này.

| Nội dung | JSON UTF-8 | Protobuf | Protobuf + khung gRPC |
| --- | ---: | ---: | ---: |
| Yêu cầu | 147 B | 84 B | 89 B |
| Phản hồi | 133 B | 82 B | 87 B |
| Tổng | 280 B | 166 B | 176 B |

Yêu cầu Protobuf cộng khung nhỏ hơn khoảng **39,5%** so với JSON của cùng thông điệp. Bảng dùng cùng ID và dữ liệu cho hai định dạng, tính 5 byte khung cho mỗi thông điệp gRPC. Phép đo chưa tính header, trailer và các khung HTTP/2. Kích thước có thể thay đổi nếu đổi ID hoặc nội dung.

`GetSubmissionHistory` trả lịch sử theo đúng `student_id`, với các trường và số thứ tự theo hợp đồng đề bài. `WatchSubmissions` đẩy các bài mới của đúng sinh viên. Để thử, chạy console với `http://localhost:5101 SV001 watch` rồi gửi bài cho `SV001` và `SV002` từ terminal khác trong vòng 10 giây. Khi gỡ lỗi luồng, kiểm tra các phần tử sau từng lần đọc và mã kết thúc vì lỗi có thể xuất hiện giữa chừng. Lịch sử của ví dụ được lưu trong RAM và mất khi khởi động lại dịch vụ chấm.

### Thí nghiệm

| Thao tác | Dự đoán | Kết quả thực tế | Giải thích |
| --- | --- | --- | --- |
| Nộp bài thiếu `answerText` | HTTP 400 | HTTP 400 | REST API kiểm tra chuỗi trước khi tạo thông điệp Protobuf. |
| Gửi JSON hỏng, thiếu Content-Type hoặc dùng GET thay POST | HTTP 400, 415, 405 | HTTP 400, 415, 405 | Framework kiểm tra JSON, kiểu nội dung và phương thức. |
| Dừng Grading rồi gửi lại bài qua REST | HTTP 503 | HTTP 503, gRPC `Unavailable` | REST API nhận lỗi RPC và chuyển thành phản hồi cho máy khách. |

### Năm câu hỏi thiết kế gRPC

1. **Ranh giới.** Máy khách ngoài gửi JSON cho `Submission.GrpcApi`. API gọi Grading nội bộ rồi chờ điểm để trả HTTP. Mã gọi dùng `await` nên luồng xử lý không bị chặn trong lúc chờ mạng.
2. **Thủ tục.** `GradeSubmission` và `GetSubmissionHistory` là unary. `WatchSubmissions` là server streaming vì một yêu cầu theo dõi nhận nhiều lần cập nhật.
3. **Thông điệp.** Yêu cầu chấm chứa ID lượt nộp, ID bài tập, ID sinh viên và câu trả lời. Phản hồi chứa ID lượt nộp, điểm, nhận xét và tên dịch vụ chấm.
4. **Lỗi và thời gian.** REST áp deadline 3 giây cho RPC và trả 503 khi dịch vụ chấm tắt hoặc quá hạn. Dữ liệu thiếu trường hợp lệ bị từ chối bằng HTTP 400.
5. **Kết nối.** API tái sử dụng một `GrpcChannel` đến `GradingUrl` (mặc định localhost:5101). Hợp đồng `.proto` đặt phía dịch vụ chấm. `GrpcServices="Server"` sinh lớp cơ sở cho handler, còn `GrpcServices="Client"` sinh stub cho REST API và console.

### Ba câu hỏi đầu giờ

1. **Gọi hàm chấm ở máy khác có thể viết một dòng?** Có. `await client.GradeSubmissionAsync(request)` gọi qua client stub sinh từ `.proto`. Vẫn cần xử lý mã lỗi và deadline vì đây là lời gọi qua mạng.
2. **Vì sao trình duyệt gọi API nộp bài?** REST API nhận JSON và là ranh giới với máy khách ngoài. Dịch vụ chấm dùng HTTP/2 và Protobuf ở kênh nội bộ. Trình duyệt thường cần gRPC-Web nếu muốn gọi trực tiếp qua giao diện web tương thích.
3. **JSON hay Protobuf nhỏ hơn?** Với bản chạy bên trên, Protobuf cộng khung gRPC nhỏ hơn JSON. Xem số đo theo từng chiều. Protobuf ghi số trường và kiểu mã hóa, còn JSON lặp tên trường ở dạng chữ.

### Ôn tập

- **Luồng RPC.** Client stub mã hóa request bằng Protobuf, gửi qua HTTP/2, server giải mã và chuyển cho handler. Handler trả dữ liệu hoặc mã lỗi qua framework về stub.
- **Ba thành phần gRPC.** Hợp đồng và sinh mã từ `.proto`, định dạng Protobuf, và vận chuyển qua HTTP/2. JSON dễ đọc bằng mắt. Protobuf có kiểm tra kiểu từ hợp đồng và kích thước nhỏ hơn trong phép đo của bài. Kích thước không đủ để kết luận tốc độ.
- **Field number.** Số trường định danh dữ liệu trên dây. Giữ nguyên số đã công bố, khai báo `reserved` cho trường đã xóa, thêm trường tương thích với số mới. Thay đổi phá tương thích có thể cần package phiên bản mới.
- **Ranh giới REST → gRPC → REST.** Máy khách gửi HTTP JSON đến API. API chuyển sang Protobuf, gọi Grading qua HTTP/2, rồi chuyển điểm thành JSON ở phản hồi ngoài.
- **Chọn kiểu giao tiếp.** Khi cần trả điểm trong cùng yêu cầu, gRPC unary phù hợp cho API và Grading nội bộ. Khi có thể chấm sau, hàng đợi giảm phụ thuộc vào trạng thái tức thời của dịch vụ chấm. REST phù hợp cho tích hợp ngoài hoặc khi cần công cụ HTTP phổ biến.
- **Thiết kế thông báo.** Có thể khai báo `SendNotification(NotificationRequest) returns (NotificationReply)` để gửi một thông báo và nhận xác nhận. Dùng `WatchNotifications(WatchRequest) returns (stream NotificationEvent)` để nhận nhiều sự kiện. `NotificationEvent` có thể chứa ID thông báo, nội dung và enum `NotificationKind` với mặc định `UNSPECIFIED = 0`.
