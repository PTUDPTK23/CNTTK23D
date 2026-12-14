# Bài 5: Giao tiếp giữa các dịch vụ với gRPC – EduSubmit

* **Sinh viên thực hiện:** Triệu Văn Huy
* **Mã sinh viên:** dtc245200686
* **Lớp:** CNTTK23D

---

## 1. Kiến trúc hệ thống (API bên ngoài và API nội bộ)

Hệ thống tách bạch rõ hai ranh giới giao tiếp theo kiến trúc thực tế:
* **Biên ngoài (Client-facing – `Submission.GrpcApi`, cổng `5000`):** Đóng vai trò cổng giao tiếp (API Gateway) hướng ra ngoài cho trình duyệt, ứng dụng di động hoặc REST Client. Giao tiếp bằng **HTTP/1.1 + JSON** quen thuộc, dễ kiểm thử và tương thích ngược.
* **Bên trong (Internal – `Grading.GrpcService`, cổng `5101`):** Dịch vụ chấm bài nội bộ nằm sau tường lửa, chỉ giao tiếp qua **HTTP/2 + Protocol Buffers (nhị phân)**. Trình duyệt không thể gọi trực tiếp vào dịch vụ này (nếu gọi HTTP/1.1 sẽ nhận mã lỗi `400 HTTP/2 only`), giúp bảo mật dịch vụ lõi, giảm kích thước gói tin và kiểm tra kiểu chặt chẽ ngay lúc biên dịch.

---

## 2. Thiết kế EduSubmit gRPC (5 câu hỏi thiết kế)

1. **Ranh giới (Ai gọi ai? Có cần chờ kết quả?):**
   * Dịch vụ `Submission.GrpcApi` gọi nội bộ sang `Grading.GrpcService`. Vì sinh viên cần nhận điểm ngay sau khi nộp bài nên API sử dụng mô hình **RPC đồng bộ** (`await gradingClient.GradeSubmissionAsync(...)`).
2. **Thủ tục (Tên RPC và kiểu gọi):**
   * `GradeSubmission` (kiểu **Unary**: 1 yêu cầu nộp bài $\rightarrow$ 1 phản hồi kết quả chấm) và `GetSubmissionHistory` (kiểu **Unary**: 1 mã sinh viên $\rightarrow$ danh sách lịch sử điểm theo Bài tập 1).
3. **Thông điệp (Cấu trúc và số thứ tự trường):**
   * Đầu vào `GradeSubmissionRequest`: `submission_id = 1`, `assignment_id = 2`, `student_id = 3`, `answer_text = 4`.
   * Đầu ra `GradeSubmissionReply`: `submission_id = 1`, `score = 2`, `feedback = 3`, `grader = 4`.
   * Bài tập 1 `HistoryRequest` (`student_id = 1`) $\rightarrow$ `HistoryReply` (`student_id = 1`, `repeated GradeRecord records = 2`).
4. **Lỗi và thời gian (StatusCode & Deadline):**
   * Mỗi lời gọi nội bộ đều gắn hạn chót (`deadline: DateTime.UtcNow.AddSeconds(3)`) và truyền `CancellationToken`. Khi dịch vụ chấm tắt (`Unavailable`) hoặc quá hạn (`DeadlineExceeded`), API biên bắt `RpcException` và trả về mã HTTP **`503 Service Unavailable`** thay vì làm sập hệ thống với lỗi `500`. Dữ liệu rỗng trả về `InvalidArgument` (tương đương HTTP `400`).
5. **Kết nối và chia sẻ hợp đồng:**
   * `Submission.GrpcApi` đọc địa chỉ dịch vụ từ cấu hình `"GradingUrl": "http://localhost:5101"`, khởi tạo một `GrpcChannel` dùng chung (`AddSingleton`) để tái sử dụng kết nối HTTP/2. Tệp hợp đồng duy nhất `grading.proto` đặt tại `Grading.GrpcService/Protos/` và được tham chiếu sang các project gọi.

---

## 3. Cơ chế sinh mã từ `.proto` (`GrpcServices="Server"` và `"Client"`)

Công cụ `Grpc.Tools` tự động biên dịch tệp `.proto` thành mã C# trong thư mục `obj/` mỗi khi chạy `dotnet build`:
* **`GrpcServices="Server"` (trong `Grading.GrpcService`):** Sinh ra lớp cơ sở trừu tượng `GradingService.GradingServiceBase` để máy chủ kế thừa và `override` các thủ tục nghiệp vụ (`GradeSubmission`, `GetSubmissionHistory`).
* **`GrpcServices="Client"` (trong `Submission.GrpcApi` và `Submission.GrpcClient`):** Sinh ra lớp đại diện `GradingService.GradingServiceClient` (client stub) chứa các phương thức bất đồng bộ (`GradeSubmissionAsync`, `GetSubmissionHistoryAsync`) giúp bên gọi gọi thủ tục từ xa tự nhiên như gọi hàm cục bộ mà không cần tự đóng gói byte hay cấu hình đường dẫn thủ công.

---

## 4. So sánh kích thước JSON (REST) và Protobuf (gRPC)

Kết quả đo thực tế trên `Submission.GrpcClient` với cùng một bản ghi nộp bài (`submissionId: 1001`, `assignmentId: 1`, `studentId: "SV001"`, câu trả lời 60 ký tự):

| Thành phần gói tin | REST / JSON | gRPC / Protobuf (gồm 5 byte khung) | Tỷ lệ Protobuf / JSON |
| :--- | :---: | :---: | :---: |
| **Gói yêu cầu (Request)** | 134 byte | 79 byte | **59.0%** (nhỏ hơn 41.0%) |
| **Gói phản hồi (Response)** | 127 byte | 84 byte | **66.1%** (nhỏ hơn 33.9%) |
| **Tổng cộng 1 lượt gọi** | **261 byte** | **163 byte** | **62.5%** (tiết kiệm 98 byte) |

* **Giải thích:** JSON truyền dữ liệu dưới dạng văn bản nên phải lặp lại toàn bộ tên trường (`"submissionId"`, `"assignmentId"`, `"studentId"`, `"answerText"`...) trong mọi gói tin. Ngược lại, Protobuf mã hóa nhị phân và chỉ truyền **số thứ tự trường (field number)** kèm giá trị nên kích thước gọn hơn đáng kể, đồng thời việc tuần tự hóa/giải tuần tự hóa nhị phân nhanh và an toàn kiểu ngay từ lúc biên dịch.

---

## 5. Kết quả phá thử (4+ tình huống thực tế)

| STT | Thao tác phá thử | Dự đoán trước khi chạy | Kết quả thực tế | Giải thích nguyên nhân |
| :---: | :--- | :--- | :--- | :--- |
| 1 | Mở trực tiếp `http://localhost:5101` bằng trình duyệt web | Trình duyệt không hiển thị được trang và báo lỗi giao thức | Lỗi HTTP `400 Bad Request` (`HTTP/1.x request ... HTTP/2 only endpoint`) | Dịch vụ gRPC nội bộ chỉ giao tiếp qua HTTP/2 nhị phân, trong khi trình duyệt mặc định gửi HTTP/1.1. |
| 2 | Tắt dịch vụ `Grading.GrpcService` (`5101`) rồi gửi `POST /api/submissions` (`5000`) | API biên không kết nối được dịch vụ chấm và trả về mã `503` | HTTP `503 Service Unavailable` (`gRPC Unavailable: Error connecting to subchannel`) | `Submission.GrpcApi` bắt ngoại lệ `RpcException` và chuyển đổi thành thông báo `503` rõ ràng cho máy khách. |
| 3 | Gửi JSON thiếu trường `answerText` lên `POST /api/submissions` | Có thể gây lỗi `NullReference` nếu không kiểm tra dữ liệu đầu vào | Ở bản gốc gây `500 ArgumentNullException` do Protobuf không nhận chuỗi `null`; sau khi bổ sung kiểm tra đầu vào trả về **`400 Bad Request`** | Trường `string` trong Protobuf bắt buộc khác `null`, nên cần validate dữ liệu tại tầng API biên trước khi đóng gói. |
| 4 | Đổi số thứ tự trường trong `.proto` phía máy khách (`a = 2; b = 1`) mà không đổi phía máy chủ | Không báo lỗi biên dịch nhưng kết quả tính toán bị đảo ngược | `Subtract(10, 3) = -7` (thay vì `7`), `Divide(100, 4) = 0.04` (thay vì `25`) | Trên đường truyền nhị phân Protobuf không gửi tên trường mà chỉ gửi số thứ tự (`1`, `2`), nên đổi số làm lệch hoàn toàn dữ liệu. |
| 5 | Xóa khối `"Kestrel": { "Protocols": "Http2" }` trong `appsettings.json` của máy chủ gRPC | Máy khách gRPC không gọi được do máy chủ chạy `http://` không bật HTTP/2 | Lỗi `RpcException: Internal (HTTP_1_1_REQUIRED)` | Khi chạy trên cổng không mã hóa TLS (`http://`), Kestrel mặc định chỉ mở HTTP/1.1 nên bắt buộc phải cấu hình ép `Http2`. |

---

## 6. Minh chứng chạy thực tế

### 6.1. Dự án luyện tập `CalcGrpc` (Cổng `5200`)

![Kết quả chạy CalcGrpc](ket-qua-calcgrpc.png)
> **Chú thích ảnh 1:** Màn hình 2 Terminal chạy `CalcGrpcService` và `CalcGrpcClient` thể hiện đầy đủ các phép tính Unary, bắt lỗi `InvalidArgument` (chia cho 0), `DeadlineExceeded`, `Cancelled` và luồng `Server streaming` bảng cửu chương.

### 6.2. Hệ thống nộp bài `GrpcSubmissionSystem` & Bài tập 1 (Cổng `5000` & `5101`)

![Kết quả chạy GrpcSubmissionSystem](ket-qua-grpcsubmission.png)
> **Chú thích ảnh 2:** Màn hình 3 Terminal chạy `Grading.GrpcService` (`5101`), `Submission.GrpcApi` (`5000`) và `Submission.GrpcClient` hiển thị log chấm bài nội bộ, số đo byte JSON vs Protobuf và danh sách lịch sử điểm từ `GetSubmissionHistory`.