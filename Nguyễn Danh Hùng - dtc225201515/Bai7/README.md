# Bài 7 - Event-driven Pub/Sub - EduSubmit

MSSV: **dtc225201515**. Bài làm độc lập, không sửa các thư mục Bài 4-6.

## Nội dung đã làm

- `EventPublisher`/`EventSubscriber`: topic exchange `demo.events`, routing key `order.*`, `order.#`, `user.*`, hàng đợi riêng cho từng subscriber, ACK thủ công và idempotency bằng `EventId`.
- `EduSubmit`: Submission.Api nhận bài và phát `submission.received`; Grading.Worker chấm job rồi phát `submission.graded`; Notification.Api nhận bản sao qua hàng đợi bền và đẩy SignalR; RealtimeClient nhận điểm thời gian thực.
- `Analytics.Worker` là BT1 cộng điểm: bind `submission.*`, đếm số bài nhận/chấm mà không sửa Worker hay Notification.
- Notification ghi nhật ký JSONL vào `notifications.jsonl`; lỗi ghi file sẽ `BasicNack(requeue:false)` để tránh vòng lặp poison message.

## Chạy

```powershell
docker compose up -d
dotnet run --project src/EventSubscriber -- "order.*"
dotnet run --project src/EventPublisher -- v2
dotnet run --project src/Submission.Api --urls http://localhost:5200
dotnet run --project src/Grading.Worker
dotnet run --project src/Notification.Api --urls http://localhost:5300
dotnet run --project src/Analytics.Worker
dotnet run --project src/RealtimeClient
```

Publisher không biết subscriber nào; topic exchange sao chép một event tới mọi queue có binding khớp. `*` khớp đúng một từ, `#` khớp không hoặc nhiều từ. Event có `EventId` để bỏ qua bản sao trùng.

## Bảng phá thử

| Ca | Dự đoán | Kết quả/giải thích |
|---|---|---|
| PT1 `order.created.v2` | `order.*` không nhận, `order.#` nhận | `*` chỉ một token; `#` nhận nhiều token. |
| PT2 tắt Notification rồi gửi 2 bài | Hai event nằm ở Ready | Queue durable giữ event, bật lại xử lý tiếp. |
| PT3 sửa `submission.graded` thành `submission.grade` | Worker vẫn ACK nhưng client không có điểm | Sai routing key không có lỗi ở publisher. |
| PT4 phát cùng EventId | Subscriber lần hai bỏ qua | Idempotency bảo vệ thao tác hậu quả. |

## Kiểm tra

```powershell
dotnet build src/EventPublisher/EventPublisher.csproj
dotnet build src/EventSubscriber/EventSubscriber.csproj
dotnet build src/Submission.Api/Submission.Api.csproj
dotnet build src/Grading.Worker/Grading.Worker.csproj
dotnet build src/Notification.Api/Notification.Api.csproj
dotnet build src/RealtimeClient/RealtimeClient.csproj
dotnet build src/Analytics.Worker/Analytics.Worker.csproj
```

Ảnh các bước code được lưu trong `docs/code-step-1.svg` và `docs/code-step-2.svg`.
