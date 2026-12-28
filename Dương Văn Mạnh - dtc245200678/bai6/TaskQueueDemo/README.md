# TaskQueueDemo

Minh họa hàng đợi công việc (Task Queue) với .NET Worker Service và RabbitMQ (`RabbitMQ.Client` 7.2.2).

## Cấu trúc solution

- `src/Messaging.Contracts`: hợp đồng dùng chung (`QueueNames.TaskQueue`, `TaskMessage`).
- `src/MessageSender`: ứng dụng console gửi công việc vào hàng đợi.
- `src/TaskProcessor`: Worker Service (`QueueWorker`) nhận, xử lý và gửi `ack`/`nack`.

## Chạy nhanh

1. Bật RabbitMQ bằng Docker:
   ```powershell
   docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
   ```
2. Chạy worker:
   ```powershell
   dotnet run --project src/TaskProcessor
   dotnet run --project src/TaskProcessor -- --Worker:Name=W2
   ```
3. Gửi công việc:
   ```powershell
   dotnet run --project src/MessageSender -- 5
   dotnet run --project src/MessageSender -- 1 tam-thoi
   dotnet run --project src/MessageSender -- hong
   ```

## Phá thử

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
| --- | --- | --- | --- |
| Đặt `autoAck: true`, tắt worker khi đang xử lý | Khi tắt worker giữa chừng, thông điệp đang xử lý sẽ bị mất khỏi hàng đợi (không quay lại `Ready`) | Gửi 3 việc (`TASK-0001`..`TASK-0003`), worker mới log đang xử lý `TASK-0001` (15s) thì kiểm tra hàng đợi đã thấy `Ready = 0`, `Unacked = 0`; sau khi tắt worker, 3 việc đều mất | Khi `autoAck: true`, broker xóa thông điệp ngay khi giao tới consumer và không giới hạn bằng `prefetchCount` |
| Quên gọi `BasicAckAsync` | Thông điệp đã nhận sẽ nằm ở trạng thái `Unacked` tăng dần; khi tắt worker thì các thông điệp chưa ack quay lại `Ready` | Gửi 3 việc (`PrefetchCount=10`), worker xử lý xong cả 3 nhưng hàng đợi hiện `Ready = 0`, `Unacked = 3`; khi tắt worker, hàng đợi trở lại `Ready = 3`, `Unacked = 0` | Broker giữ thông điệp ở trạng thái `Unacked` để chờ `BasicAckAsync`; khi mất kết nối, broker chuyển lại về `Ready` |
| Bên nhận gõ sai tên hàng đợi | Không báo lỗi biên dịch hay runtime; worker tự tạo một hàng đợi mới và chờ mãi trong khi thông điệp vẫn nằm ở `demo.task.queue` | Đổi tên bên nhận thành `demo.task.queu`: worker khởi động không lỗi và chờ mãi; `list_queues` hiện 2 hàng đợi (`demo.task.queu` có `Ready = 0`, `demo.task.queue` vẫn còn `Ready = 3`) | `QueueDeclareAsync` tự tạo hàng đợi mới nếu chưa tồn tại |
| Khai báo lại `durable: false` | Broker trả lỗi `406 PRECONDITION_FAILED` vì tên hàng đợi đã tồn tại với tham số `durable: true` khác với tham số mới | Worker ném `OperationInterruptedException`: `code=406, text='PRECONDITION_FAILED - inequivalent arg 'durable' for queue 'demo.task.queue' in vhost '/': received 'false' but current is 'true''` | Hàng đợi cùng tên bắt buộc phải khai báo cùng tham số với bản đang tồn tại trên broker |
