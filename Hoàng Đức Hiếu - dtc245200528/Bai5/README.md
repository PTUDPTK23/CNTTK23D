# Bài 5 – Giao tiếp giữa các dịch vụ với gRPC
Họ tên: Hoàng Đức Hiếu            MSSV: dtc245200528           Lớp: CNTT K23D

## 1. CalcGrpc (Phần 2)

### Lệnh đã chạy

```powershell
cd CalcGrpc
dotnet build

# Terminal 1 - máy chủ gRPC (cổng 5200)
dotnet run --project src/CalcGrpcService

# Terminal 2 - máy khách
dotnet run --project src/CalcGrpcClient
```

### Các thủ tục (`calculator.proto`, package `calc`)

| Thủ tục | Kiểu gọi | Vào → Ra | Lỗi |
|---|---|---|---|
| `Add`, `Subtract`, `Multiply` | Unary | `CalcRequest` → `CalcReply` | – |
| `Divide` | Unary | `CalcRequest` → `CalcReply` | `InvalidArgument` khi `b = 0` |
| `MultiplicationTable` | Server streaming | `TableRequest` → luồng `TableRow` | `InvalidArgument` khi `number` ngoài 1–9 hoặc `delay_ms` âm |

### Ảnh kết quả

Hai ảnh dưới chạy ở cổng 5201 (`--urls http://localhost:5201`) vì lúc chụp cổng 5200 đang được dùng.

**Máy khách: 4 phép tính → mã lỗi, deadline, hủy → server streaming → luồng bị deadline cắt sau 4 dòng**

![Máy khách CalcGrpc](images/calc-client.png)

**Máy chủ: gửi lần lượt từng dòng, dừng sớm khi lời gọi hết hạn**

![Máy chủ CalcGrpc](images/calc-server.png)

## 2. EduSubmit gRPC (Phần 3)

### Luồng thông điệp

```
Máy khách --(REST/JSON, cổng 5000)--> Submission.GrpcApi --(gRPC/Protobuf, cổng 5101)--> Grading.GrpcService
Máy khách <--(JSON: score, feedback)-- Submission.GrpcApi <--(GradeSubmissionReply)------ Grading.GrpcService
```

### Lệnh đã chạy

```powershell
cd GrpcSubmissionSystem
dotnet build

# Cửa sổ 1 - dịch vụ chấm (gRPC)
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101

# Cửa sổ 2 - API nộp bài (REST)
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000

# Cửa sổ 3 - nộp bài qua REST, rồi gọi thẳng gRPC
Invoke-RestMethod -Method Post -Uri http://localhost:5000/api/submissions -ContentType "application/json" -Body '{"assignmentId":1,"studentId":"SV001","answerText":"gRPC dung hop dong .proto de tao client stub va server stub."}'
dotnet run --project src/Submission.GrpcClient
```

### Các thủ tục (`grading.proto`, package `edusubmit.grading`)

| Thủ tục | Kiểu gọi | Vào → Ra | Lỗi |
|---|---|---|---|
| `GradeSubmission` | Unary | `GradeSubmissionRequest` → `GradeSubmissionReply` | – |
| `GetSubmissionHistory` (BT1) | Unary, trả danh sách `repeated` | `HistoryRequest` → `HistoryReply` | `InvalidArgument` khi `student_id` rỗng |

Điểm giả lập theo độ dài câu trả lời sau khi `Trim()`: từ 80 ký tự được 10, từ 40 được 8, từ 12 được 6, còn lại 3. Lịch sử chấm nằm trong `GradeStore` đăng ký `AddSingleton`, vì gRPC tạo đối tượng dịch vụ mới cho mỗi lời gọi. Dữ liệu chỉ lưu trong bộ nhớ nên tắt dịch vụ là mất.

### Ảnh kết quả

**Nộp bài qua REST: kiểm tra API → bài đúng (8 điểm) → bài ngắn (3 điểm) → thiếu `answerText` (400)**

![REST cổng 5000](images/edu-rest.png)

**Dịch vụ chấm in dòng `[Grading]`: lời gọi nội bộ đã diễn ra**

![Grading.GrpcService](images/edu-grading.png)

**Máy khách gọi thẳng gRPC: chấm bài, đo kích thước, BT1 lịch sử**

Bài 1001 xuất hiện hai lần: lần đầu do API tạo, lần sau do máy khách này tự gửi với mã 1001 cố định.

![Submission.GrpcClient](images/edu-client.png)

**Tắt dịch vụ chấm: API trả 503**

![503 khi tắt dịch vụ chấm](images/edu-503.png)

## 3. `requests.http`

Tệp [`requests.http`](requests.http) chỉ thử phần REST ở cổng 5000, vì REST Client không gửi được gRPC.

| # | Request | Mã mong đợi |
|---|---|---|
| 1 | `GET /` | 200 |
| 2 | `POST /api/submissions` câu trả lời đầy đủ | 200, `score` 8 |
| 3 | `POST /api/submissions` câu trả lời ngắn | 200, `score` 3 |
| 4 | `POST /api/submissions` từ 80 ký tự | 200, `score` 10 |
| 5 | `POST /api/submissions` thiếu `answerText` | 400 `INVALID_SUBMISSION` |
| 6 | `POST /api/submissions` JSON hỏng | 400 |
| 7 | `POST /api/submissions` sai Content-Type | 415 |
| 8 | `GET /api/submissions` | 405 |
| 9 | Như #2 nhưng đã tắt dịch vụ chấm | 503 |

## 4. Bảng phá thử

Cột "Dự đoán" được ghi và commit trước khi chạy.

| # | Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|---|
| 1 | CalcGrpc: `.proto` máy khách đổi **số** `a = 2; b = 1` | Build được, không báo lỗi, `Subtract(10, 3)` ra -7 | Build 0 lỗi. `Subtract(10, 3) = -7`, `Divide(100, 4) = 0.04` | Trên dây chỉ có số thứ tự, nên máy chủ đọc `a` thành `b` và ngược lại. Không có lỗi nào báo, kết quả sai im lặng. `Add`, `Multiply` vẫn đúng vì đổi chỗ không ảnh hưởng |
| 2 | CalcGrpc: `.proto` máy khách đổi **tên** `so_thu_nhat = 1; so_thu_hai = 2` | Vẫn đúng, `Subtract(10, 3) = 7` | `Subtract(10, 3) = 7`, `Divide(100, 4) = 25` | Tên trường không đi trên dây. Chỉ phải sửa code C# theo tên mới (`SoThuNhat`, `SoThuHai`) |
| 3 | CalcGrpc: xóa khối `Kestrel` trong `appsettings.json` | Máy chủ vẫn chạy nhưng máy khách gọi bị lỗi | `Internal ... HTTP_1_1_REQUIRED` | Không dùng TLS thì Kestrel mặc định chỉ nhận HTTP/1.1, trong khi gRPC cần HTTP/2 |
| 4 | CalcGrpc: đổi `rpc Add` thành `Cong` trong `.proto` | Lỗi ngay lúc build máy chủ | `error CS0115: 'CalculatorService.Add(...)': no suitable method found to override` | Lớp cơ sở sinh lại không còn `Add`: lệch hợp đồng lộ ra lúc biên dịch |
| 5 | EduSubmit: tắt `Grading.GrpcService` rồi nộp bài | API trả 503 kèm `gRPC Unavailable` | 503. Lần gọi đầu là `gRPC DeadlineExceeded` sau 3 giây, lần sau là `gRPC Unavailable: Error connecting to subchannel.` | Đúng mã 503 nhưng chỉ đoán đúng một phần: trên Windows, nối tới một cổng đã đóng mất khoảng 2 giây cho mỗi địa chỉ (đo bằng `curl`), mà `localhost` có hai địa chỉ `::1` và `127.0.0.1`, nên lần đầu có thể hết 3 giây trước khi biết là không nối được |
| 6 | EduSubmit: đổi `GradingUrl` sang cổng 5999 | 503, giống ca 5 | 503 `gRPC DeadlineExceeded` sau khoảng 3 giây | Sai địa chỉ nội bộ, cùng nguyên nhân với ca 5 |
| 7 | EduSubmit: JSON thiếu `answerText` | 500, vì chuỗi Protobuf không nhận `null` | 500 `ArgumentNullException: Value cannot be null` | JSON thiếu trường thì C# nhận `null`, còn chuỗi Protobuf không nhận `null`. **Đã sửa:** API kiểm tra trước và trả 400 `INVALID_SUBMISSION` |
| 8 | EduSubmit: `GrpcServices="Server"` trong `Submission.GrpcApi` | Lỗi build, không có `GradingServiceClient` | `error CS0426: The type name 'GradingServiceClient' does not exist in the type 'GradingService'` | `Server` chỉ sinh lớp cơ sở để kế thừa, không sinh lớp để gọi |

## 5. Năm câu hỏi thiết kế gRPC

1. **Ranh giới:** `Submission.GrpcApi` gọi `Grading.GrpcService`, cả hai đều nằm bên trong hệ thống. Máy khách bên ngoài chỉ thấy REST. Sinh viên cần biết điểm ngay nên API phải chờ kết quả.
2. **Thủ tục:** `GradeSubmission` và `GetSubmissionHistory`, đều là unary vì một yêu cầu chỉ cần một phản hồi. Lịch sử có nhiều bài nhưng trả gọn trong một danh sách `repeated`.
3. **Thông điệp:** vào gồm `submission_id = 1`, `assignment_id = 2`, `student_id = 3`, `answer_text = 4`; ra gồm `submission_id = 1`, `score = 2`, `feedback = 3`, `grader = 4`. Các số này không đổi sau khi đã dùng.
4. **Lỗi và thời gian:** deadline 3 giây. Dịch vụ chấm tắt hoặc quá hạn thì API trả 503. Thiếu `student_id` khi xem lịch sử thì báo `InvalidArgument`. Người dùng bỏ đi giữa chừng thì lời gọi gRPC cũng bị hủy theo.
5. **Kết nối:** địa chỉ đọc từ `GradingUrl` trong `appsettings.json`. Chỉ có một tệp `grading.proto` đặt ở `Grading.GrpcService`; bên này khai báo `Server`, còn API và console khai báo `Client`.

## 6. Vì sao cần cả `Server` và `Client`?

Cùng một tệp `.proto` nhưng mỗi bên cần một loại mã khác nhau:

- `GrpcServices="Server"` sinh `GradingServiceBase`, là lớp cơ sở để dịch vụ chấm **kế thừa** và viết phần xử lý.
- `GrpcServices="Client"` sinh `GradingServiceClient`, là lớp để phía gọi **sử dụng** như gọi hàm.

`Submission.GrpcApi` là một Web API nhưng vẫn khai báo `Client`, vì với dịch vụ chấm thì nó là bên gọi.

## 7. Số đo JSON và Protobuf

| Gói tin | JSON | Protobuf (có 5 byte khung) | Tỷ lệ |
|---|---|---|---|
| Yêu cầu chấm bài | 134 byte | 79 byte | 59% |
| Phản hồi | 127 byte | 84 byte | 66% |

Protobuf nhỏ hơn vì chỉ gửi số thứ tự và giá trị, không gửi tên trường như `"submissionId"` hay `"answerText"`. Phần văn bản thì hai bên dài như nhau, nên chuỗi càng dài tỷ lệ tiết kiệm càng ít. Đây chỉ là kích thước nội dung, chưa tính header, và nhỏ hơn không có nghĩa là luôn nhanh hơn khi chạy trên cùng một máy.

## 8. API bên ngoài và API bên trong

| | API bên ngoài (`Submission.GrpcApi`) | API bên trong (`Grading.GrpcService`) |
|---|---|---|
| Ai gọi | Trình duyệt, điện thoại, PowerShell | Chỉ dịch vụ khác trong hệ thống |
| Giao thức, định dạng | HTTP/1.1, JSON | HTTP/2, Protobuf |
| Hợp đồng | URI và JSON | Tệp `.proto`, kiểm tra lúc biên dịch |
| Ưu tiên | Dễ dùng, dễ thử bằng tay | Gọn, kiểu dữ liệu chặt, có streaming |

Trình duyệt không gọi thẳng được dịch vụ chấm: dịch vụ chỉ nhận HTTP/2 nên trả 400. Vì vậy `Submission.GrpcApi` đứng ở giữa, nhận JSON rồi đổi sang Protobuf.

## 9. Khó khăn gặp phải và cách giải quyết

| Khó khăn | Nguyên nhân | Cách giải quyết |
|---|---|---|
| `NU1100: Unable to resolve 'Grpc.AspNetCore'` | Máy bật Package Source Mapping, chưa cho tải `Grpc.*` từ nuget.org | Thêm `nuget.config` trong từng solution, khai báo các nhóm gói cần dùng |
| API trả 500 khi thiếu `answerText` | Chuỗi Protobuf không nhận `null` | Kiểm tra ở API, trả 400 `INVALID_SUBMISSION` |
