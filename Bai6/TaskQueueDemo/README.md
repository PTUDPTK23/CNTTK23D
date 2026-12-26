# TaskQueueDemo – phần 2

## Các bước thực hành

1. Khởi động RabbitMQ: `docker compose up -d` (trong thư mục `TaskQueueDemo`). Management: `http://localhost:15672`, `guest` / `guest`.
2. Mở `TaskQueueDemo.sln`, restore tuần tự bằng `dotnet restore TaskQueueDemo.sln --disable-parallel`, rồi build bằng `dotnet build TaskQueueDemo.sln --no-restore`. Ba project là `TaskQueueDemo.Contracts`, `TaskQueueDemo.Sender`, `TaskQueueDemo.Worker`.
3. Contract dùng chung khai báo queue bền `task-queue-demo.tasks` và record `TaskMessage`.
4. Chạy sender: `dotnet run --project src/TaskQueueDemo.Sender`. Chương trình publish 5 thông điệp JSON persistent. Nếu Worker chưa chạy, trang Queues hiển thị Ready = 5.
5. Chạy Worker: `dotnet run --project src/TaskQueueDemo.Worker`. Worker dùng `BackgroundService`, kết nối RabbitMQ lâu dài và giới hạn một thông điệp chưa ACK mỗi worker bằng `BasicQosAsync`.
6. Kiểm tra log `Hoàn tất` và queue giảm về 0. Worker ACK sau khi xử lý; JSON hỏng bị NACK và loại khỏi queue; lỗi tạm thời được NACK và đưa lại queue.

Mỗi cửa sổ PowerShell chạy lệnh riêng. Có thể đặt host khác bằng `$env:RabbitMq__HostName="localhost"`.

## Thiết kế

```mermaid
flowchart LR
    S[TaskQueueDemo.Sender] -->|JSON persistent| Q[(task-queue-demo.tasks)]
    Q -->|autoAck false| W[TaskQueueDemo.Worker]
    W -->|ACK khi xong| Q
```

`RabbitMQ.Client` 7.2.2 được dùng với API async. Consumer dùng một channel chuyên dụng. Khi thêm nhiều worker, broker phân phối message cho worker đang rảnh.
