# TaskQueueDemo – Hàng đợi RabbitMQ và Worker Service (Phần 2, PI 6.2)

Solution `TaskQueueDemo.slnx` có ba project:

| Project | Mẫu | Vai trò |
|---|---|---|
| `src/Messaging.Contracts` | classlib | Hợp đồng dùng chung: `QueueNames.TaskQueue = "demo.task.queue"`, `record TaskMessage` |
| `src/MessageSender` | console | Bên gửi: khai báo hàng đợi, publish JSON (Persistent, MessageId), gửi xong là thoát |
| `src/TaskProcessor` | worker | Bên nhận: `BackgroundService` + `AsyncEventingBasicConsumer`, `autoAck: false`, ack/nack, prefetch 1 |

Gói NuGet duy nhất: `RabbitMQ.Client 7.2.2`. Build: 0 Warning, 0 Error.

## Chạy

```powershell
# cửa sổ 1 – RabbitMQ, để chạy suốt buổi
docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
# cửa sổ 3, 4 – hai worker
dotnet run --project src/TaskProcessor
dotnet run --project src/TaskProcessor -- --Worker:Name=W2
# cửa sổ 2 – gửi việc
dotnet run --project src/MessageSender -- 5            # 5 việc "Cham bai"
dotnet run --project src/MessageSender -- 1 tam-thoi   # lần giao đầu lỗi tạm -> nack requeue
dotnet run --project src/MessageSender -- hong         # thông điệp không phải JSON -> nack bỏ
dotnet run --project src/MessageSender -- 3 gap 3      # PI 6.2: mức ưu tiên 3 -> xử lý 1 giây
```

Trang quản trị: http://localhost:15672 (guest / guest).

## Kết quả từng bước

| Bước | Kiểm tra | Ảnh |
|---|---|---|
| Cài Docker | `docker --version` 29.8.2, `hello-world` in "Hello from Docker!", đã tải `rabbitmq:3-management` | [b0-docker](docs/b0-docker.png) |
| 1 | "Server startup complete; 5 plugins started", đăng nhập 15672 được | [b1-rabbitmq](docs/b1-rabbitmq.png), [b1-15672-overview](docs/b1-15672-overview.png) |
| 2 | 3 project, tham chiếu Contracts, `RabbitMQ.Client 7.2.2`, build thành công | [b2-build](docs/b2-build.png) |
| 3 | Hằng số tên hàng đợi + record `TaskMessage` | [b3-contracts](docs/b3-contracts.png) |
| 4 | Gửi 5 việc khi chưa có worker: mỗi việc 107 byte, Ready = 5, Unacked = 0, durable = true | [b4-gui-5-viec](docs/b4-gui-5-viec.png), [b4-queues-15672](docs/b4-queues-15672.png) |
| 5–6 | Hai worker chia 5 việc: W1 nhận 1, 3, 5; W2 nhận 2, 4; mỗi việc đúng một worker | [b6-sender-5](docs/b6-sender-5.png), [b6-w1](docs/b6-w1.png), [b6-w2](docs/b6-w2.png) |
| 7 | `tam-thoi`: W1 nack requeue=true → W2 nhận lại "(GIAO LAI)" và ack. `hong`: nack requeue=false. Hàng đợi về Ready 0, Unacked 0. Tab Channels: 2 kênh, Prefetch 1 | [b7-sender-tamthoi-hong](docs/b7-sender-tamthoi-hong.png), [b7-w1](docs/b7-w1.png), [b7-w2](docs/b7-w2.png), [b7-channels-15672](docs/b7-channels-15672.png) |
| 8 | Cấu hình từ `appsettings.json`, ghi đè bằng đối số (`--Worker:Name=W2`) và biến môi trường (`$env:RabbitMQ__HostName`). Tab Connections hiện tên `TaskProcessor-W1`, `TaskProcessor-W2` | [b8-bien-moi-truong](docs/b8-bien-moi-truong.png), [b8-connections-15672](docs/b8-connections-15672.png) |
| PI 6.2 | `3 gap 3`: in "(uu tien 3)", xử lý 1 giây; việc mức 1 xử lý 2 giây; Ctrl+C in "4 viec xong, 0 lan nack" | [pi62-sender-3-gap-3](docs/pi62-sender-3-gap-3.png), [pi62-w1](docs/pi62-w1.png) |

## Phá thử

Mỗi ca sửa tạm mã nguồn (đánh dấu `PHA THU`), chạy, chụp, rồi trả lại mã gốc.

| Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|
| Đặt `autoAck: true`, tắt worker khi đang xử lý | Việc đang làm bị mất | Gửi 3, worker mới nhận TASK-0001 thì bị tắt → hàng đợi còn **0**: mất cả 3 | Broker xóa ngay khi giao; với autoAck, prefetch không giới hạn nên cả 3 đã được đẩy hết cho worker | [pt1-autoack-true](docs/pt1-autoack-true.png), [pt1-worker](docs/pt1-worker.png) |
| Quên gọi `BasicAckAsync` | Thông điệp kẹt ở Unacked | Ready 2, Unacked 1 (prefetch 1 nên worker không nhận thêm); tắt worker → Ready 3 | Broker chờ xác nhận; connection đóng thì trả việc về hàng đợi | [pt2-quen-ack](docs/pt2-quen-ack.png), [pt2-worker](docs/pt2-worker.png) |
| Bên nhận gõ sai tên hàng đợi (`demo.task.queu`) | Báo lỗi | Không lỗi; worker chờ mãi; có 2 hàng đợi, `demo.task.queue` giữ 2 việc | Khai báo = tạo mới hàng đợi | [pt3-sai-ten-hang-doi](docs/pt3-sai-ten-hang-doi.png), [pt3-worker](docs/pt3-worker.png) |
| Khai báo lại `durable: false` | Lỗi | `406 PRECONDITION_FAILED – inequivalent arg 'durable'` | Cùng tên phải cùng tham số | [pt4-durable-false](docs/pt4-durable-false.png) |
| `docker restart` broker | Mất hết | 2 Persistent + 2 không Persistent = 4 → sau restart còn **2** | Chỉ thông điệp bền mới ghi đĩa | [pt5-docker-restart](docs/pt5-docker-restart.png) |
| Tắt RabbitMQ rồi chạy MessageSender | Treo chờ | `BrokerUnreachableException` | Không có broker thì không gửi được | [pt6-tat-broker](docs/pt6-tat-broker.png) |
