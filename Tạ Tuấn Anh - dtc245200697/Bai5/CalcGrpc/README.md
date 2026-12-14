# CalcGrpc

Ví dụ gRPC gồm máy chủ ASP.NET Core và máy khách console, theo 8 bước CalcGrpc trong Bài 5.

## Chạy

Mở hai terminal tại thư mục `Bai5/CalcGrpc`:

```powershell
dotnet run --project src/CalcGrpcService --urls http://localhost:5200
```

```powershell
dotnet run --project src/CalcGrpcClient -- http://localhost:5200
```

Máy chủ cấu hình HTTP/2 cho endpoint không TLS. Máy khách gọi đủ bốn phép tính, minh họa lỗi chia cho 0, deadline đã hết hạn, hủy lời gọi và server streaming bảng cửu chương. Với luồng 9 x 1, deadline 700 ms và độ trễ 200 ms mỗi dòng, máy khách nhận các dòng đã tới trước khi báo `DeadlineExceeded`.

## Tám bước và ảnh minh chứng

| Bước | Nội dung | Commit | Ảnh |
|---|---|---|---|
| 1 | Solution hai project và các gói gRPC | `Bai5 - B1: tao solution CalcGrpc` | `evidence/step-1-solution.jpg` |
| 2 | Hợp đồng `calculator.proto` | `Bai5 - B2: viet hop dong calculator.proto` | `evidence/step-2-proto.jpg` |
| 3 | Sinh mã server/client từ cùng hợp đồng | `Bai5 - B3: sinh ma tu proto` | `evidence/step-3-generated-code.jpg` |
| 4 | Bốn phép tính và kiểm tra chia cho 0 | `Bai5 - B4: hien thuc CalculatorService` | `evidence/step-4-service.jpg` |
| 5 | Đăng ký gRPC, định tuyến service, HTTP/2 | `Bai5 - B5: cau hinh may chu gRPC HTTP2` | `evidence/step-5-host.jpg` |
| 6 | Máy khách gọi unary | `Bai5 - B6: may khach goi unary` | `evidence/step-6-unary.jpg` |
| 7 | Status code, deadline và cancellation | `Bai5 - B7: xu ly loi deadline va huy` | `evidence/step-7-errors.jpg` |
| 8 | Bảng cửu chương server streaming | `Bai5 - B8: server streaming` | `evidence/step-8-streaming.jpg` |


Kết quả chạy đã lưu riêng: [unary](evidence/step-6-unary-output.txt), [lỗi/deadline/hủy](evidence/step-7-errors-output.txt), [server streaming](evidence/step-8-streaming-output.txt).
