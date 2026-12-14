# Bài 5: Giao tiếp giữa các dịch vụ với gRPC — `CalcGrpc` (8 bước) & `EduSubmit gRPC` (8 bước + BT1)

## Thông tin sinh viên

- **Họ và tên:** Tạ Tuấn Anh
- **Mã sinh viên:** DTC245200697
- **Lớp:** CNTTK23D
- **Môn học:** Phát triển ứng dụng phân tán — Trường Đại học Công nghệ Thông tin và Truyền thông (ICTU)
- **Giảng viên:** TS. Dương Thu Mây
- **Phạm vi thực hiện:**
  1. Hoàn thành đầy đủ **8 bước `CalcGrpc`** (Bước 1 → Bước 8) trong thư mục `Bai5/CalcGrpc`.
  2. Hoàn thành đầy đủ **8 bước `EduSubmit gRPC`** (Bước E1 → Bước E8), tệp kiểm thử REST [requests.http](../GrpcSubmissionSystem/requests.http) và **BT1 `GetSubmissionHistory`** trong thư mục `Bai5/GrpcSubmissionSystem`.

---

## Mục lục

1. [Tổng quan kiến trúc và cấu trúc thư mục Bài 5](#1-tổng-quan-kiến-trúc-và-cấu-trúc-thư-mục-bài-5)
2. [Cơ sở lý thuyết & Giải thích thiết kế gRPC](#2-cơ-sở-lý-thuyết--giải-thích-thiết-kế-grpc)
3. [Phần A — Thực hành 8 bước `CalcGrpc` (Bước 1 → Bước 8)](#3-phần-a--thực-hành-8-bước-calcgrpc-bước-1--bước-8)
4. [Phần B — Thực hành 8 bước `EduSubmit gRPC` (Bước E1 → Bước E8) & BT1](#4-phần-b--thực-hành-8-bước-edusubmit-grpc-bước-e1--bước-e8--bt1)
5. [Bảng mã trạng thái gRPC (`StatusCode`)](#5-bảng-mã-trạng-thái-grpc-statuscode)
6. [Bảng Phá thử (Dự đoán trước — Chạy sau)](#6-bảng-phá-thử-dự-đoán-trước--chạy-sau)
7. [Hướng dẫn build và chạy chương trình](#7-hướng-dẫn-build-và-chạy-chương-trình)
8. [Lịch sử Commit (Git)](#8-lịch-sử-commit-git)

---

## 1. Tổng quan kiến trúc và cấu trúc thư mục Bài 5

```text
Bai5/
├─ CalcGrpc/                                           # Phần A: 8 bước CalcGrpc (Unary + Server Streaming)
│  ├─ CalcGrpc.slnx
│  ├─ .gitignore
│  ├─ README.md                                        # Báo cáo chung cho cả CalcGrpc và EduSubmit gRPC
│  ├─ anh minh chung/                                  # Thư mục minh chứng duy nhất (chia 2 thư mục con rõ ràng)
│  │  ├─ CalcGrpc/                                     # 8 ảnh + 3 tệp log của CalcGrpc (Bước 1 -> Bước 8)
│  │  └─ GrpcSubmissionSystem/                         # 8 ảnh + 3 tệp log của EduSubmit gRPC (Bước 1 -> Bước 8)
│  └─ src/
│     ├─ CalcGrpcService/                              # Máy chủ gRPC (cổng 5200, HTTP/2)
│     │  ├─ Protos/calculator.proto
│     │  ├─ Services/CalculatorService.cs
│     │  ├─ Program.cs & appsettings.json
│     │  └─ CalcGrpcService.csproj                     # GrpcServices="Server"
│     └─ CalcGrpcClient/                               # Máy khách console gọi Unary & Server Streaming
│        ├─ Program.cs
│        └─ CalcGrpcClient.csproj                      # GrpcServices="Client"
└─ GrpcSubmissionSystem/                               # Phần B: 8 bước EduSubmit gRPC + BT1
   ├─ GrpcSubmissionSystem.slnx
   ├─ .gitignore
   ├─ requests.http                                    # 9 ca kiểm thử REST ở cổng 5000
   └─ src/
      ├─ Grading.GrpcService/                          # Máy chủ chấm bài gRPC (cổng 5101, HTTP/2)
      │  ├─ Protos/grading.proto                       # GradeSubmission + BT1 GetSubmissionHistory
      │  ├─ Services/GradingService.cs & GradingHistoryStore.cs
      │  ├─ Program.cs & appsettings.json
      │  └─ Grading.GrpcService.csproj                 # GrpcServices="Server"
      ├─ Submission.GrpcApi/                           # Cổng biên REST (:5000) -> gọi gRPC (:5101)
      │  ├─ Program.cs & appsettings.json
      │  └─ Submission.GrpcApi.csproj                  # GrpcServices="Client"
      └─ Submission.GrpcClient/                        # Console gọi gRPC trực tiếp & đo JSON/Protobuf
         ├─ Program.cs
         └─ Submission.GrpcClient.csproj               # GrpcServices="Client"
```

### Các gói NuGet sử dụng (.NET 10)

| Gói NuGet | Phiên bản | Cài vào | Vai trò |
|---|---:|---|---|
| `Grpc.AspNetCore` | `2.85.0` | `CalcGrpcService`, `Grading.GrpcService` | Gói "tất cả trong một" chạy dịch vụ gRPC trên ASP.NET Core (có sẵn `Google.Protobuf` và `Grpc.Tools`) |
| `Google.Protobuf` | `3.37.0` | `CalcGrpcClient`, `Submission.GrpcApi`, `Submission.GrpcClient` | Thư viện đóng gói (marshalling) / mở gói (unmarshalling) Protobuf nhị phân |
| `Grpc.Net.Client` | `2.85.0` | `CalcGrpcClient`, `Submission.GrpcApi`, `Submission.GrpcClient` | Cung cấp `GrpcChannel` để gọi thủ tục gRPC qua HTTP/2 |
| `Grpc.Tools` | `2.86.0` | `CalcGrpcClient`, `Submission.GrpcApi`, `Submission.GrpcClient` | Biên dịch tệp `.proto` thành mã C# mỗi lần `dotnet build` (chỉ dùng lúc biên dịch) |

---

## 2. Cơ sở lý thuyết & Giải thích thiết kế gRPC

### 2.1. Luồng gọi RPC và ba trụ cột của gRPC

**RPC (Remote Procedure Call)** giúp lời gọi hàm ở máy/tiến trình khác trông giống gọi hàm cục bộ (`await client.GradeSubmissionAsync(req)`). Hai lớp mã trung gian sinh tự động (**client stub** và **server stub**) đảm nhận toàn bộ việc đóng gói, truyền mạng và mở gói:

```text
[Mã máy khách] ──gọi hàm──> [Client stub (SINH)] ──marshalling Protobuf──>
  ──HTTP/2 (/package.Service/Method)──> [Server stub (SINH)] ──unmarshalling──>
  ──[Thủ tục dịch vụ]──> đóng gói phản hồi & gửi ngược về máy khách
```

gRPC gồm **3 trụ cột**:
1. **HTTP/2:** Nhiều lời gọi chạy song song trên một kết nối TCP (multiplexing), chia khung nhị phân và nén header (HPACK). Chạy không TLS (`http://`) bắt buộc phải ép `"Protocols": "Http2"` trong Kestrel, nếu không gặp lỗi `HTTP_1_1_REQUIRED`.
2. **Protocol Buffers (Protobuf):** Đặc tả bằng tệp `.proto`, tuần tự hóa nhị phân gọn, kiểm tra kiểu lúc biên dịch. Trên đường truyền chỉ đi **số thứ tự trường (field number)**, không đi tên trường → được đổi tên nhưng **không được đổi số thứ tự** sau khi phát hành.
3. **Bốn kiểu gọi:** Unary, Server streaming, Client streaming và Bidirectional streaming.

### 2.2. Năm câu hỏi thiết kế gRPC (cho `CalcGrpc` và `EduSubmit`)

| # | Câu hỏi thiết kế | Áp dụng trong `CalcGrpc` | Áp dụng trong `EduSubmit gRPC` |
|---|---|---|---|
| ① | **Ranh giới** *(Ai gọi ai? Nội bộ hay bên ngoài? Có cần chờ kết quả?)* | `CalcGrpcClient` gọi trực tiếp `CalcGrpcService` nội bộ qua HTTP/2. Bốn phép tính cần kết quả ngay (Unary đồng bộ về logic); bảng cửu chương nhận nhiều dòng theo thời gian (Server streaming). | Máy khách bên ngoài chỉ nhìn thấy REST ở cổng `5000` (`Submission.GrpcApi`); bên trong `Submission.GrpcApi` gọi `Grading.GrpcService` (`:5101`) qua gRPC đồng bộ để lấy điểm trả ngay cho sinh viên. |
| ② | **Thủ tục** *(Tên `rpc`? Kiểu gọi?)* | `Add`, `Subtract`, `Multiply`, `Divide` (**Unary**) và `MultiplicationTable` (**Server streaming**). | `GradeSubmission` (**Unary**) và **BT1** `GetSubmissionHistory` (**Unary** trả danh sách `repeated GradeRecord`). |
| ③ | **Thông điệp** *(Trường nào, kiểu gì, số thứ tự mấy?)* | `CalcRequest` (`a=1`, `b=2`), `CalcReply` (`result=1`), `TableRequest` (`number=1`, `delay_ms=2`), `TableRow` (`step=1`, `line=2`). | `GradeSubmissionRequest` (`submission_id=1`, `assignment_id=2`, `student_id=3`, `answer_text=4`), `GradeSubmissionReply` (`submission_id=1`, `score=2`, `feedback=3`, `grader=4`); BT1 `HistoryRequest` (`student_id=1`), `GradeRecord` (`1..6`), `HistoryReply` (`student_id=1`, `records=2`). |
| ④ | **Lỗi và thời gian** *(StatusCode? Deadline? Hủy?)* | Chia cho 0 hoặc `number` ngoài `1..9` → `InvalidArgument`; kiểm chứng `DeadlineExceeded`, `Cancelled` và hủy sớm luồng qua `context.CancellationToken`. | Đặt `deadline` **3 giây** và truyền `httpContext.RequestAborted`; dịch vụ chấm tắt/quá hạn → API biên trả **`503`** (không để `500`); thiếu `answerText` → trả **`400`**; `student_id` rỗng trong BT1 → `InvalidArgument`. |
| ⑤ | **Kết nối** *(Địa chỉ? Ai giữ `.proto`? Server/Client?)* | `http://localhost:5200`; một bản `calculator.proto` đặt ở `CalcGrpcService/Protos/`; Server sinh `CalculatorBase`, Client trỏ `..\CalcGrpcService\Protos\calculator.proto` sinh `CalculatorClient`. | Đọc `"GradingUrl": "http://localhost:5101"` từ `appsettings.json`, đăng ký `GrpcChannel` và `GradingServiceClient` dạng `Singleton` trong DI; một bản `grading.proto` đặt ở `Grading.GrpcService/Protos/`, cả API và Console trỏ tới với `GrpcServices="Client"`. |

### 2.3. Vì sao cần `GrpcServices="Server"` và `GrpcServices="Client"`?

Mỗi khi `dotnet build`, `Grpc.Tools` đọc thuộc tính `GrpcServices` trong `.csproj` để sinh mã C# vào thư mục `obj/` (không tự chỉnh sửa và không commit lên Git):

- **`GrpcServices="Server"`:** Sinh các lớp message cùng lớp cơ sở trừu tượng (`CalculatorBase`, `GradingServiceBase`) để máy chủ kế thừa và `override`. Nếu đổi tên thủ tục trong `.proto` mà quên sửa service thì trình biên dịch báo lỗi ngay (`CS0115`).
- **`GrpcServices="Client"`:** Sinh các lớp message cùng lớp client stub (`CalculatorClient`, `GradingServiceClient`) để phía gọi thực hiện lời gọi từ xa. Trong `EduSubmit`, `Submission.GrpcApi` là một Web API nhưng vẫn cài bộ gói máy khách gRPC và khai báo `GrpcServices="Client"` vì nó phục vụ REST ra ngoài nhưng **gọi gRPC vào bên trong**.
- Cả hai phía trỏ tới **cùng một tệp `.proto`** giúp hợp đồng luôn đồng nhất, không bao giờ lệch tên trường hay kiểu dữ liệu giữa hai tiến trình.

### 2.4. Phân biệt API hướng máy khách (bên ngoài) và API nội bộ (bên trong)

gRPC **không thay thế REST**: một hệ thống chuẩn dùng **REST/GraphQL ở cửa trước** và **gRPC ở phía sau**.

| Tiêu chí | API hướng máy khách (Cửa trước — `Submission.GrpcApi :5000`) | API nội bộ (Cửa sau — `Grading.GrpcService :5101`, `CalcGrpcService :5200`) |
|---|---|---|
| **Mục đích** | Phục vụ trình duyệt, ứng dụng di động, PowerShell / REST Client | Giao tiếp giữa các dịch vụ bên trong hệ thống sau tường lửa |
| **Định dạng & Giao thức** | JSON (văn bản, người đọc được) trên HTTP/1.1 hoặc HTTP/2 | Protobuf (nhị phân, gọn) trên HTTP/2 |
| **Hợp đồng & Kiểm tra kiểu** | OpenAPI / DTO, kiểm tra chủ yếu lúc chạy (runtime) | Tệp `.proto`, sinh mã tự động, kiểm tra kiểu lúc biên dịch (compile-time) |
| **Streaming** | Hạn chế (SSE, WebSocket/SignalR riêng) | Có sẵn (Server, Client, Hai chiều) |
| **Truy cập từ trình duyệt** | Gọi trực tiếp được | Không gọi trực tiếp (trình duyệt gửi HTTP/1.1 nhận ngay `400 HTTP/2 only`) |

### 2.5. Bảng số đo thực tế JSON so với Protobuf và giải thích

Số đo trực tiếp từ `Submission.GrpcClient` (Bước E7) với cùng một bài nộp (`submissionId = 1001`, `assignmentId = 1`, `studentId = "SV001"`, `answerText` 60 ký tự: `"gRPC dung hop dong .proto de tao client stub va server stub."`):

| Hạng mục đo | REST / JSON | gRPC / Protobuf | Tỷ lệ (Protobuf / JSON) | Giải thích |
|---|---:|---:|---:|---|
| **Nội dung 1 yêu cầu** *(đo thật Bước E7)* | `134 B` | `79 B` *(74 B + 5 B khung gRPC)* | **59.0%** | Protobuf bỏ toàn bộ tên trường JSON, chỉ truyền tag số thứ tự trường + giá trị nhị phân nên gọn hơn ~41%. |
| **Nội dung 1 phản hồi** *(đo thật Bước E7)* | `127 B` | `84 B` *(79 B + 5 B khung gRPC)* | **66.1%** | Chuỗi `feedback` và `grader` chiếm phần lớn nội dung phản hồi nhưng Protobuf vẫn nhỏ hơn đáng kể. |
| **Tổng 1 lượt gọi (yêu cầu + phản hồi)** *(đo thật Bước E7)* | `261 B` | `163 B` | **62.5%** | Tiết kiệm `98 byte` (~37.5%) trên mỗi lượt chấm bài. |
| **100 lần gọi — byte trên socket** *(tham khảo BT3)* | `53.584 B` | `43.500 B` | **81.2%** | Tính thêm header và khung HTTP/2 khiến chênh lệch hẹp lại nhưng gRPC vẫn tiết kiệm gần 19% băng thông. |
| **100 lần gọi — thời gian (cùng máy)** *(tham khảo BT3)* | `24–78 ms` | `62–68 ms` | Tương đương | Gói nhỏ chạy trên cùng máy (`localhost`) thì gRPC **không tự động nhanh hơn** REST; lợi thế tốc độ của gRPC chỉ thể hiện rõ qua mạng thật, gọi song song nhiều luồng, thông điệp lớn hoặc streaming. |

---

## 3. Phần A — Thực hành 8 bước `CalcGrpc` (Bước 1 → Bước 8)

### Bảng tổng hợp 8 bước `CalcGrpc`

| Bước | Nội dung thực hiện | Câu hỏi | Commit Git | Minh chứng |
|---:|---|---|---|---|
| **1** | Tạo solution `CalcGrpc.slnx`, 2 project (`web` & `console`), cài gói gRPC, `.gitignore` | ⑤ | `657e899` — `Bai5 - B1: tao solution CalcGrpc` | [CalcGrpc-Buoc-1-Tao-solution.jpg](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-1-Tao-solution.jpg) |
| **2** | Viết hợp đồng `calculator.proto` (5 rpc: 4 Unary + 1 Server streaming; 4 message) | ② ③ | `75c45c1` — `Bai5 - B2: viet hop dong calculator.proto` | [CalcGrpc-Buoc-2-Hop-dong-calculator-proto.jpg](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-2-Hop-dong-calculator-proto.jpg) |
| **3** | Khai báo `<Protobuf>` Server/Client trong `.csproj`, build sinh `Calculator.cs` & `CalculatorGrpc.cs` | ⑤ | `9205352` — `Bai5 - B3: sinh ma tu proto` | [CalcGrpc-Buoc-3-Sinh-ma-tu-proto.jpg](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-3-Sinh-ma-tu-proto.jpg) |
| **4** | Hiện thực `CalculatorService : Calculator.CalculatorBase` (4 phép tính + chia 0 ném `InvalidArgument`) | ② ④ | `1a7a7bd` — `Bai5 - B4: hien thuc CalculatorService` | [CalcGrpc-Buoc-4-Hien-thuc-CalculatorService.jpg](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-4-Hien-thuc-CalculatorService.jpg) |
| **5** | Cấu hình `Program.cs` (`AddGrpc`, `MapGrpcService`) và Kestrel `Protocols = Http2` (`:5200`) | ⑤ | `c948cf1` — `Bai5 - B5: cau hinh may chu gRPC HTTP2` | [CalcGrpc-Buoc-5-Cau-hinh-may-chu-HTTP2.jpg](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-5-Cau-hinh-may-chu-HTTP2.jpg) |
| **6** | Máy khách console tạo `GrpcChannel` → `CalculatorClient` → gọi 4 phép tính Unary | ① | `e34b99b` — `Bai5 - B6: may khach goi unary` | [CalcGrpc-Buoc-6-May-khach-goi-unary.jpg](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-6-May-khach-goi-unary.jpg) · [log](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-6-Ket-qua-chay-unary.txt) |
| **7** | Xử lý 3 cơ chế chống treo: `InvalidArgument` (chia 0), `DeadlineExceeded`, `Cancelled` | ④ | `a998445` — `Bai5 - B7: xu ly loi deadline va huy` | [CalcGrpc-Buoc-7-Loi-deadline-va-huy.jpg](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-7-Loi-deadline-va-huy.jpg) · [log](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-7-Ket-qua-loi-deadline-huy.txt) |
| **8** | Cài đặt Server Streaming `MultiplicationTable` (bảng 7 đủ 10 dòng; bảng 9 deadline 700 ms dừng sau 4 dòng) | ② | `b044cf5` — `Bai5 - B8: server streaming` | [CalcGrpc-Buoc-8-Server-streaming-bang-cuu-chuong.jpg](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-8-Server-streaming-bang-cuu-chuong.jpg) · [log](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-8-Ket-qua-server-streaming.txt) |

### Kết quả chạy thực tế `CalcGrpc`

```text
Da ket noi den CalcGrpcService tai http://localhost:5200.
Add(10, 20) = 30
Subtract(10, 3) = 7
Multiply(7, 8) = 56
Divide(100, 4) = 25
Divide(10, 0) -> Loi RPC: InvalidArgument - Khong the chia cho 0.
Add voi deadline qua khu -> Loi RPC: DeadlineExceeded
Add bi huy -> Loi RPC: Cancelled

Server streaming: bang cuu chuong 7
nhan dong  1: 7 x 1 = 7
...
nhan dong 10: 7 x 10 = 70

Luồng co deadline 700 ms, moi dong 200 ms
nhan dong  1: 9 x 1 = 9
nhan dong  2: 9 x 2 = 18
nhan dong  3: 9 x 3 = 27
nhan dong  4: 9 x 4 = 36
-> Loi RPC: DeadlineExceeded sau 4 dong
```

### Ảnh minh chứng `CalcGrpc` (Bước 1 → Bước 8)

#### Bước 1 — Tạo solution và cài gói NuGet
![CalcGrpc Bước 1](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-1-Tao-solution.jpg)

#### Bước 2 — Hợp đồng `calculator.proto`
![CalcGrpc Bước 2](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-2-Hop-dong-calculator-proto.jpg)

#### Bước 3 — Mã sinh tự động từ `.proto`
![CalcGrpc Bước 3](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-3-Sinh-ma-tu-proto.jpg)

#### Bước 4 — Hiện thực `CalculatorService`
![CalcGrpc Bước 4](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-4-Hien-thuc-CalculatorService.jpg)

#### Bước 5 — Cấu hình máy chủ gRPC HTTP/2 (`:5200`)
![CalcGrpc Bước 5](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-5-Cau-hinh-may-chu-HTTP2.jpg)

#### Bước 6 — Máy khách gọi Unary
![CalcGrpc Bước 6](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-6-May-khach-goi-unary.jpg)

#### Bước 7 — Xử lý lỗi, deadline và hủy lời gọi
![CalcGrpc Bước 7](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-7-Loi-deadline-va-huy.jpg)

#### Bước 8 — Server Streaming bảng cửu chương
![CalcGrpc Bước 8](anh%20minh%20chung/CalcGrpc/CalcGrpc-Buoc-8-Server-streaming-bang-cuu-chuong.jpg)

---

## 4. Phần B — Thực hành 8 bước `EduSubmit gRPC` (Bước E1 → Bước E8) & BT1

### Kiến trúc luồng xử lý EduSubmit gRPC

```text
[PowerShell / REST Client] ──REST/JSON (:5000)──> [Submission.GrpcApi]
                                                        │ gRPC/Protobuf (HTTP/2)
                                                        ▼
[Submission.GrpcClient]   ──gRPC/Protobuf (:5101)──> [Grading.GrpcService + GradingHistoryStore]
```

### Bảng tổng hợp 8 bước `EduSubmit gRPC`

| Bước | Nội dung thực hiện | Câu hỏi | Commit Git | Minh chứng |
|---:|---|---|---|---|
| **E1** | Tạo solution `GrpcSubmissionSystem.slnx` với 3 project (`Grading.GrpcService`, `Submission.GrpcApi`, `Submission.GrpcClient`), cài gói NuGet và `.gitignore` | ⑤ | `57f9728` — `Bai5 - E1: tao solution` | [GrpcSubmissionSystem-Buoc-1-Tao-solution.jpg](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-1-Tao-solution.jpg) |
| **E2** | Viết `grading.proto` (`package edusubmit.grading`) và khai báo `<Protobuf>` Server/Client cho 3 project, build sinh mã 0 lỗi | ② ③ | `a21cdad` — `Bai5 - E2: grading.proto` | [GrpcSubmissionSystem-Buoc-2-Hop-dong-grading-proto.jpg](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-2-Hop-dong-grading-proto.jpg) |
| **E3** | Hiện thực `GradingService` chấm điểm theo độ dài sau `Trim()` (`≥80→10`, `≥40→8`, `≥12→6`, còn lại `3`), cấu hình `AddGrpc`, `MapGrpcService`, Kestrel `Http2` (`:5101`) | ② ⑤ | `6603d82` — `Bai5 - E3: GradingService va HTTP2` | [GrpcSubmissionSystem-Buoc-3-Dich-vu-cham-GradingService-HTTP2.jpg](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-3-Dich-vu-cham-GradingService-HTTP2.jpg) |
| **E4** | Cấu hình `Submission.GrpcApi`: đọc `"GradingUrl"` từ `appsettings.json`, đăng ký `GrpcChannel` và `GradingServiceClient` vào DI dạng `Singleton`, `GET /` | ⑤ | `6b24e4f` — `Bai5 - E4: Submission.GrpcApi DI va GrpcChannel` | [GrpcSubmissionSystem-Buoc-4-SubmissionApi-DI-GrpcChannel.jpg](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-4-SubmissionApi-DI-GrpcChannel.jpg) |
| **E5** | Xây dựng `POST /api/submissions`: đổi JSON → Protobuf, gọi `GradeSubmissionAsync` (`deadline` 3 s), trả JSON hoặc `503` khi dịch vụ chấm lỗi | ① ④ | `aa45d0a` — `Bai5 - E5: POST api submissions goi gRPC` | [GrpcSubmissionSystem-Buoc-5-Endpoint-POST-submissions.jpg](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-5-Endpoint-POST-submissions.jpg) |
| **E6** | Tạo [requests.http](../GrpcSubmissionSystem/requests.http) (9 ca REST ở cổng `5000`) và chạy thật 3 cửa sổ, quan sát log hai dịch vụ | ① | `7cad1ff` — `Bai5 - E6: chay thu hai dich vu va requests.http` | [GrpcSubmissionSystem-Buoc-6-Chay-3-cua-so-REST-goi-gRPC.jpg](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-6-Chay-3-cua-so-REST-goi-gRPC.jpg) · [log](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-6-Ket-qua-chay-REST-gRPC.txt) |
| **E7** | Viết `Submission.GrpcClient` gọi gRPC trực tiếp `:5101` và đo JSON (`134 B`) vs Protobuf (`79 B`), in chuỗi hex | ③ | `af58148` — `Bai5 - E7: Submission.GrpcClient do JSON va Protobuf` | [GrpcSubmissionSystem-Buoc-7-Client-do-JSON-va-Protobuf.jpg](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-7-Client-do-JSON-va-Protobuf.jpg) · [log](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-7-Ket-qua-do-JSON-Protobuf.txt) |
| **E8** | Phá thử (tắt dịch vụ chấm → `503`, sửa lỗi thiếu `answerText` từ `500` → `400`) và hoàn thiện **BT1 `GetSubmissionHistory`** (gRPC + REST) | ④ | `a815646` — `Bai5 - E8: pha thu va BT1 GetSubmissionHistory` | [GrpcSubmissionSystem-Buoc-8-Pha-thu-va-BT1-Lich-su-cham.jpg](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-8-Pha-thu-va-BT1-Lich-su-cham.jpg) · [log](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-8-Ket-qua-pha-thu-BT1.txt) |

### Tệp kiểm thử REST (`../GrpcSubmissionSystem/requests.http`)

Tệp [requests.http](../GrpcSubmissionSystem/requests.http) gồm **9 ca REST** ở cổng `5000` (vượt chuẩn ≥ 6 ca):
1. `GET /` (`200 OK`).
2. `POST /api/submissions` với câu trả lời 60 ký tự (`200 OK`, `score = 8`, `grader = Grading.GrpcService`).
3. `POST /api/submissions` với câu trả lời ngắn `"ok"` (`200 OK`, `score = 3`).
4. `POST /api/submissions` với câu trả lời dài ≥ 80 ký tự (`200 OK`, `score = 10`).
5. `POST /api/submissions` thiếu `answerText` (trước sửa `500 ArgumentNullException`, sau sửa `400 Bad Request`).
6. `POST /api/submissions` với JSON hỏng cú pháp (`400 Bad Request`).
7. `GET /api/submissions` sai phương thức HTTP (`405 Method Not Allowed`).
8. `POST /api/submissions` kèm ghi chú tắt `Grading.GrpcService` ở cổng `5101` (`503 Service Unavailable`).
9. `GET /api/submissions/history/SV001` — gọi **BT1 `GetSubmissionHistory`** qua cổng REST.

### Ảnh minh chứng `EduSubmit gRPC` (Bước E1 → Bước E8)

#### Bước E1 — Solution 3 project và cài gói NuGet
![GrpcSubmissionSystem Bước 1](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-1-Tao-solution.jpg)

#### Bước E2 — Hợp đồng `grading.proto` và `<Protobuf>` Server/Client
![GrpcSubmissionSystem Bước 2](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-2-Hop-dong-grading-proto.jpg)

#### Bước E3 — `GradingService` và Kestrel HTTP/2 (`:5101`)
![GrpcSubmissionSystem Bước 3](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-3-Dich-vu-cham-GradingService-HTTP2.jpg)

#### Bước E4 — `Submission.GrpcApi` đăng ký `GrpcChannel` và `GradingServiceClient` vào DI
![GrpcSubmissionSystem Bước 4](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-4-SubmissionApi-DI-GrpcChannel.jpg)

#### Bước E5 — Endpoint `POST /api/submissions` (JSON → Protobuf → gRPC → JSON)
![GrpcSubmissionSystem Bước 5](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-5-Endpoint-POST-submissions.jpg)

#### Bước E6 — Chạy thật 3 cửa sổ và log hai dịch vụ
![GrpcSubmissionSystem Bước 6](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-6-Chay-3-cua-so-REST-goi-gRPC.jpg)

#### Bước E7 — `Submission.GrpcClient` gọi trực tiếp `:5101` và đo JSON vs Protobuf
![GrpcSubmissionSystem Bước 7](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-7-Client-do-JSON-va-Protobuf.jpg)

#### Bước E8 — Phá thử & BT1 `GetSubmissionHistory`
![GrpcSubmissionSystem Bước 8](anh%20minh%20chung/GrpcSubmissionSystem/GrpcSubmissionSystem-Buoc-8-Pha-thu-va-BT1-Lich-su-cham.jpg)

---

## 5. Bảng mã trạng thái gRPC (`StatusCode`)

Trên đường truyền HTTP/2, mã HTTP của các lời gọi gRPC hầu như luôn là `200`, còn mã trạng thái thực sự đi trong trailer `grpc-status`:

| `StatusCode` (gRPC) | Gần với HTTP | Khi nào xảy ra | Đã gặp trong Bài 5 |
|---|---:|---|---|
| `OK` | `200` | Thành công | `Add(10, 20) = 30`; `GradeSubmission` trả điểm 8 / 10 |
| `InvalidArgument` | `400` | Dữ liệu đầu vào sai | Chia cho 0; `Number = 10`; BT1 `student_id` rỗng |
| `Unimplemented` | `501` | Thủ tục không có / chưa `override` | Khai báo `rpc` mới trong `.proto` chưa cài ở máy chủ |
| `Unavailable` | `503` | Không kết nối được máy chủ | Tắt `CalcGrpcService` hoặc `Grading.GrpcService` |
| `DeadlineExceeded` | `504` | Quá hạn chót (`deadline`) | `Add` deadline `-1 ms`; luồng bảng 9 deadline `700 ms`; API quá hạn 3 s |
| `Cancelled` | `499` | Bên gọi chủ động hủy | `cts.Cancel()` trong `CalcGrpcClient`; `HttpContext.RequestAborted` |
| `Internal` | `500` | Lỗi giao thức / ngoại lệ nội bộ | Xóa cấu hình `Protocols = Http2` gây `HTTP_1_1_REQUIRED` |

---

## 6. Bảng Phá thử (Dự đoán trước — Chạy sau)

### 6.1. Phá thử `CalcGrpc`

| STT | Thao tác phá thử | Dự đoán (trước khi chạy) | Kết quả thật | Giải thích |
|---:|---|---|---|---|
| 1 | Mở `http://localhost:5200` trực tiếp bằng trình duyệt | Trình duyệt không đọc được gRPC hoặc báo lỗi phiên bản HTTP | HTTP `400`: `"HTTP/1.x request ... HTTP/2 only endpoint"` | Dịch vụ gRPC ép Kestrel chỉ chạy HTTP/2, còn trình duyệt gửi HTTP/1.1 khi dùng `http://`. |
| 2 | Xóa khối `"Kestrel"` (`"Protocols": "Http2"`) trong `appsettings.json` | Máy khách không đàm phán được HTTP/2 và văng lỗi giao thức | `StatusCode.Internal` (`HTTP_1_1_REQUIRED`) | Chạy không TLS (`http://`) bắt buộc phải ép `Http2` cho Kestrel. |
| 3 | Tắt máy chủ `CalcGrpcService` rồi chạy `CalcGrpcClient` | Máy khách báo không thể kết nối tới cổng `5200` | `StatusCode.Unavailable`: `"Error connecting to subchannel."` | Không có tiến trình lắng nghe tại `:5200`; khác gọi hàm cục bộ, RPC luôn có nguy cơ mất kết nối. |
| 4 | Trong `.proto` phía máy khách, đổi **số thứ tự**: `a = 2; b = 1` | Có thể báo lỗi hoặc làm kết quả bị tráo ngược `a` và `b` | Không có lỗi nào báo; `Subtract(10, 3) = -7`, `Divide(100, 4) = 0.04` | Protobuf chỉ gửi **số thứ tự trường** trên dây → đổi số làm hoán đổi dữ liệu im lặng. |
| 5 | Trong `.proto` phía máy khách, đổi **tên**: `so_thu_nhat = 1; so_thu_hai = 2` | Giữ đúng số thứ tự thì kết quả vẫn chính xác | `Subtract(10, 3) = 7`, `Divide(100, 4) = 25` (đúng) | Tên trường không đi trên dây, chỉ dùng lúc sinh mã C#. |
| 6 | Gọi `MultiplicationTable` với `Number = 10` | Máy chủ từ chối với mã lỗi tham số sai | `StatusCode.InvalidArgument`: `"So phai tu 1 den 9."` | Máy chủ kiểm tra miền giá trị đầu vào và ném `RpcException` chuẩn. |
| 7 | Đổi `rpc Add` thành `Cong` trong `.proto` mà không sửa `CalculatorService.cs` | Trình biên dịch phát hiện lệch hợp đồng và báo lỗi build | Lỗi build `CS0115: no suitable method found to override` | Lệch hợp đồng bị phát hiện ngay ở thời điểm biên dịch (compile-time). |

### 6.2. Phá thử `EduSubmit gRPC`

| STT | Thao tác phá thử | Dự đoán (trước khi chạy) | Kết quả thật | Giải thích |
|---:|---|---|---|---|
| 1 | Tắt `Grading.GrpcService` (`:5101`) rồi gửi `POST /api/submissions` tới `:5000` | API biên không kết nối được dịch vụ chấm và trả `503` | `HTTP 503 Service Unavailable` (`"title": "Dich vu cham bai khong phan hoi"`) | Cổng biên bắt `RpcException` và trả mã `503` rõ ràng thay vì để lỗi `500`. |
| 2 | Đổi `"GradingUrl"` sang cổng sai (`http://localhost:5999`) | Không có dịch vụ ở `:5999`, API biên trả `503` | `HTTP 503 Service Unavailable` (`gRPC Unavailable: Error connecting to subchannel.`) | Địa chỉ nội bộ sai khiến kênh gRPC không thể thiết lập kết nối. |
| 3 | Gửi JSON **thiếu `answerText`** *(lỗi thật của code giáo trình ở E5)* | Có thể phát sinh lỗi `null` khi gán sang chuỗi Protobuf | **Trước khi sửa (E5):** `HTTP 500` (`ArgumentNullException`). **Sau khi sửa (E8):** `HTTP 400 Bad Request` (`"Thieu truong answerText."`) | Chuỗi Protobuf không nhận `null`. Đã khắc phục trong `Submission.GrpcApi` bằng kiểm tra `request.AnswerText is null` trả `400` và gán dự phòng `request.AnswerText ?? ""`. |
| 4 | Gửi JSON hỏng / thiếu `Content-Type` / gọi `GET /api/submissions` | Phần REST cổng `5000` xử lý giống Minimal API Bài 2 | Lần lượt trả `400 Bad Request` / `415 Unsupported Media Type` / `405 Method Not Allowed` | Tầng biên là REST chuẩn ASP.NET Core, chặn yêu cầu sai trước khi gọi gRPC. |
| 5 | Mở `http://localhost:5101` bằng trình duyệt hoặc `curl --http1.1` | Dịch vụ chấm từ chối vì chỉ nói HTTP/2 | `HTTP/1.1 400 Bad Request`: `"An HTTP/1.x request was sent to an HTTP/2 only endpoint."` | Dịch vụ chấm là API nội bộ chỉ hỗ trợ HTTP/2 + Protobuf. |
| 6 | Xóa khối `"Kestrel"` của `Grading.GrpcService` | Không đàm phán được HTTP/2 trên `http://` | API biên trả `503` (`gRPC Internal: HTTP_1_1_REQUIRED`) | Thiếu cấu hình ép `Protocols = Http2` trên endpoint không TLS. |
| 7 | Gọi BT1 `GetSubmissionHistory` với `student_id = ""` | Máy chủ chấm kiểm tra rỗng và ném `InvalidArgument` | `RpcException`: `StatusCode.InvalidArgument - Thieu student_id.` (REST trả `400`) | Dịch vụ chấm xác thực tham số đầu vào trước khi truy vấn kho lịch sử. |

---

## 7. Hướng dẫn build và chạy chương trình

### Chạy Phần A — `CalcGrpc` (tại thư mục `Bai5/CalcGrpc`)

```powershell
# Build kiểm tra
dotnet build CalcGrpc.slnx

# Terminal 1: Máy chủ CalcGrpcService (cổng 5200)
dotnet run --project src/CalcGrpcService --urls http://localhost:5200

# Terminal 2: Máy khách CalcGrpcClient
dotnet run --project src/CalcGrpcClient -- http://localhost:5200
```

### Chạy Phần B — `EduSubmit gRPC` (tại thư mục `Bai5/GrpcSubmissionSystem`)

```powershell
# Build kiểm tra
dotnet build GrpcSubmissionSystem.slnx

# Cửa sổ 1: Dịch vụ chấm gRPC (HTTP/2, cổng 5101)
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101

# Cửa sổ 2: Cổng biên REST -> gRPC (cổng 5000)
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000

# Cửa sổ 3: Gửi bài qua REST bằng PowerShell
Invoke-RestMethod -Method Post -Uri http://localhost:5000/api/submissions -ContentType "application/json" -Body '{"assignmentId":1,"studentId":"SV001","answerText":"gRPC dung hop dong .proto de tao client stub va server stub."}'

# Chạy máy khách console gọi trực tiếp :5101, đo JSON/Protobuf và kiểm thử BT1
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101
```

---

## 8. Lịch sử Commit (Git)

Toàn bộ bài làm được commit theo từng bước rõ ràng, không chứa thư mục `bin/` hay `obj/`:

```text
# Phần B: EduSubmit gRPC (8 bước E1 -> E8 + BT1)
a815646 Bai5 - E8: pha thu va BT1 GetSubmissionHistory
af58148 Bai5 - E7: Submission.GrpcClient do JSON va Protobuf
7cad1ff Bai5 - E6: chay thu hai dich vu va requests.http
aa45d0a Bai5 - E5: POST api submissions goi gRPC
6b24e4f Bai5 - E4: Submission.GrpcApi DI va GrpcChannel
6603d82 Bai5 - E3: GradingService va HTTP2
a21cdad Bai5 - E2: grading.proto
57f9728 Bai5 - E1: tao solution

# Phần A: CalcGrpc (8 bước B1 -> B8)
b044cf5 Bai5 - B8: server streaming
a998445 Bai5 - B7: xu ly loi deadline va huy
e34b99b Bai5 - B6: may khach goi unary
c948cf1 Bai5 - B5: cau hinh may chu gRPC HTTP2
1a7a7bd Bai5 - B4: hien thuc CalculatorService
9205352 Bai5 - B3: sinh ma tu proto
75c45c1 Bai5 - B2: viet hop dong calculator.proto
657e899 Bai5 - B1: tao solution CalcGrpc
```
