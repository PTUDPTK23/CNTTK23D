# CalcGrpc – dịch vụ máy tính gRPC (Bài 5, Phần 2)

Sinh viên: **Dương Ngô Hùng – dtc245200279** – lớp CNTT K23D.

Máy chủ `CalcGrpcService` (cổng **5200**) cung cấp 4 phép tính và căn bậc hai (unary), cùng 1 thủ tục server streaming (bảng cửu chương).
Máy khách console `CalcGrpcClient` gọi các thủ tục đó qua lớp `CalculatorClient` **sinh ra từ `calculator.proto`**.

## Cấu trúc

```
CalcGrpc/
├─ CalcGrpc.slnx
├─ docs/                                   ảnh chụp từng bước và phá thử
└─ src/
   ├─ CalcGrpcService/                     máy chủ gRPC, cổng 5200
   │   ├─ Protos/calculator.proto          HỢP ĐỒNG: 6 rpc, 5 message
   │   ├─ Services/CalculatorService.cs    kế thừa Calculator.CalculatorBase
   │   ├─ Program.cs                       AddGrpc, MapGrpcService
   │   └─ appsettings.json                 Kestrel Protocols = Http2
   └─ CalcGrpcClient/                      máy khách console
       └─ Program.cs                       GrpcChannel → CalculatorClient → gọi
```

Gói NuGet: máy chủ `Grpc.AspNetCore`; máy khách `Google.Protobuf`, `Grpc.Net.Client`, `Grpc.Tools`.

## Cách chạy

```powershell
# Terminal 1 – máy chủ
dotnet run --project src/CalcGrpcService --urls http://localhost:5200

# Terminal 2 – máy khách
dotnet run --project src/CalcGrpcClient -- http://localhost:5200
```

## Hợp đồng `calculator.proto`

```proto
syntax = "proto3";
option csharp_namespace = "CalcGrpc";
package calc;

service Calculator {
  rpc Add (CalcRequest) returns (CalcReply);
  rpc Subtract (CalcRequest) returns (CalcReply);
  rpc Multiply (CalcRequest) returns (CalcReply);
  rpc Divide (CalcRequest) returns (CalcReply);
  rpc Sqrt (SqrtRequest) returns (CalcReply);
  rpc MultiplicationTable (TableRequest) returns (stream TableRow);
}
message CalcRequest { double a = 1; double b = 2; }
message CalcReply   { double result = 1; }
message TableRequest { int32 number = 1; int32 delay_ms = 2; }
message TableRow     { int32 step = 1; string line = 2; }
message SqrtRequest  { double value = 1; }
```

**Vì sao `GrpcServices="Server"` và `"Client"`?** Cùng một tệp `.proto`, nhưng mỗi phía chỉ cần một nửa mã sinh:
máy chủ khai báo `<Protobuf Include="Protos\calculator.proto" GrpcServices="Server" />` nên chỉ sinh lớp trừu tượng
`Calculator.CalculatorBase` để kế thừa; máy khách trỏ tới **chính tệp đó** (`..\CalcGrpcService\Protos\calculator.proto`)
với `GrpcServices="Client"` nên chỉ sinh `Calculator.CalculatorClient` (client stub). Hai phía dùng chung một hợp đồng,
lệch nhau là lộ ra ngay lúc build.

## Thiết kế: 5 câu hỏi

| # | Câu hỏi | Trả lời cho CalcGrpc |
|---|---|---|
| ① | **Ranh giới** | Một máy khách console gọi một dịch vụ tính toán. Gọi xong chờ kết quả ngay → RPC đồng bộ. |
| ② | **Thủ tục** | 4 thủ tục unary `Add, Subtract, Multiply, Divide`; 1 thủ tục server streaming `MultiplicationTable` trả 10 dòng lần lượt. |
| ③ | **Thông điệp** | `CalcRequest { a = 1, b = 2 }`, `CalcReply { result = 1 }`, `TableRequest { number = 1, delay_ms = 2 }`, `TableRow { step = 1, line = 2 }`. Trên dây chỉ có **số thứ tự**, không có tên. |
| ④ | **Lỗi và thời gian** | Chia cho 0 hoặc số ngoài 1..9 → `RpcException` với `InvalidArgument`. Máy khách đặt `deadline` và `CancellationToken`; máy chủ dừng luồng nhờ `context.CancellationToken`. |
| ⑤ | **Kết nối** | `GrpcChannel.ForAddress("http://localhost:5200")`. Không dùng TLS nên máy chủ phải ép `Kestrel:EndpointDefaults:Protocols = Http2`. |

## Tám bước (mỗi bước một commit `Bai5 - CalcGrpc B<n>`)

| Bước | Việc | Kết quả thấy được | Ảnh |
|---|---|---|---|
| B1 | Solution, 2 project, cài gói gRPC, `dotnet new gitignore` | Build succeeded | [b1-build.png](docs/b1-build.png) |
| B2 | Viết `calculator.proto` | 5 rpc, 4 message | – |
| B3 | `<Protobuf>` Server/Client, build | Sinh `CalculatorBase` (máy chủ) và `CalculatorClient` (máy khách) | [b3-sinh-ma.png](docs/b3-sinh-ma.png) |
| B4 | `CalculatorService : Calculator.CalculatorBase` | Build 0 lỗi; `Divide` ném `InvalidArgument` khi b = 0 | – |
| B5 | `AddGrpc`, `MapGrpcService`, Kestrel `Http2` | `Now listening on: http://localhost:5200`; HTTP/1.1 nhận 400 | [b5-may-chu-5200.png](docs/b5-may-chu-5200.png), [b5-http1-bi-tu-choi.png](docs/b5-http1-bi-tu-choi.png) |
| B6 | Máy khách: channel → client → gọi 4 phép | `Add(10, 20) = 30` | [b6-may-khach-unary.png](docs/b6-may-khach-unary.png) |
| B7 | Lỗi, deadline, hủy | `InvalidArgument`, `DeadlineExceeded`, `Cancelled` | [b7-loi-deadline-huy.png](docs/b7-loi-deadline-huy.png) |
| B8 | Server streaming bảng cửu chương | 10 dòng lần lượt; deadline 700 ms cắt sau 4 dòng | [b8-may-khach-streaming.png](docs/b8-may-khach-streaming.png), [b8-may-chu-log-streaming.png](docs/b8-may-chu-log-streaming.png) |

## Kết quả chạy (hai cửa sổ)

Máy khách:

![Máy khách: 4 phép, 3 lỗi, streaming](docs/b8-may-khach-streaming.png)

Máy chủ in `[Server] da gui dong …` cho từng dòng của luồng. Ở luồng thứ hai, máy khách đặt deadline 700 ms, mỗi dòng cách 200 ms,
nên sau dòng 4 máy chủ thấy `context.CancellationToken` bị hủy và dừng (`Service method 'MultiplicationTable' canceled`):

![Máy chủ: log streaming và luồng bị hủy](docs/b8-may-chu-log-streaming.png)

## Luyện tập (slide 45, bài A): `Sqrt`

Thêm `rpc Sqrt (SqrtRequest) returns (CalcReply)`: viết `.proto` trước, build, rồi mới viết C#.
`Sqrt(16) = 4`; `Sqrt(-4)` → `InvalidArgument` "So am khong co can bac hai.". Commit `Bai5 - CalcGrpc LT-A`.

![Sqrt](docs/lt-a-sqrt.png)

## Mã trạng thái đã gặp

| StatusCode | Gần với HTTP | Ca trong bài |
|---|---|---|
| `OK` | 200 | `Add(10, 20) = 30` |
| `InvalidArgument` | 400 | `Divide(10, 0)`; `MultiplicationTable` với số ngoài 1..9 |
| `DeadlineExceeded` | 504 | `Add` với deadline đã qua; luồng 700 ms |
| `Cancelled` | 499 | `Add` với token đã `Cancel()` |
| `Unavailable` | 503 | Tắt máy chủ |
| `Internal` | 500 | Máy chủ thiếu Http2 → `HTTP_1_1_REQUIRED` |

## Phá thử

| Thao tác | Dự đoán | Kết quả thật (đã chạy) | Giải thích |
|---|---|---|---|
| Gửi HTTP/1.1 tới `http://localhost:5200/` (như trình duyệt) | Trả dòng chào `CalcGrpcService dang chay.` | **400** `An HTTP/1.x request was sent to an HTTP/2 only endpoint.` | Kestrel bị ép chỉ nói HTTP/2, nên trình duyệt (HTTP/1.1) bị từ chối trước khi tới `MapGet`. [Ảnh](docs/b5-http1-bi-tu-choi.png) |
| Xóa khối `"Kestrel"` trong `appsettings.json` máy chủ rồi chạy máy khách | Vẫn chạy được vì gRPC tự dùng HTTP/2 | **`Internal`** `… HTTP/2 error code 'HTTP_1_1_REQUIRED'` | Không TLS thì Kestrel mặc định HTTP/1.1, không thương lượng được HTTP/2; máy khách gRPC gửi HTTP/2 nên bị đóng kết nối. [Ảnh](docs/pha-thu-xoa-kestrel-http2.png) |
| Tắt máy chủ rồi chạy máy khách | Lỗi kết nối, máy khách treo chờ | **`Unavailable`** `Error connecting to subchannel.` (báo ngay, không treo) | Không có ai nghe ở cổng 5200 (socket 10061 bị từ chối). [Ảnh](docs/pha-thu-tat-may-chu.png) |
| `.proto` máy khách đổi số: `double a = 2; double b = 1;` (máy chủ giữ nguyên) | Lỗi vì hai bên lệch hợp đồng | **Không lỗi**, nhưng sai kết quả: `Subtract(10, 3) = -7`, `Divide(100, 4) = 0.04` (`Add`, `Multiply` vẫn đúng vì giao hoán) | Trên dây chỉ có số thứ tự trường: số 1 của máy khách là `b` nhưng máy chủ đọc là `a`. Vì vậy **không được đổi số thứ tự** sau khi đã dùng. [Ảnh](docs/pha-thu-doi-so-thu-tu.png) |
| Máy khách đặt deadline 700 ms cho bảng cửu chương 9 (mỗi dòng 200 ms) | Nhận khoảng 3 dòng rồi lỗi | Nhận **4 dòng** rồi `DeadlineExceeded` | Dòng 1 gửi ở 0 ms, dòng 4 ở 600 ms, dòng 5 phải đợi 800 ms > 700 ms. Máy chủ cũng dừng nhờ `context.CancellationToken`. [Ảnh](docs/b8-may-khach-streaming.png) |

## Thử gRPC không dùng được REST Client

`requests.http` của VS Code chỉ gửi HTTP/1.1 + JSON, không gửi được gRPC. Vì vậy CalcGrpc được thử bằng **máy khách console tự viết**
và log hai phía. Phần REST (cổng 5000) có `requests.http` riêng trong [../EduSubmit](../EduSubmit).
