# CalcGrpc

Ví dụ gRPC unary và server streaming bằng ASP.NET Core. Hợp đồng Protobuf
được định nghĩa một lần trong service project và được dùng để sinh mã cho cả
server lẫn client.

## Chạy

Mở terminal thứ nhất tại thư mục `CalcGrpc`:

```powershell
dotnet run --project src/CalcGrpcService --urls http://localhost:5200
```

Server dùng HTTP/2 cleartext (h2c), theo cấu hình `Kestrel` trong
`appsettings.json`. Không mở URL này bằng trình duyệt để thử RPC; hãy chạy
console client.

Mở terminal thứ hai:

```powershell
dotnet run --project src/CalcGrpcClient -- http://localhost:5200
```

Client gọi cộng, nhân, chia, căn bậc hai, kiểm tra đầu vào không hợp lệ,
deadline đã hết, hủy lời gọi, đọc bảng cửu chương số 7, thử bảng số 9 với
deadline 700 ms và đếm ngược từ 5 với deadline 2,5 giây.

## Thành phần

- `src/CalcGrpcService/Protos/calculator.proto`: hợp đồng gồm năm RPC unary và
  hai RPC server streaming.
- `src/CalcGrpcService/Services/CalculatorService.cs`: logic tính toán, kiểm tra
  đầu vào và phát từng dòng bảng cửu chương.
- `src/CalcGrpcService/Program.cs`: đăng ký và ánh xạ dịch vụ gRPC.
- `src/CalcGrpcClient/Program.cs`: channel, client, lời gọi unary/streaming,
  deadline, cancellation và xử lý `RpcException`.

`Grpc.Tools` sinh các lớp C# trong `obj` từ `.proto`; không sửa mã sinh tự động.

## Kết quả dự kiến

- `Add(10, 20) = 30`, `Subtract(10, 3) = 7`, `Multiply(7, 8) = 56`,
  `Divide(100, 4) = 25`.
- `Divide(10, 0)` và `Sqrt(-4)` trả `InvalidArgument`; `Sqrt(16) = 4`.
- Deadline đã hết trả `DeadlineExceeded`; lời gọi bị hủy trả `Cancelled`.
- Bảng cửu chương 7 phát 10 dòng. Bảng số 9 với deadline 700 ms nhận khoảng
  4 dòng rồi trả `DeadlineExceeded`.
- Countdown từ 5, mỗi giây một phần tử, deadline 2,5 giây nhận khoảng 3 phần tử
  (`5`, `4`, `3`) rồi trả `DeadlineExceeded`.

## Phá thử CalcGrpc

Ghi dự đoán trước khi chạy thử; sau đó điền kết quả thực tế. Các thử nghiệm có
trạng thái “Chưa chạy” cần được thực hiện trên máy chạy demo.

| Thao tác | Dự đoán trước khi thử | Kết quả thực tế |
|---|---|---|
| Mở `http://localhost:5200` bằng trình duyệt | HTTP 400, endpoint chỉ nhận HTTP/2 | Đã thử bằng HTTP/1.1: HTTP 400 |
| Dừng server rồi chạy client | `Unavailable` | Đã nhận `Unavailable` (connection refused) |
| Gọi `MultiplicationTable` với `Number = 10` | `InvalidArgument`, server báo số phải từ 1 đến 9 | Đã nhận `InvalidArgument`: số phải từ 1 đến 9 |
| Gọi bảng cửu chương 9 với deadline 700 ms | Nhận 4 dòng rồi `DeadlineExceeded` | Đã thấy 4 dòng rồi `DeadlineExceeded` |
| Gọi Countdown từ 5 với deadline 2,5 giây | Nhận khoảng 3 phần tử (`5`, `4`, `3`) rồi `DeadlineExceeded` | Đã thấy `5`, `4`, `3` rồi `DeadlineExceeded`; server ghi `Service method Countdown canceled` |
| Đổi tên RPC `Add` trong `.proto` nhưng không sửa service | Build lỗi do method override không còn khớp | Đã thử: build báo `CS0115`; đã khôi phục `.proto` và build lại thành công |

## Luyện tập C: dự đoán mã trạng thái

- Gọi `Sqrt` khi service chưa override: `Unimplemented`.
- Hủy `Countdown(5)` sau khi nhận request: `Cancelled`; nếu hủy sau 100 ms,
  dự kiến đã nhận phần tử đầu tiên (`5`).
- Server ném `Exception` thường thay vì `RpcException`: client nhận `Unknown`
  với thông điệp chung.
- Gọi khi server đã tắt: `Unavailable`.

## Ảnh minh chứng và báo cáo

- Báo cáo Word gồm tóm tắt các bước và 5 ảnh chụp VS Code thật:
  [`evidence/CalcGrpc_cac_buoc_va_anh_chup.docx`](evidence/CalcGrpc_cac_buoc_va_anh_chup.docx).
- Ảnh PNG gốc nằm trong [`evidence/screenshots/`](evidence/screenshots/).
- Transcript client chạy mới trên `http://localhost:5200`:
  [`evidence/verified-run.txt`](evidence/verified-run.txt). Server đã chạy sẵn
  khi client được kiểm tra; log server và hủy stream được thể hiện trong ảnh.
- Tài liệu HTML riêng có hình minh họa sơ đồ từng bước:
  [`evidence/CalcGrpc_cac_buoc.html`](evidence/CalcGrpc_cac_buoc.html). Hình trong
  HTML là sơ đồ minh họa, còn ảnh chụp thật nằm trong báo cáo Word và thư mục PNG.

