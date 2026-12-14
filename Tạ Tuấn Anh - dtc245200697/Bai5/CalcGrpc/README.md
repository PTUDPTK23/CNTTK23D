# Bài 5: Giao tiếp giữa các dịch vụ với gRPC — Thực hành 8 bước `CalcGrpc`

## Thông tin sinh viên

- **Họ và tên:** Tạ Tuấn Anh
- **Mã sinh viên:** DTC245200697
- **Lớp:** CNTTK23D
- **Môn học:** Phát triển ứng dụng phân tán — Trường Đại học Công nghệ Thông tin và Truyền thông (ICTU)
- **Giảng viên:** TS. Dương Thu Mây
- **Phạm vi thực hiện:** Hoàn thành đầy đủ **từ Bước 1 đến Bước 8** trong quy trình 8 bước xây dựng ứng dụng **CalcGrpc** (Phần 2 — Bài 5).

---

## 1. Tổng quan bài thực hành

`CalcGrpc` là ứng dụng minh họa giao tiếp **gRPC** gồm hai tiến trình độc lập viết bằng .NET 10:

- **Máy chủ gRPC (`CalcGrpcService`)**: Ứng dụng ASP.NET Core cấu hình Kestrel chạy **HTTP/2** (không TLS) tại `http://localhost:5200`, cung cấp 4 phép tính số học cơ bản theo kiểu **Unary** (`Add`, `Subtract`, `Multiply`, `Divide`) và 1 thủ tục in bảng cửu chương theo kiểu **Server Streaming** (`MultiplicationTable`).
- **Máy khách Console (`CalcGrpcClient`)**: Kết nối tới máy chủ thông qua `GrpcChannel` và `Calculator.CalculatorClient` (sinh tự động từ hợp đồng `calculator.proto`), gọi đầy đủ các phép tính unary, kiểm chứng xử lý lỗi (`InvalidArgument`), hạn chót (`DeadlineExceeded`), hủy lời gọi (`Cancelled`) và đọc luồng dữ liệu **Server Streaming** (cả trường hợp chạy hết 10 dòng và trường hợp bị `deadline` cắt giữa chừng).

> **Nguyên tắc cốt lõi của gRPC (Contract-First):** Viết hợp đồng `.proto` trước, để công cụ `Grpc.Tools` sinh mã cho cả hai phía (Server & Client), sau đó lập trình viên chỉ điền phần nghiệp vụ ở hai đầu.

---

## 2. Cấu trúc thư mục và công nghệ sử dụng

### Cấu trúc dự án

```text
CalcGrpc/
├─ CalcGrpc.slnx                                  # Solution quản lý 2 project
├─ .gitignore                                     # Loại trừ bin/, obj/ khỏi Git
├─ README.md                                      # Tài liệu báo cáo và minh chứng 8 bước
├─ anh minh chung/                                # Ảnh chụp và log kết quả từ Bước 1 đến Bước 8
│  ├─ step-1-solution.jpg
│  ├─ step-2-proto.jpg
│  ├─ step-3-generated-code.jpg
│  ├─ step-4-service.jpg
│  ├─ step-5-host.jpg
│  ├─ step-6-unary.jpg
│  ├─ step-6-unary-output.txt
│  ├─ step-7-errors.jpg
│  ├─ step-7-errors-output.txt
│  ├─ step-8-streaming.jpg
│  └─ step-8-streaming-output.txt
└─ src/
   ├─ CalcGrpcService/                            # Máy chủ gRPC (ASP.NET Core, cổng 5200)
   │  ├─ Protos/
   │  │  └─ calculator.proto                      # Hợp đồng gRPC duy nhất dùng chung
   │  ├─ Services/
   │  │  └─ CalculatorService.cs                  # Kế thừa Calculator.CalculatorBase
   │  ├─ Program.cs                               # AddGrpc(), MapGrpcService<CalculatorService>()
   │  ├─ appsettings.json                         # Ép Kestrel chạy Protocols = "Http2"
   │  └─ CalcGrpcService.csproj                   # GrpcServices="Server"
   └─ CalcGrpcClient/                             # Máy khách gRPC (Console App)
      ├─ Program.cs                               # GrpcChannel -> CalculatorClient -> gọi RPC
      └─ CalcGrpcClient.csproj                    # Trỏ tới ..\CalcGrpcService\Protos\calculator.proto (GrpcServices="Client")
```

### Các gói NuGet đã cài đặt

| Gói NuGet | Phiên bản trong dự án | Cài vào | Vai trò |
|---|---:|---|---|
| `Grpc.AspNetCore` | `2.85.0` | `CalcGrpcService` | Gói "tất cả trong một": chạy dịch vụ gRPC trên ASP.NET Core, đã bao gồm `Google.Protobuf` và `Grpc.Tools` |
| `Google.Protobuf` | `3.37.0` | `CalcGrpcClient` | Thư viện đóng gói (marshalling) và mở gói (unmarshalling) dữ liệu Protobuf nhị phân |
| `Grpc.Net.Client` | `2.85.0` | `CalcGrpcClient` | Cung cấp `GrpcChannel`, gọi thủ tục gRPC qua `HttpClient` trên HTTP/2 |
| `Grpc.Tools` | `2.86.0` | `CalcGrpcClient` | Biên dịch tệp `.proto` thành mã C# mỗi lần `dotnet build` (chỉ dùng lúc biên dịch) |

---

## 3. Cơ sở lý thuyết & Giải thích thiết kế gRPC

### 3.1. Luồng một lời gọi RPC và ba trụ cột của gRPC

**RPC (Remote Procedure Call)** giúp lời gọi hàm tới một máy/tiến trình khác trông giống như gọi hàm cục bộ (`await client.AddAsync(req)`). Đằng sau đó, hai lớp mã trung gian được sinh tự động (**client stub** và **server stub**) đảm nhận toàn bộ phần đóng gói và truyền mạng:

```text
[CalcGrpcClient] ──(1) gọi hàm──> [CalculatorClient (SINH)] ──(2) marshalling Protobuf──>
  ──(3) HTTP/2 (/calc.Calculator/Add)──> [CalculatorBase (SINH)] ──(4) unmarshalling──>
  ──(5) CalculatorService.Add() xử lý & trả CalcReply──> [Đóng gói & gửi ngược về Client]
```

gRPC khắc phục hạn chế của RPC cổ điển dựa trên **ba trụ cột**:

1. **HTTP/2:** Một kết nối TCP dùng chung cho nhiều luồng song song (multiplexing), chia khung nhị phân và nén header bằng HPACK. Khi chạy không TLS (`http://`), máy chủ Kestrel bắt buộc phải cấu hình `"Protocols": "Http2"` nếu không sẽ phát sinh lỗi `HTTP_1_1_REQUIRED`.
2. **Protocol Buffers (Protobuf):** Định dạng tuần tự hóa nhị phân dựa trên hợp đồng `.proto`, kiểm tra kiểu chặt ngay lúc biên dịch (compile-time). Trên đường truyền chỉ gửi **số thứ tự trường (field number)** và giá trị, không gửi tên trường.
3. **Bốn kiểu gọi:** Unary (1 yêu cầu -> 1 phản hồi), Server streaming (1 yêu cầu -> luồng phản hồi), Client streaming (luồng yêu cầu -> 1 phản hồi) và Bidirectional streaming (hai luồng độc lập).

### 3.2. Năm câu hỏi thiết kế gRPC áp dụng cho `CalcGrpc`

| # | Câu hỏi thiết kế | Thiết kế trong `CalcGrpc` |
|---|---|---|
| ① | **Ranh giới** *(Ai gọi ai? Nội bộ hay bên ngoài? Có cần chờ kết quả?)* | `CalcGrpcClient` gọi trực tiếp tới `CalcGrpcService` qua giao thức gRPC nội bộ (HTTP/2 + Protobuf). Các phép tính `Add`, `Subtract`, `Multiply`, `Divide` cần kết quả ngay nên dùng lời gọi Unary đồng bộ về logic (`await` nhả luồng trong lúc chờ mạng); `MultiplicationTable` nhận kết quả liên tiếp theo thời gian nên dùng Server Streaming. Trình duyệt không gọi thẳng dịch vụ gRPC này. |
| ② | **Thủ tục** *(Tên rpc là động từ/hành động gì? Unary hay streaming?)* | Khai báo 5 thủ tục trong `service Calculator`: 4 thủ tục **Unary** (`Add`, `Subtract`, `Multiply`, `Divide`) và 1 thủ tục **Server Streaming** (`MultiplicationTable`). |
| ③ | **Thông điệp** *(Message vào/ra có trường nào, kiểu gì, số thứ tự mấy?)* | 4 message: `CalcRequest` (`double a = 1; double b = 2`), `CalcReply` (`double result = 1`), `TableRequest` (`int32 number = 1; int32 delay_ms = 2`), `TableRow` (`int32 step = 1; string line = 2`). Số thứ tự trường là định danh nhị phân cố định trên dây, **không được thay đổi** sau khi phát hành; chỉ có thể đổi tên hoặc thêm trường mới với số mới. |
| ④ | **Lỗi và thời gian** *(StatusCode nào cho dữ liệu sai? Deadline bao lâu? Hủy khi nào?)* | Dữ liệu đầu vào sai (chia cho 0 hoặc `number` ngoài khoảng `1..9`) ném `RpcException` với `StatusCode.InvalidArgument` kèm thông điệp rõ ràng. Mọi lời gọi nội bộ đều hỗ trợ `deadline` (`DeadlineExceeded`) và `CancellationToken` (`Cancelled`); đặt đồng thời cả hai thì điều kiện nào đến trước sẽ thắng và lan truyền sang `context.CancellationToken` phía máy chủ để dừng sớm. |
| ⑤ | **Kết nối** *(Địa chỉ dịch vụ? Ai giữ tệp `.proto`? Bên nào Server, bên nào Client?)* | Máy chủ lắng nghe tại `http://localhost:5200` (Kestrel `Protocols = Http2`). Một tệp hợp đồng duy nhất đặt tại `src/CalcGrpcService/Protos/calculator.proto`. `CalcGrpcService` khai báo `GrpcServices="Server"`, còn `CalcGrpcClient` trỏ đường dẫn tương đối `..\CalcGrpcService\Protos\calculator.proto` với `GrpcServices="Client"`. |

### 3.3. Vì sao cần `GrpcServices="Server"` và `GrpcServices="Client"`?

Trong hệ thống dùng chung **một tệp `.proto` duy nhất**, `Grpc.Tools` đọc thuộc tính `GrpcServices` trong `.csproj` mỗi khi `dotnet build` để sinh đúng phần mã mỗi phía cần vào thư mục `obj/Debug/net10.0/Protos/` (mã sinh ra không tự sửa và không commit lên Git):

- **`GrpcServices="Server"` (ở `CalcGrpcService.csproj`):** Sinh các lớp message (`Calculator.cs`) và lớp trừu tượng `Calculator.CalculatorBase` (`CalculatorGrpc.cs`) để máy chủ **kế thừa và `override`** các thủ tục nghiệp vụ. Nếu đổi tên thủ tục trong `.proto` mà quên sửa ở `CalculatorService.cs`, trình biên dịch báo lỗi ngay (`CS0115: no suitable method found to override`).
- **`GrpcServices="Client"` (ở `CalcGrpcClient.csproj`):** Sinh các lớp message (`Calculator.cs`) và lớp client stub `Calculator.CalculatorClient` (`CalculatorGrpc.cs`) để máy khách **gọi thủ tục từ xa**. Máy khách không thấy `CalculatorBase`, giúp tách biệt rõ vai trò và giảm mã dư thừa.
- Việc cả hai project cùng tham chiếu một bản `calculator.proto` đảm bảo tính nhất quán hợp đồng: sửa một chỗ thì cả hai phía tự build lại đồng bộ.

### 3.4. Phân biệt API hướng máy khách (bên ngoài) và API nội bộ (bên trong)

gRPC **không thay thế REST** mà phối hợp với REST theo ranh giới hệ thống:

| Tiêu chí | API hướng máy khách (Cửa trước — REST, GraphQL) | API nội bộ (Cửa sau — gRPC) |
|---|---|---|
| **Mục đích** | Phục vụ trình duyệt, ứng dụng di động, bên thứ ba | Giao tiếp tốc độ cao giữa các dịch vụ bên trong hệ thống |
| **Định dạng dữ liệu** | JSON (văn bản, người đọc được, dễ gỡ lỗi bằng tay) | Protobuf (nhị phân, gọn, cần tệp `.proto` mới đọc được) |
| **Giao thức** | HTTP/1.1 hoặc HTTP/2 | HTTP/2 (multiplexing, nén header HPACK) |
| **Hợp đồng & kiểm tra kiểu** | OpenAPI/Swagger hoặc SDL (chủ yếu kiểm tra lúc chạy) | Tệp `.proto`, sinh mã tự động, kiểm tra kiểu lúc biên dịch |
| **Streaming** | Hạn chế (cần thêm SSE hoặc WebSocket/SignalR riêng) | Tích hợp sẵn (Server, Client, Hai chiều) |
| **Ví dụ áp dụng** | Trình duyệt/PowerShell gọi REST API ở cổng biên | Các dịch vụ nội bộ gọi nhau bằng gRPC sau tường lửa |

### 3.5. So sánh kích thước & đặc tính giữa JSON (REST) và Protobuf (gRPC)

Theo số liệu thực nghiệm trong Bài 5 khi gửi cùng một gói dữ liệu bài nộp (`submissionId`, `assignmentId`, `studentId`, `answerText` dài 60 ký tự):

| Phép đo | REST / JSON | gRPC / Protobuf | Nhận xét & Giải thích |
|---|---:|---:|---|
| **Nội dung 1 yêu cầu** | `134 B` | `79 B` *(74 B + 5 B khung gRPC ≈ 59%)* | Protobuf không gửi tên trường (`"submissionId"`, `"answerText"`...), chỉ gửi số thứ tự trường + giá trị nên gọn hơn ~40%. |
| **100 lần gọi (tổng byte trên socket)** | `53.584 B` | `43.500 B` *(≈ 81%)* | Tính thêm header và khung HTTP/2 khiến tỷ lệ chênh lệch hẹp lại nhưng Protobuf vẫn tiết kiệm băng thông hơn rõ rệt. |
| **100 lần gọi (thời gian trên cùng máy)** | `24–78 ms` | `62–68 ms` | Với gói tin nhỏ chạy trên cùng máy (`localhost`), gRPC **không tự động nhanh hơn** REST; lợi thế tốc độ của gRPC thể hiện rõ qua mạng thật, gọi song song nhiều luồng (multiplexing), thông điệp lớn hoặc streaming. |

---

## 4. Chi tiết thực hiện 8 bước `CalcGrpc` và Minh chứng

### Bảng tổng hợp 8 bước

| Bước | Nội dung thực hiện | Câu hỏi thiết kế | Commit Git | Minh chứng |
|---:|---|---|---|---|
| **1** | Tạo solution `CalcGrpc.slnx`, 2 project (`web` & `console`), cài gói gRPC, `.gitignore` | ⑤ | `657e899` — `Bai5 - B1: tao solution CalcGrpc` | [step-1-solution.jpg](anh%20minh%20chung/step-1-solution.jpg) |
| **2** | Viết hợp đồng `src/CalcGrpcService/Protos/calculator.proto` (5 rpc, 4 message) | ② ③ | `75c45c1` — `Bai5 - B2: viet hop dong calculator.proto` | [step-2-proto.jpg](anh%20minh%20chung/step-2-proto.jpg) |
| **3** | Khai báo `<Protobuf>` Server/Client trong `.csproj`, build và kiểm tra mã sinh trong `obj/` | ⑤ | `9205352` — `Bai5 - B3: sinh ma tu proto` | [step-3-generated-code.jpg](anh%20minh%20chung/step-3-generated-code.jpg) |
| **4** | Hiện thực `CalculatorService : Calculator.CalculatorBase` (4 phép tính + kiểm tra chia cho 0) | ② ④ | `1a7a7bd` — `Bai5 - B4: hien thuc CalculatorService` | [step-4-service.jpg](anh%20minh%20chung/step-4-service.jpg) |
| **5** | Cấu hình `Program.cs` (`AddGrpc`, `MapGrpcService`) và Kestrel `Protocols = Http2` | ⑤ | `c948cf1` — `Bai5 - B5: cau hinh may chu gRPC HTTP2` | [step-5-host.jpg](anh%20minh%20chung/step-5-host.jpg) |
| **6** | Viết máy khách console `CalcGrpcClient`: tạo kênh -> tạo client -> gọi 4 phép unary | ① | `e34b99b` — `Bai5 - B6: may khach goi unary` | [step-6-unary.jpg](anh%20minh%20chung/step-6-unary.jpg) · [output](anh%20minh%20chung/step-6-unary-output.txt) |
| **7** | Xử lý 3 cơ chế chống treo: `InvalidArgument` (chia 0), `DeadlineExceeded`, `Cancelled` | ④ | `a998445` — `Bai5 - B7: xu ly loi deadline va huy` | [step-7-errors.jpg](anh%20minh%20chung/step-7-errors.jpg) · [output](anh%20minh%20chung/step-7-errors-output.txt) |
| **8** | Cài đặt Server Streaming `MultiplicationTable` (bảng cửu chương 7 đủ 10 dòng & bảng 9 bị cắt deadline 700 ms) | ② | `b044cf5` — `Bai5 - B8: server streaming` | [step-8-streaming.jpg](anh%20minh%20chung/step-8-streaming.jpg) · [output](anh%20minh%20chung/step-8-streaming-output.txt) |

---

### Chi tiết từng bước

#### Bước 1: Tạo solution hai project và cài gói gRPC cho từng phía
- Khởi tạo solution `CalcGrpc.slnx`, tạo project máy chủ bằng mẫu `dotnet new web` (không dùng mẫu `grpc` để tránh mã mẫu `GreeterService` gây rối và hiểu rõ từng thành phần cấu hình) và project máy khách bằng `dotnet new console`.
- Cài `Grpc.AspNetCore` cho `CalcGrpcService`; cài 3 gói `Google.Protobuf`, `Grpc.Net.Client`, `Grpc.Tools` cho `CalcGrpcClient`; tạo tệp `.gitignore`.
- **Kết quả kiểm tra:** `dotnet build` báo `Build succeeded, 0 Error(s)`.

![Bước 1 - Tạo solution và cài gói](anh%20minh%20chung/step-1-solution.jpg)

#### Bước 2: Viết hợp đồng `calculator.proto` trước khi viết mã C#
- Tạo tệp `src/CalcGrpcService/Protos/calculator.proto` sử dụng `syntax = "proto3"`, `option csharp_namespace = "CalcGrpc"`, `package calc;`.
- **Kiểm tra câu hỏi ② và ③:**
  - Số thủ tục: **5 thủ tục** gồm 4 thủ tục **Unary** (`Add`, `Subtract`, `Multiply`, `Divide` dùng chung cặp `CalcRequest` -> `CalcReply`) và 1 thủ tục **Server Streaming** (`MultiplicationTable` nhận `TableRequest`, trả về `stream TableRow`).
  - Số message: **4 message** (`CalcRequest`, `CalcReply`, `TableRequest`, `TableRow`); trong đó `CalcRequest` có **2 trường** (`double a = 1` và `double b = 2`).

![Bước 2 - Hợp đồng calculator.proto](anh%20minh%20chung/step-2-proto.jpg)

#### Bước 3: Khai báo `<Protobuf>` trong `.csproj`, build và kiểm tra mã sinh
- Trong `CalcGrpcService.csproj`: `<Protobuf Include="Protos\calculator.proto" GrpcServices="Server" />`.
- Trong `CalcGrpcClient.csproj`: `<Protobuf Include="..\CalcGrpcService\Protos\calculator.proto" GrpcServices="Client" />`.
- **Kết quả kiểm tra:** Build 0 lỗi; trong `obj/Debug/net10.0/Protos/` sinh đủ 2 tệp:
  - `Calculator.cs`: chứa các lớp thông điệp `CalcRequest`, `CalcReply`, `TableRequest`, `TableRow` cùng mã tuần tự hóa Protobuf.
  - `CalculatorGrpc.cs`: phía máy chủ có `Calculator.CalculatorBase`; phía máy khách có `Calculator.CalculatorClient` (không xuất hiện `CalculatorBase`).

![Bước 3 - Mã sinh tự động từ proto](anh%20minh%20chung/step-3-generated-code.jpg)

#### Bước 4: Hiện thực `CalculatorService`
- Tạo `src/CalcGrpcService/Services/CalculatorService.cs` kế thừa `Calculator.CalculatorBase`.
- Ghi đè (`override`) 4 phép toán `Add`, `Subtract`, `Multiply`, `Divide`, bọc kết quả đồng bộ bằng `Task.FromResult(...)`.
- Trong `Divide`, kiểm tra `if (request.B == 0)` thì ném `new RpcException(new Status(StatusCode.InvalidArgument, "Khong the chia cho 0."))`.
- **Kết quả kiểm tra:** Build 0 lỗi; thử đổi tên `rpc Add` trong `.proto` thành `Cong` thì trình biên dịch báo ngay lỗi lệch hợp đồng (`no suitable method found to override`).

![Bước 4 - Hiện thực CalculatorService](anh%20minh%20chung/step-4-service.jpg)

#### Bước 5: Cấu hình máy chủ gRPC và HTTP/2
- Trong `src/CalcGrpcService/Program.cs`: đăng ký dịch vụ bằng `builder.Services.AddGrpc()` và ánh xạ tuyến `/calc.Calculator/*` bằng `app.MapGrpcService<CalculatorService>()`.
- Trong `src/CalcGrpcService/appsettings.json`: bổ sung khối `Kestrel.EndpointDefaults.Protocols = "Http2"` để chấp nhận kết nối HTTP/2 không mã hóa TLS.
- **Kết quả kiểm tra:** Máy chủ khởi chạy và lắng nghe thành công tại `http://localhost:5200`.

![Bước 5 - Cấu hình máy chủ HTTP/2](anh%20minh%20chung/step-5-host.jpg)

#### Bước 6: Máy khách gọi thủ tục Unary
- Trong `src/CalcGrpcClient/Program.cs`, thực hiện 3 bước chuẩn:
  1. Tạo kênh: `using var channel = GrpcChannel.ForAddress(serverUrl);`
  2. Tạo client stub: `var client = new Calculator.CalculatorClient(channel);`
  3. Gọi thủ tục bất đồng bộ như gọi hàm cục bộ: `AddAsync`, `SubtractAsync`, `MultiplyAsync`, `DivideAsync` (không cần tự Serialize JSON, không tự ghép URL hay đọc mã HTTP như `HttpClient`).
- **Kết quả thực tế ([step-6-unary-output.txt](anh%20minh%20chung/step-6-unary-output.txt)):**

```text
Da ket noi den CalcGrpcService tai http://localhost:5200.
Add(10, 20) = 30
Subtract(10, 3) = 7
Multiply(7, 8) = 56
Divide(100, 4) = 25
```

![Bước 6 - Máy khách gọi unary](anh%20minh%20chung/step-6-unary.jpg)

#### Bước 7: Ba cơ chế chống "treo" — Mã lỗi, Deadline và Hủy yêu cầu
- Kiểm thử 3 tình huống bất thường mà gọi hàm cục bộ không gặp:
  1. **Mã lỗi nghiệp vụ (`StatusCode.InvalidArgument`):** Gọi `Divide(10, 0)` -> bắt `RpcException`, nhận nguyên mã trạng thái và chi tiết từ máy chủ.
  2. **Hạn chót (`StatusCode.DeadlineExceeded`):** Gọi `Add(1, 2)` với `deadline: DateTime.UtcNow.AddMilliseconds(-1)`.
  3. **Hủy yêu cầu (`StatusCode.Cancelled`):** Tạo `CancellationTokenSource`, gọi `Cancel()` và truyền `Token` vào `AddAsync(3, 4)`.
- **Kết quả thực tế ([step-7-errors-output.txt](anh%20minh%20chung/step-7-errors-output.txt)):**

```text
Divide(10, 0) -> Loi RPC: InvalidArgument - Khong the chia cho 0.
Add voi deadline qua khu -> Loi RPC: DeadlineExceeded
Add bi huy -> Loi RPC: Cancelled
```

![Bước 7 - Xử lý lỗi, deadline và hủy](anh%20minh%20chung/step-7-errors.jpg)

#### Bước 8: Server Streaming — Bảng cửu chương
- **Phía máy chủ (`CalculatorService.MultiplicationTable`):** Kiểm tra `request.Number` nằm trong đoạn `1..9` (ngoài phạm vi ném `InvalidArgument`), gửi lần lượt 10 `TableRow` qua `responseStream.WriteAsync(row)`, in log `[Server] da gui dong ...` và chờ `Task.Delay(delay, context.CancellationToken)` giữa các dòng để dừng ngay nếu phía khách hủy hoặc hết deadline.
- **Phía máy khách (`CalcGrpcClient`):** Đọc luồng phản hồi bằng `await foreach (var row in call.ResponseStream.ReadAllAsync())`:
  - Bảng cửu chương 7 (`DelayMs = 200`): nhận đủ 10 dòng lần lượt xen kẽ với log máy chủ.
  - Bảng cửu chương 9 (`DelayMs = 200`, `deadline = 700 ms`): nhận được 4 dòng trước khi báo `DeadlineExceeded`; 4 dòng đã nhận vẫn sử dụng bình thường và máy chủ dừng gửi sớm nhờ `context.CancellationToken`.
- **Kết quả thực tế ([step-8-streaming-output.txt](anh%20minh%20chung/step-8-streaming-output.txt)):**

```text
Server streaming: bang cuu chuong 7
nhan dong  1: 7 x 1 = 7
nhan dong  2: 7 x 2 = 14
nhan dong  3: 7 x 3 = 21
nhan dong  4: 7 x 4 = 28
nhan dong  5: 7 x 5 = 35
nhan dong  6: 7 x 6 = 42
nhan dong  7: 7 x 7 = 49
nhan dong  8: 7 x 8 = 56
nhan dong  9: 7 x 9 = 63
nhan dong 10: 7 x 10 = 70

Luồng co deadline 700 ms, moi dong 200 ms
nhan dong  1: 9 x 1 = 9
nhan dong  2: 9 x 2 = 18
nhan dong  3: 9 x 3 = 27
nhan dong  4: 9 x 4 = 36
-> Loi RPC: DeadlineExceeded sau 4 dong
```

![Bước 8 - Server streaming bảng cửu chương](anh%20minh%20chung/step-8-streaming.jpg)

---

## 5. Hướng dẫn build và chạy chương trình

Mở hai cửa sổ PowerShell tại thư mục `Bai5/CalcGrpc`:

### Kiểm tra build

```powershell
dotnet build CalcGrpc.slnx
```

### Terminal 1 — Khởi chạy máy chủ gRPC (`CalcGrpcService`)

```powershell
dotnet run --project src/CalcGrpcService --urls http://localhost:5200
```

### Terminal 2 — Chạy máy khách console (`CalcGrpcClient`)

```powershell
dotnet run --project src/CalcGrpcClient -- http://localhost:5200
```

---

## 6. Bảng mã trạng thái gRPC (`StatusCode`) đã áp dụng

Trên đường truyền HTTP/2, mã HTTP của các lời gọi gRPC hầu như luôn là `200`, còn mã trạng thái thực sự đi trong trailer `grpc-status`:

| `StatusCode` (gRPC) | Tương đương HTTP | Khi nào xảy ra | Tình huống gặp trong `CalcGrpc` |
|---|---:|---|---|
| `OK` | `200` | Lời gọi thành công | `Add(10, 20) = 30`, `Multiply(7, 8) = 56`, streaming đủ 10 dòng |
| `InvalidArgument` | `400` | Dữ liệu đầu vào không hợp lệ | `Divide(10, 0)`, `MultiplicationTable` với `Number = 10` |
| `Unimplemented` | `501` | Thủ tục chưa được `override` hoặc không tồn tại | Khai báo rpc mới trong `.proto` nhưng máy chủ chưa cài đặt |
| `Unavailable` | `503` | Không kết nối được tới máy chủ | Tắt `CalcGrpcService` rồi chạy `CalcGrpcClient` |
| `DeadlineExceeded` | `504` | Quá hạn chót (`deadline`) của lời gọi | `Add` với deadline `-1 ms`; luồng bảng 9 với deadline `700 ms` |
| `Cancelled` | `499` | Bên gọi chủ động hủy yêu cầu | `cts.Cancel()` rồi gọi `AddAsync` |
| `Internal` | `500` | Lỗi giao thức hoặc ngoại lệ nội bộ | Xóa cấu hình `Protocols = Http2` gây lỗi `HTTP_1_1_REQUIRED` |

---

## 7. Phá thử `CalcGrpc` (Dự đoán trước — Chạy sau)

| STT | Thao tác phá thử | Dự đoán (trước khi chạy) | Kết quả thật | Giải thích |
|---:|---|---|---|---|
| 1 | Mở `http://localhost:5200` trực tiếp bằng trình duyệt web | Trình duyệt không đọc được gRPC hoặc báo lỗi phiên bản HTTP | Trả về HTTP `400`: `"HTTP/1.x request ... HTTP/2 only endpoint"` | Dịch vụ gRPC đã ép Kestrel chỉ nói HTTP/2, trong khi trình duyệt gọi `http://` không TLS bằng HTTP/1.1. |
| 2 | Xóa khối `"Kestrel"` (`"Protocols": "Http2"`) trong `appsettings.json` rồi chạy máy khách | Máy khách không đàm phán được HTTP/2 và văng `RpcException` | `StatusCode.Internal` kèm lỗi giao thức `HTTP_1_1_REQUIRED` | Khi chạy `http://` không có TLS, Kestrel mặc định dùng HTTP/1.1; phải ép rõ `Http2` cho endpoint gRPC. |
| 3 | Tắt máy chủ `CalcGrpcService` rồi chạy `CalcGrpcClient` | Máy khách báo lỗi không thể kết nối tới cổng `5200` | `StatusCode.Unavailable`: `"Error connecting to subchannel."` | Không có tiến trình nào lắng nghe tại `localhost:5200`; khác với gọi hàm cục bộ, lời gọi RPC luôn có thể gặp lỗi mạng/máy chủ chết. |
| 4 | Trong `.proto` phía máy khách, đổi **số thứ tự** trường của `CalcRequest` thành `double a = 2; double b = 1;` | Có thể báo lỗi sai kiểu hoặc tính ra kết quả bị tráo ngược `a` và `b` | Không có lỗi nào báo; `Subtract(10, 3) = -7` và `Divide(100, 4) = 0.04` | Trên dây Protobuf chỉ truyền **số thứ tự trường**, không truyền tên; đổi số làm `a` và `b` bị hoán đổi giá trị và gây sai kết quả im lặng. |
| 5 | Trong `.proto` phía máy khách, đổi **tên** trường thành `double so_thu_nhat = 1; double so_thu_hai = 2;` (giữ nguyên số `1`, `2`) | Nếu sửa tên thuộc tính khi gọi ở client thì kết quả vẫn giữ đúng | `Subtract(10, 3) = 7`, `Divide(100, 4) = 25` (chính xác) | Tên trường không đi trên dây, chỉ dùng để sinh tên thuộc tính C#; miễn giữ đúng số thứ tự và kiểu thì hai phía vẫn hiểu nhau bình thường. |
| 6 | Gọi `MultiplicationTable` với `Number = 10` | Máy chủ từ chối và trả mã lỗi tham số không hợp lệ | `StatusCode.InvalidArgument`: `"So phai tu 1 den 9."` | Máy chủ kiểm tra miền giá trị đầu vào (`request.Number is < 1 or > 9`) và ném `RpcException` chuẩn trước khi mở luồng gửi. |
| 7 | Đổi tên `rpc Add` thành `Cong` trong `calculator.proto` nhưng không sửa `CalculatorService.cs` | Trình biên dịch phát hiện lệch phương thức và báo lỗi build | Lỗi biên dịch `CS0115: no suitable method found to override` | `Grpc.Tools` sinh lại `CalculatorBase` với phương thức `Cong`, giúp phát hiện sai lệch hợp đồng ngay ở compile-time thay vì đợi đến lúc chạy. |

---

## 8. Lịch sử Commit (Git)

Các bước thực hiện được commit tuần tự, không đưa thư mục `bin/` và `obj/` vào lịch sử Git:

```text
b044cf5 Bai5 - B8: server streaming
a998445 Bai5 - B7: xu ly loi deadline va huy
e34b99b Bai5 - B6: may khach goi unary
c948cf1 Bai5 - B5: cau hinh may chu gRPC HTTP2
1a7a7bd Bai5 - B4: hien thuc CalculatorService
9205352 Bai5 - B3: sinh ma tu proto
75c45c1 Bai5 - B2: viet hop dong calculator.proto
657e899 Bai5 - B1: tao solution CalcGrpc
```
