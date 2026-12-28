# Bài kiểm tra số 2 - Mã đề 05

Solution gồm Client, Server, Worker và hợp đồng chung trong Shared/meals.proto.
Server kiểm tra dữ liệu, tạo mã phiếu và gửi JSON vào kitchen.orders qua default exchange.
Worker khai báo cùng hàng đợi nên có thể khởi động trước Server.

## Chạy

Cần .NET 10 SDK và RabbitMQ trên localhost:5672 (tài khoản mặc định guest/guest).
Trong thư mục solution:

    dotnet restore Test02Starter.slnx
    dotnet build Test02Starter.slnx --no-restore

Mở các terminal riêng, chạy theo thứ tự bất kỳ đối với Worker và Server:

    dotnet run --project Worker
    dotnet run --project Server

Sau khi Server chạy, gửi yêu cầu:

    dotnet run --project Client -- "Đoàn A" 25

Server lắng nghe gRPC HTTP/2 tại http://localhost:5080.
Client hiển thị mã phiếu, Worker in mã phiếu, tên đoàn và số suất.
Thử dữ liệu không hợp lệ bằng cách truyền số suất 0.

Nhấn Ctrl+C để dừng Server hoặc Worker.

## Đối chiếu đầy đủ 10 yêu cầu

1. [Shared/meals.proto](Shared/meals.proto) định nghĩa RPC unary OrderMeals và hai message.
2. [Server/Server.csproj](Server/Server.csproj) sinh lớp cơ sở, Server/MealService.cs kế thừa lớp đó. Server/Program.cs đăng ký và ánh xạ gRPC.
3. [Client/Program.cs](Client/Program.cs) nhận tham số và gọi client stub.
4. [Server/MealService.cs](Server/MealService.cs) trả InvalidArgument khi tên trống hoặc số suất nhỏ hơn 1.
5. [Server/MealService.cs](Server/MealService.cs) tạo mã GUID, tạo JSON từ MealTicket và trả cùng mã.
6. [Server/MealService.cs](Server/MealService.cs) khai báo kitchen.orders và đợi publish qua default exchange với publisher confirms.
7. [Worker/Program.cs](Worker/Program.cs) kết nối RabbitMQ, khai báo hàng đợi và đăng ký consumer độc lập.
8. [Worker/Program.cs](Worker/Program.cs) giải mã JSON và in mã phiếu, tên đoàn, số suất.
9. [Client/Program.cs](Client/Program.cs) đặt deadline 3 giây và hiển thị riêng DeadlineExceeded, InvalidArgument.
10. [Worker/Program.cs](Worker/Program.cs) tắt auto-ack. Worker in phiếu hợp lệ rồi ack. JSON lỗi bị reject với requeue=false và Worker tiếp tục nhận phiếu.

## Kết quả chạy thử

Build thành công với 0 lỗi, 0 cảnh báo.
Worker được khởi động trước Server bằng RabbitMQ trong container test02-meals-rabbit.
Client gửi "Đoàn A" 25 và nhận mã a7f15cdbc53348fe92479ff414a5d3ff.
Worker in cùng mã, Đoàn A và 25 suất.
Yêu cầu tên trắng và 0 suất trả InvalidArgument.
