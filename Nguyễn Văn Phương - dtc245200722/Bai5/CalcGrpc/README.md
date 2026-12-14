# Bài 5 – Phần 2: CalcGrpc

Máy tính gRPC tối giản: một hợp đồng `calculator.proto` sinh mã cho cả hai phía. Máy chủ chỉ điền phần tính toán, máy khách gọi thủ tục như gọi hàm.

```
CalcGrpc/
├─ CalcGrpc.slnx
└─ src/
   ├─ CalcGrpcService/            máy chủ gRPC, cổng 5200, chỉ HTTP/2
   │  ├─ Protos/calculator.proto  hợp đồng (bản duy nhất)
   │  ├─ Services/CalculatorService.cs
   │  ├─ Program.cs               AddGrpc + MapGrpcService
   │  └─ appsettings.json         Kestrel Protocols = Http2
   └─ CalcGrpcClient/             máy khách console (Program.cs)
```

## Cách chạy

```powershell
dotnet build
# Terminal 1 – máy chủ
dotnet run --project src/CalcGrpcService --urls http://localhost:5200
# Terminal 2 – máy khách (địa chỉ máy chủ là args[0])
dotnet run --project src/CalcGrpcClient -- http://localhost:5200
```

Gói NuGet: máy chủ `Grpc.AspNetCore 2.85.0`; máy khách `Google.Protobuf 3.37.0`, `Grpc.Net.Client 2.85.0`, `Grpc.Tools 2.86.0`.

## Hợp đồng `calculator.proto`

```proto
service Calculator {
  rpc Add (CalcRequest) returns (CalcReply);
  rpc Subtract (CalcRequest) returns (CalcReply);
  rpc Multiply (CalcRequest) returns (CalcReply);
  rpc Divide (CalcRequest) returns (CalcReply);
  rpc MultiplicationTable (TableRequest) returns (stream TableRow);
}
message CalcRequest  { double a = 1; double b = 2; }
message CalcReply    { double result = 1; }
message TableRequest { int32 number = 1; int32 delay_ms = 2; }
message TableRow     { int32 step = 1; string line = 2; }
```

Có 5 thủ tục: 4 thủ tục unary dùng chung một cặp message, và `MultiplicationTable` là server streaming (`stream` nằm ở phía `returns`). `CalcRequest` có 2 trường.

**Server và Client:** cùng một tệp `.proto`. Máy chủ khai báo `GrpcServices="Server"` nên được sinh lớp cơ sở `Calculator.CalculatorBase` để **kế thừa**. Máy khách khai báo `GrpcServices="Client"` (trỏ `..\CalcGrpcService\Protos\calculator.proto`) nên được sinh `Calculator.CalculatorClient` để **gọi**. Cả hai đều có lớp message. Mã sinh nằm trong `obj/`, không sửa và không commit.

## Kết quả chạy (14/12/2026)

**Terminal 2 – máy khách:** 4 phép tính, 3 cơ chế chống treo (mã lỗi, deadline, hủy), luồng 10 dòng, luồng bị deadline 700 ms cắt sau 4 dòng.

![May khach CalcGrpc](img/may-khach.png)

**Terminal 1 – máy chủ:** log `[Server] da gui dong …` xen kẽ với máy khách; lỗi `InvalidArgument` do máy chủ ném; `Service method 'MultiplicationTable' canceled` khi hết deadline.

![May chu CalcGrpc](img/may-chu.png)

| Lời gọi | Kết quả |
|---|---|
| `Add(10, 20)`, `Subtract(10, 3)`, `Multiply(7, 8)`, `Divide(100, 4)` | 30, 7, 56, 25 |
| `Divide(10, 0)` | `InvalidArgument - Khong the chia cho 0.` |
| `Add` với deadline đã qua | `DeadlineExceeded` |
| `Add` với token đã hủy | `Cancelled` |
| `MultiplicationTable(7)`, 200 ms/dòng | Nhận đủ 10 dòng, lần lượt theo thời gian |
| `MultiplicationTable(9)`, deadline 700 ms | Nhận 4 dòng rồi `DeadlineExceeded`; 4 dòng đã nhận vẫn dùng được |
| `MultiplicationTable(10)` | `InvalidArgument - So phai tu 1 den 9.` |

## Bảng phá thử

| # | Thao tác | Dự đoán | Kết quả thật | Khớp? | Giải thích |
|---|---|---|---|---|---|
| 1 | Gọi `http://localhost:5200/` bằng HTTP/1.1 (như trình duyệt) | Hiện dòng chào của `MapGet("/")` | `HTTP/1.1 400 Bad Request` | Không | Kestrel ép `Http2`, yêu cầu HTTP/1.x bị từ chối trước khi tới endpoint |
| 2 | Bỏ Http2 (ghi đè `Kestrel__EndpointDefaults__Protocols=Http1`) rồi chạy máy khách | `Unavailable` | `Internal … HTTP/2 error code 'HTTP_1_1_REQUIRED'` | Không | Không TLS thì Kestrel không tự nhận HTTP/2; máy chủ vẫn sống nên không phải `Unavailable` |
| 3 | Tắt máy chủ rồi chạy máy khách | `Unavailable` | `Loi RPC: Unavailable - Error connecting to subchannel.` | Có | Không có tiến trình nào nghe ở cổng 5200 |
| 4 | `.proto` phía máy khách đổi số: `a = 2; b = 1` | Lỗi khi chạy | `Subtract(10, 3) = -7`, `Divide(100, 4) = 0.04`, không báo lỗi | Không | Trên dây chỉ có số thứ tự: a và b bị tráo, sai **im lặng** |
| 5 | `MultiplicationTable` với `Number = 10` | `InvalidArgument` | `InvalidArgument - So phai tu 1 den 9.` | Có | Máy chủ kiểm tra dữ liệu và ném `RpcException` |
| 6 | Đổi `rpc Add` thành `rpc Cong` ở máy chủ | Build vẫn qua | Lỗi build `CS0115 'CalculatorService.Add(...)': no suitable method found to override` | Không | Lệch hợp đồng lộ ra **lúc biên dịch**, vì lớp cơ sở sinh lại không còn `Add` |

Ca 4 và 6 chạy trên bản sao ngoài repo, không sửa mã nộp bài.

**Bài học:** đổi tên trường thì không sao, vì tên không đi trên dây. Đổi số thứ tự thì hỏng im lặng. Hợp đồng đã phát hành thì chỉ được thêm trường mới với số mới.
