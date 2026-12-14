# Bài 5 - gRPC giữa các dịch vụ

Sinh viên: **Nguyễn Danh Hùng - dtc225201515**

Ứng dụng độc lập trong `Bai5/`, không sửa `Bai4/`. Một `.proto` làm hợp đồng cho server và client:

- `GradingService`: unary `GradeSubmission`, unary bắt buộc `GetSubmissionHistory`, server streaming `WatchSubmissions`.
- `NotificationService`: unary `SendNotification` và server streaming `WatchNotifications`, có enum `NotificationKind`.
- Kestrel nghe `http://localhost:5000`. REST `/api/grading` là API ngoài, gRPC là giao tiếp nội bộ.

## Chạy

```powershell
dotnet restore GrpcEdu.sln
dotnet run --project src/Grading.Server
```

Terminal thứ hai:

```powershell
dotnet run --project src/Grading.Client -- SV001
```

Client thực hiện chấm bài, lấy lịch sử, mở stream và đo 100 lần gọi gRPC. Mở `requests.http` bằng REST Client để kiểm tra GET, POST hợp lệ, POST thiếu `studentId` (400) và đường dẫn sai (404).

## BT1, BT2 và BT3

`GetSubmissionHistory(HistoryRequest)` trả `HistoryReply` có `repeated GradeRecord`, đúng thứ tự field. `WatchSubmissions` đọc từ `Channel<GradeRecord>` và đẩy record mới trong lúc server chạy. Hủy stream dùng cancellation token.

Client đo 100 lần `GradeSubmissionAsync`. REST có cùng logic chấm điểm và payload. Protobuf không truyền tên trường nên thường nhỏ hơn JSON, còn thời gian phụ thuộc kết nối và warm-up.

## BT4 - notification.proto

Hợp đồng có `SendNotification` unary cho xác nhận đã nhận và `WatchNotifications` server streaming cho kênh theo dõi nhiều thông báo. Enum giúp client cũ đọc giá trị 0 là `UNSPECIFIED` an toàn.

## Bảng phá thử

| Ca | Thao tác | Dự đoán | Kết quả mong đợi |
|---|---|---|---|
| 1 | student_id rỗng qua gRPC | Server từ chối | `InvalidArgument` |
| 2 | studentId rỗng qua REST | API biên chặn | HTTP 400 |
| 3 | gọi `/api/not-found` | Không có route | HTTP 404 |
| 4 | hủy `WatchSubmissions` | Server nhận cancellation | Stream kết thúc |
| 5 | tắt server rồi gọi client | Kết nối thất bại | `UNAVAILABLE` |
| 6 | đổi field number trong proto | Lệch hợp đồng | Không đổi số field đã phát hành |

## Tự kiểm

```powershell
dotnet build GrpcEdu.sln --no-restore
dotnet run --project src/Grading.Client -- SV001
```

Không đưa `bin/` hoặc `obj/` vào PR.
