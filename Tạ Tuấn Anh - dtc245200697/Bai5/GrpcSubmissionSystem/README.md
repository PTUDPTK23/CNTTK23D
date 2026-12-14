# Bài 5: EduSubmit gRPC (`GrpcSubmissionSystem`) — Thực hành 8 bước (E1 → E8) & BT1

## Thông tin sinh viên

- **Họ và tên:** Tạ Tuấn Anh
- **Mã sinh viên:** DTC245200697
- **Lớp:** CNTTK23D
- **Môn học:** Phát triển ứng dụng phân tán — Trường Đại học Công nghệ Thông tin và Truyền thông (ICTU)
- **Giảng viên:** TS. Dương Thu Mây
- **Phạm vi thực hiện:** Hoàn thành đầy đủ **8 bước EduSubmit gRPC (Bước 1 → Bước 8)**, tệp kiểm thử REST [requests.http](requests.http), **BT1 `GetSubmissionHistory`**, bảng phá thử thực tế, ảnh minh chứng và báo cáo giải thích.

---

## 1. Kiến trúc hệ thống `EduSubmit gRPC`

Hệ thống tách bài toán nộp và chấm bài của EduSubmit thành hai dịch vụ phối hợp nhau theo ranh giới **bên ngoài (REST/JSON)** và **bên trong (gRPC/Protobuf)**:

```text
[PowerShell / REST Client] ──REST/JSON (HTTP/1.1)──> [Submission.GrpcApi :5000]
                                                      (Gateway biên, đăng ký GrpcChannel + GradingServiceClient qua DI)
                                                               │
                                                        gRPC / Protobuf (HTTP/2)
                                                               ▼
[Submission.GrpcClient]   ──gRPC/Protobuf (HTTP/2)──> [Grading.GrpcService :5101]
 (Gọi trực tiếp & đo byte)                            (Dịch vụ chấm nội bộ + GradingHistoryStore)
                                                               ▲
                                               Protos/grading.proto (một hợp đồng duy nhất)
```

- **`Submission.GrpcApi` (cổng `5000`):** Đứng ở biên ngoài, tiếp nhận yêu cầu REST/JSON từ người dùng (`POST /api/submissions`, `GET /api/submissions/history/{studentId}`), đóng vai trò **máy khách gRPC** chuyển đổi JSON sang thông điệp Protobuf để gọi dịch vụ chấm nội bộ và chuyển kết quả ngược lại thành JSON.
- **`Grading.GrpcService` (cổng `5101`, HTTP/2):** Đứng phía sau tường lửa, chỉ giao tiếp bằng gRPC trên HTTP/2, tính điểm theo độ dài câu trả lời sau `Trim()`, lưu lịch sử chấm bài vào bộ nhớ (`GradingHistoryStore`) và phục vụ thủ tục **BT1 `GetSubmissionHistory`**.
- **`Submission.GrpcClient` (Console):** Gọi trực tiếp `Grading.GrpcService` qua gRPC để kiểm chứng thủ tục chấm bài, **đo kích thước gói tin JSON so với Protobuf** và kiểm thử **BT1 `GetSubmissionHistory`** (gồm cả ca `student_id` rỗng).

### Cấu trúc thư mục

```text
GrpcSubmissionSystem/
├─ GrpcSubmissionSystem.slnx                       # Solution quản lý 3 project
├─ .gitignore                                      # Loại trừ bin/, obj/ khỏi Git
├─ requests.http                                   # 9 ca kiểm thử REST ở cổng 5000
├─ README.md                                       # Tài liệu giải thích, số đo, phá thử & minh chứng
├─ anh minh chung/                                 # 8 ảnh minh chứng (E1–E8) + 3 tệp log chạy thật
│  ├─ step-e1-solution.jpg
│  ├─ step-e2-proto.jpg
│  ├─ step-e3-grading-service.jpg
│  ├─ step-e4-api-di.jpg
│  ├─ step-e5-post-endpoint.jpg
│  ├─ step-e6-rest-demo.jpg
│  ├─ step-e6-rest-output.txt
│  ├─ step-e7-client-benchmark.jpg
│  ├─ step-e7-client-output.txt
│  ├─ step-e8-bt1-phathu.jpg
│  └─ step-e8-bt1-phathu-output.txt
└─ src/
   ├─ Grading.GrpcService/                         # Máy chủ gRPC (web, cổng 5101, HTTP/2)
   │  ├─ Protos/grading.proto                      # Hợp đồng duy nhất (GradeSubmission + GetSubmissionHistory)
   │  ├─ Services/GradingService.cs                # Kế thừa GradingServiceBase
   │  ├─ Services/GradingHistoryStore.cs           # Lưu lịch sử chấm bài cho BT1
   │  ├─ Program.cs                                # AddGrpc(), AddSingleton<GradingHistoryStore>(), MapGrpcService
   │  ├─ appsettings.json                          # Kestrel EndpointDefaults.Protocols = "Http2"
   │  └─ Grading.GrpcService.csproj                # GrpcServices="Server"
   ├─ Submission.GrpcApi/                          # Cổng biên REST -> gRPC (web, cổng 5000)
   │  ├─ Program.cs                                # DI GrpcChannel + Client, POST /api/submissions, GET history
   │  ├─ appsettings.json                          # "GradingUrl": "http://localhost:5101"
   │  └─ Submission.GrpcApi.csproj                 # GrpcServices="Client"
   └─ Submission.GrpcClient/                       # Máy khách console gọi gRPC trực tiếp
      ├─ Program.cs                                # Gọi chấm bài, đo JSON/Protobuf, test BT1
      └─ Submission.GrpcClient.csproj              # GrpcServices="Client"
```

### Các gói NuGet sử dụng

| Gói NuGet | Phiên bản | Cài vào | Vai trò |
|---|---:|---|---|
| `Grpc.AspNetCore` | `2.85.0` | `Grading.GrpcService` | Chạy máy chủ gRPC trên ASP.NET Core (tích hợp sẵn `Google.Protobuf` và `Grpc.Tools`) |
| `Google.Protobuf` | `3.37.0` | `Submission.GrpcApi`, `Submission.GrpcClient` | Đóng gói và mở gói thông điệp Protobuf nhị phân |
| `Grpc.Net.Client` | `2.85.0` | `Submission.GrpcApi`, `Submission.GrpcClient` | Quản lý `GrpcChannel` và gọi thủ tục gRPC qua HTTP/2 |
| `Grpc.Tools` | `2.86.0` | `Submission.GrpcApi`, `Submission.GrpcClient` | Biên dịch `grading.proto` thành mã C# mỗi lần build (chỉ chạy lúc biên dịch) |

---

## 2. Giải thích thiết kế & Lý thuyết trọng tâm

### 2.1. Năm câu hỏi thiết kế gRPC cho `EduSubmit`

1. **Ranh giới (Ai gọi ai? Nội bộ hay bên ngoài? Có cần chờ kết quả?):**
   - Máy khách bên ngoài (trình duyệt, PowerShell, REST Client) chỉ nhìn thấy API REST ở cổng `5000` (`Submission.GrpcApi`).
   - Phía sau cổng biên đó, `Submission.GrpcApi` gọi nội bộ tới `Grading.GrpcService` qua gRPC. Vì sinh viên cần nhận ngay điểm số và nhận xét sau khi nộp bài nên lời gọi nội bộ này là **RPC đồng bộ về logic** (`await` chờ phản hồi nhưng không khóa luồng xử lý).
2. **Thủ tục (Tên `rpc` là động từ gì? Kiểu gọi nào?):**
   - `rpc GradeSubmission (GradeSubmissionRequest) returns (GradeSubmissionReply);` — kiểu **Unary** (chấm một bài nộp, trả về một kết quả điểm).
   - **BT1:** `rpc GetSubmissionHistory (HistoryRequest) returns (HistoryReply);` — kiểu **Unary** (nhận mã sinh viên, trả về danh sách `repeated GradeRecord` lịch sử các bài đã chấm).
3. **Thông điệp (Trường nào, kiểu gì, số thứ tự mấy?):**
   - `GradeSubmissionRequest`: `submission_id = 1` (`int32`), `assignment_id = 2` (`int32`), `student_id = 3` (`string`), `answer_text = 4` (`string`).
   - `GradeSubmissionReply`: `submission_id = 1` (`int32`), `score = 2` (`int32`), `feedback = 3` (`string`), `grader = 4` (`string`).
   - `HistoryRequest`: `student_id = 1` (`string`).
   - `GradeRecord`: `submission_id = 1`, `assignment_id = 2`, `student_id = 3`, `score = 4`, `feedback = 5`, `graded_at = 6`.
   - `HistoryReply`: `student_id = 1`, `repeated GradeRecord records = 2`.
   - **Quy tắc số thứ tự trường (field number):** Trên đường truyền nhị phân, Protobuf chỉ gửi số thứ tự trường chứ không gửi tên trường; vì vậy sau khi hợp đồng đã được nhiều dịch vụ dùng chung thì **không được đổi số thứ tự hay đổi kiểu**, chỉ được thêm trường mới với số mới.
4. **Lỗi và thời gian (StatusCode nào? Deadline bao lâu? Hủy khi nào?):**
   - Mọi lời gọi từ `Submission.GrpcApi` tới `Grading.GrpcService` đều đặt `deadline` là **3 giây** và truyền kèm `httpContext.RequestAborted` để hủy ngay nếu người dùng đóng kết nối.
   - Nếu `Grading.GrpcService` tắt, sai địa chỉ hoặc quá hạn 3 giây, `Submission.GrpcApi` bắt `RpcException` và trả về **HTTP `503 Service Unavailable`** với mô tả rõ ràng thay vì để lỗi `500`.
   - Với dữ liệu sai ở tầng gRPC (như `student_id` rỗng trong `GetSubmissionHistory`), máy chủ ném `RpcException` với `StatusCode.InvalidArgument`; ở tầng REST, nếu thiếu `answerText` hoặc `studentId` thì API biên chủ động trả **`400 Bad Request`**.
5. **Kết nối (Địa chỉ dịch vụ? Ai giữ `.proto`? Bên nào Server, bên nào Client?):**
   - `Submission.GrpcApi` đọc địa chỉ dịch vụ chấm từ cấu hình `appsettings.json` (`"GradingUrl": "http://localhost:5101"`) thay vì ghi cứng trong mã nguồn, đồng thời đăng ký `GrpcChannel` và `GradingServiceClient` dạng `Singleton` trong DI để tái sử dụng một kết nối HTTP/2 duy nhất.
   - Tệp hợp đồng duy nhất đặt tại `src/Grading.GrpcService/Protos/grading.proto`. `Grading.GrpcService` là **Server** (`GrpcServices="Server"`), còn cả `Submission.GrpcApi` và `Submission.GrpcClient` đều trỏ đường dẫn tương đối tới cùng tệp đó với vai trò **Client** (`GrpcServices="Client"`).

### 2.2. Vì sao cần `GrpcServices="Server"` và `GrpcServices="Client"`?

Một tệp `grading.proto` duy nhất được `Grpc.Tools` biên dịch lúc `dotnet build` thành các tệp C# nằm trong thư mục `obj/` (không tự chỉnh sửa và không commit lên Git):

- **`GrpcServices="Server"` (trong `Grading.GrpcService.csproj`):** Sinh các lớp message (`GradeSubmissionRequest`, `GradeSubmissionReply`, `HistoryRequest`, `HistoryReply`, `GradeRecord`) cùng lớp cơ sở trừu tượng `GradingService.GradingServiceBase` để dịch vụ chấm **kế thừa và `override`**.
- **`GrpcServices="Client"` (trong `Submission.GrpcApi.csproj` và `Submission.GrpcClient.csproj`):** Sinh các lớp message cùng lớp client stub `GradingService.GradingServiceClient` để hai phía gọi thực hiện lời gọi từ xa. Một Web API (`Submission.GrpcApi`) vẫn cài bộ gói máy khách gRPC vì nó phục vụ REST ra ngoài nhưng **gọi gRPC vào trong**.
- Nếu khai báo nhầm `GrpcServices="Server"` trong `Submission.GrpcApi.csproj`, dự án sẽ lỗi biên dịch ngay vì không tồn tại lớp `GradingServiceClient`.

### 2.3. Phân biệt API hướng máy khách (bên ngoài) và API nội bộ (bên trong)

| Tiêu chí | API hướng máy khách (`Submission.GrpcApi :5000`) | API nội bộ (`Grading.GrpcService :5101`) |
|---|---|---|
| **Vai trò trong EduSubmit** | Cửa trước tiếp nhận yêu cầu từ trình duyệt, ứng dụng di động, PowerShell / REST Client | Cửa sau sau tường lửa, xử lý chấm điểm và lưu lịch sử bài nộp |
| **Công nghệ & Giao thức** | REST trên HTTP/1.1 hoặc HTTP/2 | gRPC bắt buộc HTTP/2 (multiplexing, nén header HPACK) |
| **Định dạng dữ liệu** | JSON văn bản (con người đọc được, thử trực tiếp bằng `requests.http` / `Invoke-RestMethod`) | Protobuf nhị phân (nhỏ gọn, máy đọc nhanh, cần `.proto`) |
| **Hợp đồng & Kiểm tra kiểu** | Tài liệu OpenAPI / DTO, kiểm tra chủ yếu lúc chạy | Tệp `.proto`, sinh mã tự động, kiểm tra kiểu lúc biên dịch |
| **Vì sao trình duyệt không gọi thẳng `:5101`?** | — | Dịch vụ chấm chỉ nói HTTP/2 + Protobuf (trình duyệt gửi HTTP/1.1 sẽ nhận ngay `400`), đồng thời dịch vụ nội bộ cần được che chắn phía sau cổng biên REST. |

### 2.4. Bảng số đo JSON so với Protobuf và giải thích

Kết quả đo trực tiếp từ `Submission.GrpcClient` (Bước E7) cho cùng một bài nộp (`submissionId = 1001`, `assignmentId = 1`, `studentId = "SV001"`, `answerText` dài 60 ký tự: `"gRPC dung hop dong .proto de tao client stub va server stub."`):

| Hạng mục đo | REST / JSON | gRPC / Protobuf | Tỷ lệ (Protobuf / JSON) | Giải thích |
|---|---:|---:|---:|---|
| **Nội dung 1 yêu cầu** *(đo thật Bước E7)* | `134 B` | `79 B` *(74 B + 5 B khung gRPC)* | **59.0%** | Protobuf loại bỏ hoàn toàn các tên trường lặp lại (`"submissionId"`, `"assignmentId"`, `"studentId"`, `"answerText"`), chỉ gửi tag số thứ tự trường + giá trị nhị phân. |
| **Nội dung 1 phản hồi** *(đo thật Bước E7)* | `127 B` | `84 B` *(79 B + 5 B khung gRPC)* | **66.1%** | Tương tự yêu cầu, phần chuỗi văn bản `feedback` và `grader` chiếm phần lớn nên tỷ lệ giảm nhỏ hơn một chút so với yêu cầu. |
| **Tổng 1 lượt gọi (yêu cầu + phản hồi)** *(đo thật Bước E7)* | `261 B` | `163 B` | **62.5%** | Giảm được `98 byte` (~37.5%) trên mỗi lượt nộp bài. |
| **100 lần gọi — tổng byte trên socket** *(tham khảo BT3)* | `53.584 B` | `43.500 B` | **81.2%** | Khi tính cả header giao thức và khung HTTP/2, khoảng cách thu hẹp lại nhưng gRPC vẫn tiết kiệm gần 19% lưu lượng mạng. |
| **100 lần gọi — thời gian trên cùng máy** *(tham khảo BT3)* | `24–78 ms` | `62–68 ms` | Tương đương | Với thông điệp nhỏ trên cùng máy (`localhost`), gRPC **không tự động nhanh hơn** REST; ưu thế của gRPC thể hiện rõ qua mạng thật, gọi song song nhiều luồng (HTTP/2 multiplexing), thông điệp lớn hoặc streaming. |

---

## 3. Chi tiết 8 bước thực hiện (E1 → E8) và Ảnh minh chứng

### Bảng tổng hợp 8 bước

| Bước | Nội dung thực hiện | Câu hỏi thiết kế | Commit Git | Minh chứng |
|---:|---|---|---|---|
| **E1** | Tạo solution `GrpcSubmissionSystem.slnx`, 3 project (`Grading.GrpcService`, `Submission.GrpcApi`, `Submission.GrpcClient`), cài gói NuGet và `.gitignore` | ⑤ | `57f9728` — `Bai5 - E1: tao solution` | [step-e1-solution.jpg](anh%20minh%20chung/step-e1-solution.jpg) |
| **E2** | Viết hợp đồng `grading.proto` và khai báo `<Protobuf>` Server/Client trong `.csproj`, build sinh mã 0 lỗi | ② ③ | `a21cdad` — `Bai5 - E2: grading.proto` | [step-e2-proto.jpg](anh%20minh%20chung/step-e2-proto.jpg) |
| **E3** | Hiện thực `GradingService` (chấm điểm theo độ dài câu trả lời), cấu hình `AddGrpc()`, `MapGrpcService` và Kestrel `Protocols = Http2` ở cổng `5101` | ② ⑤ | `6603d82` — `Bai5 - E3: GradingService va HTTP2` | [step-e3-grading-service.jpg](anh%20minh%20chung/step-e3-grading-service.jpg) |
| **E4** | Cấu hình `Submission.GrpcApi`: đọc `GradingUrl` từ `appsettings.json`, đăng ký `GrpcChannel` và `GradingServiceClient` dạng `Singleton` vào DI, `GET /` | ⑤ | `6b24e4f` — `Bai5 - E4: Submission.GrpcApi DI va GrpcChannel` | [step-e4-api-di.jpg](anh%20minh%20chung/step-e4-api-di.jpg) |
| **E5** | Xây dựng `POST /api/submissions`: đổi JSON → Protobuf, gọi `GradeSubmissionAsync` với `deadline` 3 s, trả JSON hoặc `503` khi gặp `RpcException` | ① ④ | `aa45d0a` — `Bai5 - E5: POST api submissions goi gRPC` | [step-e5-post-endpoint.jpg](anh%20minh%20chung/step-e5-post-endpoint.jpg) |
| **E6** | Tạo [requests.http](requests.http) (9 ca REST) và chạy thực tế cả hai dịch vụ (`:5101` và `:5000`), kiểm chứng điểm 8 / 3 / 10 và log hai cửa sổ | ① | `7cad1ff` — `Bai5 - E6: chay thu hai dich vu va requests.http` | [step-e6-rest-demo.jpg](anh%20minh%20chung/step-e6-rest-demo.jpg) · [log](anh%20minh%20chung/step-e6-rest-output.txt) |
| **E7** | Viết `Submission.GrpcClient` gọi trực tiếp `:5101` và đo kích thước gói tin: JSON `134 B` vs Protobuf `79 B`, in chuỗi hex Protobuf | ③ | `af58148` — `Bai5 - E7: Submission.GrpcClient do JSON va Protobuf` | [step-e7-client-benchmark.jpg](anh%20minh%20chung/step-e7-client-benchmark.jpg) · [log](anh%20minh%20chung/step-e7-client-output.txt) |
| **E8** | Phá thử (tắt dịch vụ chấm → `503`, sửa lỗi thiếu `answerText` từ `500` → `400`) và hoàn thiện **BT1 `GetSubmissionHistory`** (gRPC + REST) | ④ | `a815646` — `Bai5 - E8: pha thu va BT1 GetSubmissionHistory` | [step-e8-bt1-phathu.jpg](anh%20minh%20chung/step-e8-bt1-phathu.jpg) · [log](anh%20minh%20chung/step-e8-bt1-phathu-output.txt) |

---

### Ảnh minh chứng chi tiết từng bước

#### Bước E1 — Solution 3 project và cài đặt gói NuGet
![Bước E1 - Solution 3 project](anh%20minh%20chung/step-e1-solution.jpg)

#### Bước E2 — Hợp đồng `grading.proto` và khai báo `<Protobuf>` Server/Client
![Bước E2 - grading.proto và sinh mã](anh%20minh%20chung/step-e2-proto.jpg)

#### Bước E3 — `GradingService`, `Program.cs` và Kestrel HTTP/2 ở cổng `5101`
![Bước E3 - GradingService và HTTP/2](anh%20minh%20chung/step-e3-grading-service.jpg)

#### Bước E4 — `Submission.GrpcApi` đăng ký `GrpcChannel` và `GradingServiceClient` vào DI
![Bước E4 - Submission.GrpcApi DI](anh%20minh%20chung/step-e4-api-di.jpg)

#### Bước E5 — Endpoint `POST /api/submissions` (JSON → Protobuf → gRPC → JSON)
![Bước E5 - POST /api/submissions](anh%20minh%20chung/step-e5-post-endpoint.jpg)

#### Bước E6 — Chạy thật 3 cửa sổ, quan sát log hai dịch vụ và `requests.http`
![Bước E6 - Chạy thật hai dịch vụ](anh%20minh%20chung/step-e6-rest-demo.jpg)

#### Bước E7 — `Submission.GrpcClient` gọi gRPC trực tiếp và đo JSON vs Protobuf
![Bước E7 - Đo JSON vs Protobuf](anh%20minh%20chung/step-e7-client-benchmark.jpg)

#### Bước E8 — Phá thử & BT1 `GetSubmissionHistory`
![Bước E8 - Phá thử và BT1 GetSubmissionHistory](anh%20minh%20chung/step-e8-bt1-phathu.jpg)

---

## 4. Tệp kiểm thử REST (`requests.http`)

Tệp [requests.http](requests.http) chứa **9 ca kiểm thử REST** tại cổng `5000` (vượt mức tối thiểu ≥ 6 ca theo yêu cầu):

1. `GET /` — kiểm tra trạng thái cổng biên `Submission.GrpcApi` (`200 OK`).
2. `POST /api/submissions` (60 ký tự) — nộp bài đúng chuẩn (`200 OK`, `score = 8`, `grader = Grading.GrpcService`).
3. `POST /api/submissions` (`"ok"`) — câu trả lời ngắn dưới 12 ký tự (`200 OK`, `score = 3`).
4. `POST /api/submissions` (≥ 80 ký tự) — câu trả lời đầy đủ (`200 OK`, `score = 10`).
5. `POST /api/submissions` (thiếu `answerText`) — kiểm tra sửa lỗi (trước sửa `500`, sau sửa `400 Bad Request`).
6. `POST /api/submissions` (JSON hỏng cú pháp) — kiểm tra phản hồi `400 Bad Request`.
7. `GET /api/submissions` (sai phương thức HTTP) — kiểm tra phản hồi `405 Method Not Allowed`.
8. `POST /api/submissions` khi tắt `Grading.GrpcService` ở cổng `5101` — ghi chú kiểm thử lỗi nội bộ (`503 Service Unavailable`).
9. `GET /api/submissions/history/SV001` — kiểm thử **BT1 `GetSubmissionHistory`** thông qua REST → gRPC.

---

## 5. Hướng dẫn build và chạy thực tế

Mở PowerShell tại thư mục `Bai5/GrpcSubmissionSystem`:

### Build toàn bộ solution

```powershell
dotnet build GrpcSubmissionSystem.slnx
```

### Chạy 3 cửa sổ (REST → gRPC)

```powershell
# Cửa sổ 1: Dịch vụ chấm bài gRPC (HTTP/2, cổng 5101)
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101

# Cửa sổ 2: API nộp bài REST -> gRPC (cổng 5000)
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000

# Cửa sổ 3: Gửi bài bằng PowerShell
Invoke-RestMethod -Method Post -Uri http://localhost:5000/api/submissions -ContentType "application/json" -Body '{"assignmentId":1,"studentId":"SV001","answerText":"gRPC dung hop dong .proto de tao client stub va server stub."}'
```

### Chạy máy khách console gọi gRPC trực tiếp + đo byte + BT1

```powershell
# (Khi Cửa sổ 1 Grading.GrpcService đang chạy tại http://localhost:5101)
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101
```

---

## 6. Bảng Phá thử `EduSubmit gRPC` (Dự đoán trước — Chạy sau)

| STT | Thao tác phá thử | Dự đoán (trước khi chạy) | Kết quả thật | Giải thích |
|---:|---|---|---|---|
| 1 | Tắt Cửa sổ 1 (`Grading.GrpcService :5101`) rồi gửi `POST /api/submissions` tới cổng `5000` | `Submission.GrpcApi` không gọi được dịch vụ chấm và trả mã `503` | `HTTP 503 Service Unavailable` với ProblemDetails `"title": "Dich vu cham bai khong phan hoi"` (`gRPC Unavailable` / `DeadlineExceeded`) | Cổng biên bắt `RpcException` và dịch thành lỗi `503` rõ ràng cho máy khách, không làm sập API hay trả lỗi `500` chung chung. |
| 2 | Đổi `"GradingUrl"` trong `Submission.GrpcApi/appsettings.json` sang cổng sai (`http://localhost:5999`) | Không có dịch vụ nào lắng nghe ở cổng `5999`, API sẽ báo lỗi tương tự ca 1 | `HTTP 503 Service Unavailable` (`gRPC Unavailable: Error connecting to subchannel.`) | Kênh gRPC trỏ tới địa chỉ nội bộ sai nên không kết nối được; cấu hình qua `appsettings.json` giúp dễ kiểm tra và sửa mà không cần sửa code. |
| 3 | Gửi `POST /api/submissions` với JSON **thiếu trường `answerText`** *(trước khi sửa ở E5)* | Có thể bị lỗi null khi gán sang đối tượng Protobuf | `HTTP 500 Internal Server Error` (`ArgumentNullException` bên trong `GradeSubmissionRequest.AnswerText`) | **Lỗi thật của code gốc:** kiểu `string` trong Protobuf sinh ra không chấp nhận `null`. **Cách đã sửa ở E8:** kiểm tra `request.AnswerText is null` ở `Submission.GrpcApi` để trả **`400 Bad Request`** (`"Thieu truong answerText."`) và gán dự phòng `request.AnswerText ?? ""`. |
| 4 | Gửi JSON hỏng cú pháp / thiếu `Content-Type` / gọi `GET /api/submissions` | Phần REST ở cổng `5000` xử lý giống Minimal API Bài 2 | Lần lượt trả về `400 Bad Request` / `415 Unsupported Media Type` / `405 Method Not Allowed` | Tầng biên vẫn là REST API chuẩn của ASP.NET Core, từ chối yêu cầu sai định dạng trước khi chạm tới lời gọi gRPC nội bộ. |
| 5 | Mở `http://localhost:5101` trực tiếp bằng trình duyệt hoặc `curl --http1.1` | Dịch vụ chấm từ chối vì chỉ chấp nhận HTTP/2 | `HTTP/1.1 400 Bad Request`: `"An HTTP/1.x request was sent to an HTTP/2 only endpoint."` | `Grading.GrpcService` là dịch vụ nội bộ chỉ nói HTTP/2; trình duyệt không dùng để gọi trực tiếp gRPC. |
| 6 | Xóa khối `"Kestrel"` (`"Protocols": "Http2"`) trong `Grading.GrpcService/appsettings.json` | Máy khách gRPC không đàm phán được HTTP/2 trên `http://` | API biên trả `503` kèm chi tiết `gRPC Internal: ... HTTP_1_1_REQUIRED` | Chạy `http://` không có TLS thì Kestrel mặc định không bật HTTP/2; phải khai báo ép `Http2`. |
| 7 | Gọi BT1 `GetSubmissionHistory` với `student_id = ""` (chuỗi rỗng) | Máy chủ chấm kiểm tra đầu vào và từ chối bằng `InvalidArgument` | `RpcException`: `StatusCode.InvalidArgument - Thieu student_id.` (và REST trả `400 Bad Request`) | Dịch vụ chấm kiểm tra `string.IsNullOrWhiteSpace(request.StudentId)` và ném `RpcException` đúng mã trạng thái chuẩn gRPC. |

---

## 7. Lịch sử Commit (Git)

Các bước E1 → E8 được commit tuần tự theo đúng tiến độ, không đưa `bin/` hay `obj/` lên kho lưu trữ:

```text
a815646 Bai5 - E8: pha thu va BT1 GetSubmissionHistory
af58148 Bai5 - E7: Submission.GrpcClient do JSON va Protobuf
7cad1ff Bai5 - E6: chay thu hai dich vu va requests.http
aa45d0a Bai5 - E5: POST api submissions goi gRPC
6b24e4f Bai5 - E4: Submission.GrpcApi DI va GrpcChannel
6603d82 Bai5 - E3: GradingService va HTTP2
a21cdad Bai5 - E2: grading.proto
57f9728 Bai5 - E1: tao solution
```
