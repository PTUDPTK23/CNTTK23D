# Bài kiểm tra số 2
Sinh viên: Bùi Quang Huy — dtc245200387.

## Chuẩn bị

Cần .NET 10 và RabbitMQ trên localhost:5672, tài khoản mặc định guest/guest. Các package được restore từ `offline-feed` theo `NuGet.Config`.

```powershell
dotnet restore Test02Starter.slnx
dotnet build Test02Starter.slnx --no-restore
```

## Chạy trong ba terminal tại thư mục solution

Terminal 1 — Worker (có thể mở trước Server):

```powershell
dotnet run --project Worker
```

Terminal 2 — Server:

```powershell
dotnet run --project Server
```

Terminal 3 — Client:

```powershell
dotnet run --project Client -- "Doan Khoa CNTT" 12
```

Client hiển thị mã phiếu; Worker in cùng mã phiếu, tên đoàn và số suất ăn. Dùng Ctrl+C để dừng Worker/Server.

Kiểm tra dữ liệu sai:

```powershell
dotnet run --project Client -- "   " 12
dotnet run --project Client -- "Doan Khoa CNTT" 0
```

Kết quả: `Du lieu khong hop le`, không phát phiếu vào queue. Số suất không phải số nguyên bị Client từ chối ngay tại dòng lệnh. Nếu lời gọi vượt 3 giây, Client hiển thị thông báo hết hạn; deadline không bảo đảm hủy được phiếu đã gửi tới broker, vì vậy không tự động gửi lại yêu cầu khi chưa biết kết quả.
