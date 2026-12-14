# EduSubmit gRPC – API nộp bài gọi dịch vụ chấm bằng gRPC (Bài 5, Phần 3)

Sinh viên: **Dương Ngô Hùng – dtc245200279** – lớp CNTT K23D.

REST giữ cửa trước cho máy khách, gRPC lo lời gọi nội bộ:

```
Máy khách ──JSON/HTTP 1.1──> Submission.GrpcApi :5000 ──Protobuf/HTTP 2──> Grading.GrpcService :5101
Submission.GrpcClient (console) ───────────── gRPC trực tiếp ────────────> Grading.GrpcService :5101
```

## Cấu trúc

```
EduSubmit/
├─ GrpcSubmissionSystem.slnx
├─ requests.http                          8 ca REST ở cổng 5000
├─ docs/                                  ảnh chụp từng bước và phá thử
└─ src/
   ├─ Grading.GrpcService/                dịch vụ chấm, cổng 5101
   │   ├─ Protos/grading.proto            HỢP ĐỒNG: GradeSubmission, GetSubmissionHistory (BT1)
   │   ├─ Services/GradingService.cs      kế thừa GradingServiceBase
   │   └─ Services/GradeStore.cs          lịch sử chấm trong bộ nhớ
   ├─ Submission.GrpcApi/                 API biên, cổng 5000: REST vào, gRPC ra
   └─ Submission.GrpcClient/              console: gọi gRPC trực tiếp, đo byte, gọi BT1
```

## Cách chạy (3 cửa sổ)

```powershell
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101   # cửa sổ 1
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000    # cửa sổ 2
Invoke-RestMethod -Method Post -Uri http://localhost:5000/api/submissions -ContentType "application/json" -Body '{"assignmentId":1,"studentId":"SV001","answerText":"gRPC dung hop dong .proto de tao client stub va server stub."}'
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101     # gọi gRPC trực tiếp + BT1
```

## Thiết kế: 5 câu hỏi

| # | Câu hỏi | Trả lời |
|---|---|---|
| ① | **Ranh giới** | Người ngoài chỉ thấy REST của `Submission.GrpcApi`. Việc chấm nằm ở dịch vụ nội bộ. Sinh viên cần nhận điểm ngay nên API gọi **đồng bộ** và chờ. |
| ② | **Thủ tục** | `GradeSubmission` (unary). BT1 thêm `GetSubmissionHistory` (unary, trả `repeated GradeRecord`). |
| ③ | **Thông điệp** | Vào: `submission_id=1, assignment_id=2, student_id=3, answer_text=4`. Ra: `submission_id=1, score=2, feedback=3, grader=4`. Số thứ tự là định danh trên dây, không đổi khi đã dùng. |
| ④ | **Lỗi và thời gian** | Deadline 3 s. Dịch vụ chấm tắt hoặc quá hạn → API trả **503**, không để 500. Đầu vào rỗng → **400**. `student_id` rỗng ở BT1 → `InvalidArgument`. |
| ⑤ | **Kết nối** | Một `GrpcChannel` dùng chung (Singleton), client đăng ký vào DI, địa chỉ đọc từ `GradingUrl` trong `appsettings.json`. `.proto` đặt ở dịch vụ chấm; API và console tham chiếu với `GrpcServices="Client"`. |

**Server và Client:** dịch vụ chấm khai báo `GrpcServices="Server"` nên được sinh `GradingServiceBase` để kế thừa.
API và console khai báo `"Client"` nên được sinh `GradingServiceClient`. API là một Web API nhưng đồng thời là **máy khách gRPC**.

## Các bước (mỗi bước một commit)

| Bước | Việc | Ảnh |
|---|---|---|
| E1 | Solution 3 project, gói NuGet | [e1-build.png](docs/e1-build.png) |
| E2 | `grading.proto`, `<Protobuf>` | [e2-sinh-ma.png](docs/e2-sinh-ma.png) |
| E3 | `GradingService`, Kestrel Http2, cổng 5101 | [e3-grading-5101.png](docs/e3-grading-5101.png), [e3-http1-bi-tu-choi.png](docs/e3-http1-bi-tu-choi.png) |
| E4 | Kênh gRPC + DI trong API | [e4-get-root-5000.png](docs/e4-get-root-5000.png) |
| E5 | `POST /api/submissions` | [e5-post-submissions.png](docs/e5-post-submissions.png) |
| E6 | Chạy 3 cửa sổ, xem log hai dịch vụ | [e6-log-grading.png](docs/e6-log-grading.png), [e6-log-api.png](docs/e6-log-api.png) |
| E7 | Console gọi gRPC trực tiếp, đo byte | [e7-client-json-protobuf.png](docs/e7-client-json-protobuf.png) |
| BT1 | `GetSubmissionHistory` | [bt1-get-submission-history.png](docs/bt1-get-submission-history.png) |
| E8 | `requests.http`, phá thử, README | các ảnh `pha-thu-*` |

![Nộp bài qua REST, điểm do gRPC chấm](docs/e5-post-submissions.png)

## JSON và Protobuf

| Nội dung | JSON | Protobuf (kể cả 5 byte khung gRPC) |
|---|---|---|
| Yêu cầu | 134 B | 79 B (58%) |
| Phản hồi | 127 B | 84 B |
| Tổng | 261 B | 163 B |

Protobuf nhỏ hơn vì **không gửi tên trường**, chỉ gửi số thứ tự, và số nguyên được mã hóa dạng varint.
Phần lớn yêu cầu là chuỗi câu trả lời (60 ký tự), phần này hai bên như nhau, nên mức tiết kiệm không quá lớn.
Số này chỉ đo nội dung gói tin, chưa tính header HTTP, và không chứng minh gRPC nhanh hơn.

![BT1: lịch sử chấm](docs/bt1-get-submission-history.png)

## requests.http (đã chạy thật)

| Ca | Yêu cầu | Kết quả |
|---|---|---|
| 1 | `GET /` | 200 |
| 2 | Nộp bài đúng | 200, 8 điểm, `grader = Grading.GrpcService` |
| 3 | Câu trả lời `ok` | 200, 3 điểm |
| 4 | Thiếu `answerText` | 400 |
| 5 | JSON hỏng | 400 |
| 6 | Thiếu `Content-Type` | 415 |
| 7 | `GET /api/submissions` | 405 |
| 8 | Tắt dịch vụ chấm rồi nộp | 503 |

## Phá thử

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| Gửi JSON thiếu `answerText` (code mẫu) | 400 | **500** `ArgumentNullException` | Trường `string` của Protobuf không nhận `null`. **Đã sửa:** API kiểm tra và trả 400. [Trước](docs/pha-thu-rest-truoc-khi-sua.png), [sau](docs/pha-thu-rest-sau-khi-sua.png) |
| JSON hỏng / thiếu `Content-Type` / `GET` | 400 / 415 / 405 | **400 / 415 / 405** | Phần REST giống Bài 2, bị chặn trước khi gọi gRPC. [Ảnh](docs/pha-thu-rest-sau-khi-sua.png) |
| Đổi `GradingUrl` sang cổng 5999 | 503 `Unavailable` | **503** `gRPC DeadlineExceeded` | Không ai nghe ở 5999; deadline 3 s hết trước khi kênh báo kết nối thất bại. [Ảnh](docs/pha-thu-sai-grading-url.png) |
| Tắt `Grading.GrpcService` rồi nộp bài | 503 `Unavailable` | **503** `gRPC DeadlineExceeded` | Dịch vụ nội bộ chết nhưng API biên vẫn báo rõ, không 500. [Ảnh](docs/pha-thu-tat-grading-503.png) |
| Gọi `http://localhost:5101` bằng HTTP/1.1 | 400 | **400** `HTTP/2 only endpoint` | Dịch vụ nội bộ không phục vụ trình duyệt. [Ảnh](docs/e3-http1-bi-tu-choi.png) |

## Giới hạn

Lịch sử chấm và mã bài nộp lưu trong bộ nhớ, tắt chương trình là mất. Console dùng mã bài cố định 5001.
