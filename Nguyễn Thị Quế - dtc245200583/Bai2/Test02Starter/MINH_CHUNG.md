# Minh chứng kiểm tra bài mã đề 06

Ngày chạy: 28/12/2026. Solution .NET 8, RabbitMQ trên localhost.

## Kết quả build

Lệnh: `dotnet build .\Test02Starter\Test02Starter.sln --no-restore`

```text
Build succeeded.
0 Warning(s)
0 Error(s)
```

## Theo từng yêu cầu

1. **Hợp đồng unary:** `Test02Starter/Proto/tickets.proto` khai báo `RequestTickets`, request có `organization_name` và `ticket_count`, reply có `ticket_code`. Build sinh mã client/server thành công.
2. **Dịch vụ gRPC:** `Test02Starter/Server/Server.csproj` bật sinh mã server; `Server/Program.cs` đăng ký và ánh xạ `TicketServiceImpl`. Server đã khởi động trên `http://localhost:51908` với HTTP/2.
3. **Client gửi request:** đã chạy với `MSSV245200583`, 5 vé. Kết quả:

   ```text
   Mã phiếu: CONF-70b1a1cb09f341adb5b853c0ecd2b7c6
   ```

4. **Validate:** đã chạy cả hai trường hợp:

   ```text
   Dữ liệu không hợp lệ: Tên đơn vị phải có nội dung và số vé phải lớn hơn 0.
   Dữ liệu không hợp lệ: Tên đơn vị phải có nội dung và số vé phải lớn hơn 0.
   ```

   Tương ứng tên chỉ có khoảng trắng và số vé bằng 0.
5. **Mã phiếu và JSON:** server tạo mã `CONF-70b1a1cb09f341adb5b853c0ecd2b7c6`; Worker giải mã payload và in cùng mã, MSSV, số vé.
6. **Publish RabbitMQ:** request hợp lệ chỉ trả mã sau khi `BasicPublishAsync` hoàn tất; Worker đã nhận đúng message từ queue `conference.tickets`.
7. **Worker độc lập:** Worker đã khởi động trước Server và tạo queue để chờ message.
8. **Consumer in từng phiếu:** log Worker:

   ```text
   Mã phiếu: CONF-70b1a1cb09f341adb5b853c0ecd2b7c6 | Đơn vị: MSSV245200583 | Số vé: 5
   ```

9. **Deadline và lỗi:** Client nhận lỗi dữ liệu `InvalidArgument`. Với server đặt chờ 4 giây, Client in:

   ```text
   Yêu cầu hết thời gian chờ (3 giây).
   ```

10. **Manual ack/nack:** đã gửi message JSON sai cú pháp. Worker in lỗi parse và từ chối message; sau đó nhận được phiếu hợp lệ tiếp theo:

   ```text
   Đã gửi một message JSON lỗi vào conference.tickets.
   JSON không hợp lệ, từ chối phiếu: 't' is an invalid start of a property name.
   Mã phiếu: CONF-37a55724d7e5499da9981df87cb2fc98 | Đơn vị: MSSV245200583 | Số vé: 2
   ```

## Lệnh tái hiện các phần nâng cao

Mở terminal tại `C:\Users\Admin\Downloads\Test02Starter`.

- Chạy Worker thường và Server thường ở hai terminal riêng.
- JSON sai: ở terminal thứ ba chạy `dotnet run --project .\Test02Starter\Worker\Worker.csproj -- --publish-invalid-json`.
- Deadline: dừng Server, chạy `$env:TicketRequestDelayMs='4000'; dotnet run --project .\Test02Starter\Server\Server.csproj`, rồi gọi Client bằng một phiếu hợp lệ. Sau phép thử, dừng Server và chạy lại bình thường; nếu dùng lại terminal đó thì chạy `Remove-Item Env:TicketRequestDelayMs` trước.

Các log trên là kết quả chạy thật. Ảnh chụp desktop VS Code chưa được tạo trong phiên này; có thể mở file này cùng các terminal để chụp ảnh nộp.
