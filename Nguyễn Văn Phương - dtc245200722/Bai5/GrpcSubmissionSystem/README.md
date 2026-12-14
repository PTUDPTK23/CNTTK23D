# Bài 5 – Phần 3: EduSubmit gRPC (GrpcSubmissionSystem)

EduSubmit tách thành hai dịch vụ. **Submission.GrpcApi** đứng ở biên ngoài: nhận bài nộp dạng REST/JSON ở cổng 5000. Bên trong, nó gọi **Grading.GrpcService** (gRPC/Protobuf, cổng 5101) để chấm điểm, rồi đổi kết quả về JSON trả cho máy khách.

```
Máy khách (PowerShell, REST Client)
        │  REST · JSON · HTTP/1.1
        ▼
Submission.GrpcApi  :5000   MapPost("/api/submissions"), GradingServiceClient (SINH, trong DI)
        │  gRPC · Protobuf · HTTP/2   deadline 3 s
        ▼
Grading.GrpcService :5101   GradingService : GradingServiceBase (SINH)   ← Submission.GrpcClient gọi thẳng
```

```
GrpcSubmissionSystem/
├─ GrpcSubmissionSystem.slnx
├─ requests.http                       10 ca REST ở cổng 5000
└─ src/
   ├─ Grading.GrpcService/             web · 5101 · Grpc.AspNetCore
   │  ├─ Protos/grading.proto          hợp đồng (bản duy nhất)
   │  ├─ Services/GradingService.cs    GradeSubmission + BT1 GetSubmissionHistory
   │  ├─ Services/GradeStore.cs        kho lịch sử chấm (Singleton)
   │  └─ appsettings.json              Kestrel Protocols = Http2
   ├─ Submission.GrpcApi/              web · 5000 · gói máy khách gRPC
   │  ├─ Program.cs                    REST → gRPC → REST, 503 khi dịch vụ chấm hỏng
   │  └─ appsettings.json              "GradingUrl": "http://localhost:5101"
   └─ Submission.GrpcClient/           console: gọi gRPC trực tiếp, đo JSON/Protobuf, BT1
```

## Cách chạy

```powershell
dotnet build GrpcSubmissionSystem.slnx
# Cửa sổ 1 – dịch vụ chấm (gRPC)
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101
# Cửa sổ 2 – API nộp bài (REST)
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000
# Cửa sổ 3 – gửi bài bằng PowerShell
Invoke-RestMethod -Method Post -Uri http://localhost:5000/api/submissions -ContentType "application/json" -Body '{"assignmentId":1,"studentId":"SV001","answerText":"gRPC dung hop dong .proto de tao client stub va server stub."}'
# Cửa sổ 4 – gọi gRPC trực tiếp + đo kích thước + BT1
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101
```

`requests.http` chỉ thử phần REST ở cổng 5000, vì REST Client không gửi được gRPC. Có 10 ca: `GET /`, nộp đúng (8 điểm), câu ngắn `ok` (3 điểm), câu ≥ 80 ký tự (10 điểm), thiếu `answerText` (400), JSON hỏng (400), thiếu Content-Type (415), sai phương thức (405), lịch sử BT1, và ghi chú ca tắt dịch vụ chấm (503).

## Thiết kế: 5 câu hỏi

| # | Câu hỏi | Trả lời |
|---|---|---|
| ① | Ranh giới | Chỉ `Submission.GrpcApi` (nội bộ) gọi `Grading.GrpcService`. Sinh viên và trình duyệt chỉ thấy REST ở cổng 5000, không gọi thẳng dịch vụ chấm. API cần điểm ngay để trả lời sinh viên nên dùng RPC **đồng bộ** (chờ kết quả). |
| ② | Thủ tục | `GradeSubmission`: động từ "chấm bài nộp", kiểu **unary** (1 bài vào, 1 kết quả ra). BT1 `GetSubmissionHistory` cũng unary, trả danh sách bằng `repeated`. |
| ③ | Thông điệp | Vào `GradeSubmissionRequest`: `submission_id = 1`, `assignment_id = 2`, `student_id = 3`, `answer_text = 4`. Ra `GradeSubmissionReply`: `submission_id = 1`, `score = 2`, `feedback = 3`, `grader = 4`. BT1 giữ đúng tên và số thứ tự theo đề. |
| ④ | Lỗi và thời gian | Mỗi lời gọi nội bộ có deadline 3 giây, và truyền thêm `HttpContext.RequestAborted` để người dùng ngắt thì hủy luôn lời gọi. Dịch vụ chấm tắt, sai địa chỉ hay quá hạn thì API trả **503** kèm mã gRPC, không để lọt 500. Dữ liệu sai thì trả 400 ngay ở biên (`INVALID_SUBMISSION`). Ở gRPC, `student_id` rỗng trả `InvalidArgument`. |
| ⑤ | Kết nối | API đọc địa chỉ `GradingUrl` từ `appsettings.json` (không ghi cứng trong code). Một `GrpcChannel` Singleton dùng chung cho cả ứng dụng, `GradingServiceClient` đăng ký trong DI. Tệp `.proto` đặt trong `Grading.GrpcService`, hai project còn lại trỏ tới bằng `..\`. |

## Vì sao một bên `Server`, hai bên `Client`

- `Grading.GrpcService` khai báo `GrpcServices="Server"`, nên Grpc.Tools sinh lớp cơ sở `GradingService.GradingServiceBase`. Dịch vụ **kế thừa** lớp này và override `GradeSubmission`.
- `Submission.GrpcApi` và `Submission.GrpcClient` khai báo `GrpcServices="Client"`, nên được sinh `GradingService.GradingServiceClient` để **gọi**. API là một web app nhưng vẫn cài gói **máy khách** (`Grpc.Net.Client`, `Google.Protobuf`, `Grpc.Tools`), vì nó phục vụ REST ra ngoài và gọi gRPC vào trong.
- Cả ba project cùng biên dịch từ **một** tệp `grading.proto`. Hai bên lệch nhau sẽ lộ ra thành lỗi build, không âm thầm sai lúc chạy (xem phá thử ca 7).

## Số đo JSON và Protobuf (cùng một bài nộp)

Đo bằng `Submission.GrpcClient`. Kích thước JSON là `JsonSerializer` với tên camelCase như REST trả về. Kích thước Protobuf là `CalculateSize()` cộng 5 byte khung gRPC.

| Nội dung | REST/JSON | gRPC/Protobuf | Tỉ lệ |
|---|---|---|---|
| Yêu cầu (`submissionId`, `assignmentId`, `studentId`, `answerText` 60 ký tự) | 134 B | 79 B | 59% |
| Phản hồi (`submissionId`, `score`, `feedback`, `grader`) | 127 B | 84 B | 66% |
| Tổng | 261 B | 163 B | 62% |

Hex đầu gói Protobuf: `08 D1 0F | 10 01 | 1A 05 53 56 30 30 31 | 22 3C 67 52 50 43 …`. Trong đó `08` là trường 1 kiểu varint (2001), `10 01` là trường 2 = 1, `1A 05` là trường 3 dài 5 byte (`SV001`), `22 3C` là trường 4 dài 60 byte.

**Giải thích:**
- Protobuf **không gửi tên trường**, chỉ gửi số thứ tự (1 byte) cộng giá trị. Số nguyên mã hóa varint (1001 chỉ chiếm 2 byte). JSON thì lặp lại `"submissionId":`, `"answerText":`… trong mọi thông điệp, kèm dấu ngoặc kép và dấu phẩy.
- Câu trả lời 60 ký tự chiếm phần lớn cả hai gói, nên Protobuf chỉ còn 59%, không nhỏ hơn nhiều hơn được. Thông điệp càng nhiều trường ngắn thì Protobuf lợi càng rõ.
- Gọn hơn **không** có nghĩa là nhanh hơn khi chạy trên cùng một máy. Lợi thế tốc độ chỉ thấy rõ qua mạng thật, khi gọi song song nhiều lần trên một kết nối HTTP/2, hoặc khi dùng streaming.

## API hướng ngoài và API nội bộ

| | Submission.GrpcApi (biên ngoài) | Grading.GrpcService (nội bộ) |
|---|---|---|
| Ai gọi | Trình duyệt, ứng dụng, PowerShell | Chỉ các dịch vụ khác (API, GrpcClient) |
| Giao thức, định dạng | HTTP/1.1 + JSON | HTTP/2 + Protobuf nhị phân |
| Hợp đồng | URI + DTO record riêng (`SubmitAssignmentRequest`) | Tệp `.proto`, sinh mã, kiểm tra kiểu lúc biên dịch |
| Thử bằng | REST Client, curl, `Invoke-RestMethod` | Máy khách sinh mã (`Submission.GrpcClient`) |
| Trình duyệt mở trực tiếp | Được | 400 (chỉ nói HTTP/2), và không nên lộ ra ngoài |

REST giữ cửa trước vì dễ dùng, gỡ lỗi bằng tay được, và trình duyệt gọi được. gRPC lo việc phía sau vì gọn, kiểu dữ liệu chặt, có deadline và streaming. API không trả thẳng message Protobuf ra ngoài mà đổi sang record JSON riêng.

## BT1 – GetSubmissionHistory

Đúng hợp đồng đề cho: `rpc GetSubmissionHistory (HistoryRequest) returns (HistoryReply)`, `HistoryRequest { student_id = 1 }`, `HistoryReply { student_id = 1; repeated GradeRecord records = 2 }`, `GradeRecord { submission_id 1, assignment_id 2, student_id 3, score 4, feedback 5, graded_at 6 }`. Tên trên dây là `/edusubmit.grading.GradingService/GetSubmissionHistory`.

- Mỗi lần `GradeSubmission` ghi một `GradeRecord` vào `GradeStore` (Singleton, có `lock`).
- `student_id` rỗng thì trả `InvalidArgument "Thieu student_id."`.
- Có thêm REST `GET /api/students/{studentId}/history` để API gọi lại BT1 (ca 9 trong `requests.http`).

## Kết quả chạy (14/12/2026)

**Cửa sổ 1 – Grading.GrpcService:** mỗi lời gọi nội bộ in một dòng `[Grading] …`.

![Cua so 1](img/e6-cua-so-1-grading.png)

**Cửa sổ 2 – Submission.GrpcApi** đang nghe ở cổng 5000:

![Cua so 2](img/e6-cua-so-2-api.png)

**Cửa sổ 3 – REST:** bài 1001 được 8 điểm, `grader = Grading.GrpcService`; câu `ok` được 3 điểm; thiếu `answerText` trả 400; lịch sử BT1 đọc qua REST.

![Cua so 3](img/e6-cua-so-3-rest.png)

**Cửa sổ 4 – Submission.GrpcClient:** gọi gRPC trực tiếp, so JSON 134 B với Protobuf 79 B, BT1 trả 2 bài, `student_id` rỗng trả `InvalidArgument`.

![Cua so 4](img/e7-grpc-client.png)

**Tắt cửa sổ 1 rồi nộp bài:** API trả 503 rõ ràng.

![503](img/e8-tat-dich-vu-cham-503.png)

## Bảng phá thử

| # | Thao tác | Dự đoán | Kết quả thật | Khớp? | Giải thích |
|---|---|---|---|---|---|
| 1 | Tắt cửa sổ 1 (Grading) rồi nộp bài | 503 `gRPC Unavailable` | 503 `gRPC DeadlineExceeded` (sau ~3 s) | Một phần | API trả 503 đúng. Mã gRPC khác slide vì trên Windows kết nối tới cổng đóng mất khoảng 2 s mỗi địa chỉ (`::1` rồi `127.0.0.1`), nên deadline 3 s hết trước. Gọi không có deadline (CalcGrpc) thì ra `Unavailable` |
| 2 | Đổi `GradingUrl` thành cổng 5999 | 503 | 503 `gRPC DeadlineExceeded`, mất 3282 ms | Có | Sai địa chỉ nội bộ, giống hệt dịch vụ bị tắt |
| 3 | JSON thiếu `answerText` (code giáo trình, commit E5) | 400 | **500** `ArgumentNullException: Value cannot be null` | Không | Chuỗi trong message Protobuf không nhận `null`, lỗi nổ ngay khi gán `AnswerText = null` |
| 4 | Như ca 3 sau khi sửa (E8) | 400 | 400 `INVALID_SUBMISSION` | Có | Kiểm tra `AnswerText is null` ở biên REST trước khi gọi gRPC |
| 5 | JSON hỏng / thiếu Content-Type / `GET /api/submissions` | 400 / 415 / 405 | 400 / 415 / 405 (`Allow: POST`) | Có | Phần REST của Minimal API, giống Bài 2 |
| 6 | Gọi `http://localhost:5101/` bằng HTTP/1.1 (như trình duyệt) | 404 | 400 Bad Request | Không | Dịch vụ nội bộ chỉ nói HTTP/2, không phục vụ trình duyệt |
| 7 | Bỏ Http2 của Grading (`Kestrel__EndpointDefaults__Protocols=Http1`) | Grading không khởi động | API trả 503 `gRPC Internal … HTTP_1_1_REQUIRED` | Không | Grading vẫn chạy nhưng chỉ nhận HTTP/1.1; API bắt `RpcException` nên vẫn trả 503, không phải 500 |
| 8 | Đổi API thành `GrpcServices="Server"` | Build qua, lỗi khi chạy | Lỗi build `CS0426: The type name 'GradingServiceClient' does not exist in the type 'GradingService'` | Không | `Server` chỉ sinh lớp cơ sở, không sinh client; lỗi lộ ra lúc biên dịch |

Ca 2 và 7 chỉ ghi đè cấu hình bằng biến môi trường khi chạy thử. Ca 8 chạy trên bản sao ngoài repo. Mã nộp bài giữ nguyên.

**Lỗi thật của code giáo trình (ca 3):** gửi JSON thiếu `answerText` làm API trả 500. Bản nộp đã sửa: `Submission.GrpcApi` kiểm tra `assignmentId > 0`, `studentId` không rỗng và `answerText` khác `null`, sai thì trả 400 `INVALID_SUBMISSION` mà không gọi gRPC.
