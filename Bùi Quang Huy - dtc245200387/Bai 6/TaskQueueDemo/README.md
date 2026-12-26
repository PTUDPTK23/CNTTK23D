# TaskQueueDemo (Bài 6)

Demo hàng đợi tác vụ với RabbitMQ trên .NET 10 gồm 3 dự án:

- `src/Messaging.Contracts`: hợp đồng dùng chung (`QueueNames.TaskQueue`, `TaskMessage`).
- `src/MessageSender`: gửi thông điệp vào hàng đợi `demo.task.queue` (`Persistent = true`, `application/json`).
- `src/TaskProcessor`: Worker Service tiêu thụ thông điệp (`autoAck: false`, `BasicQosAsync`, cấu hình qua `appsettings.json`, biến môi trường hoặc tham số dòng lệnh).

## Chạy nhanh

```powershell
# Chạy Worker 1 (mặc định W1)
dotnet run --project src/TaskProcessor

# Chạy Worker 2 (ghi đè tên qua dòng lệnh)
dotnet run --project src/TaskProcessor -- --Worker:Name=W2

# Gửi thông điệp
dotnet run --project src/MessageSender

# Kiểm tra hàng đợi trên RabbitMQ
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged durable
```

## Phá thử

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
| --- | --- | --- | --- |
| Đặt `autoAck: true`, tắt worker khi đang xử lý | Thông điệp đang xử lý dở có thể bị mất vì RabbitMQ đã coi như giao xong. | Thông điệp MẤT (3 → 2) | Broker xóa ngay khi giao |
| Quên gọi `BasicAckAsync` | Thông điệp bị kẹt ở trạng thái `Unacked` khi worker còn chạy; tắt worker thì có thể quay lại `Ready`. | Unacked tăng mãi; tắt worker → về Ready | Broker chờ xác nhận |
| Bên nhận gõ sai tên hàng đợi | Chương trình không báo lỗi mà worker sẽ không nhận được thông điệp nào từ hàng đợi của bên gửi. | Không lỗi; worker chờ mãi; 2 hàng đợi | Khai báo = tạo mới |
| Khai báo lại `durable: false` | RabbitMQ sẽ báo lỗi vì hàng đợi đã tồn tại với thuộc tính `durable: true` khác với `false`. | 406 `PRECONDITION_FAILED` | Cùng tên phải cùng tham số |
| `docker restart broker` | Hàng đợi `durable` và thông điệp `Persistent` được giữ lại; thông điệp không `Persistent` sẽ mất. | Persistent còn; không Persistent mất | Chỉ thông điệp bền ghi đĩa |
| Tắt RabbitMQ rồi chạy `MessageSender` | `MessageSender` sẽ báo lỗi không kết nối được tới broker. | `BrokerUnreachableException` | Không có broker thì không gửi được |

## Ảnh minh chứng TaskQueueDemo

Khởi động RabbitMQ bằng Docker:

![Tải và chạy RabbitMQ](../Ảnh/docker-rabbitmq-start.png)

Tạo solution và ba project:

![Tạo solution và project TaskQueueDemo](../Ảnh/taskqueue-project-scaffold.png)

Thêm các project vào solution:

![Thêm project vào solution](../Ảnh/taskqueue-add-projects.png)

Cài RabbitMQ.Client cho sender và worker:

![Cài RabbitMQ.Client](../Ảnh/taskqueue-add-rabbitmq.png)

Kiểm tra queue và số message:

![Trạng thái queue](../Ảnh/taskqueue-queue-state.png)

Worker nhận, xử lý và ACK message:

![TaskProcessor xử lý message](../Ảnh/taskprocessor-consumes.png)

Chạy MessageSender với các tham số thử nghiệm:

![Các lệnh MessageSender](../Ảnh/messagesender-cases.png)

Chạy worker thứ hai và quan sát việc chia message:

![TaskProcessor worker thứ hai](../Ảnh/taskprocessor-second-worker.png)
