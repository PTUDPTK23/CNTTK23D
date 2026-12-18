# Bài 6 – Hàng đợi RabbitMQ và Worker Service

## Chuẩn bị Docker và RabbitMQ

### Kiểm tra phiên bản Docker

Lệnh `docker --version` hiển thị Docker 29.8.2.

![Lệnh docker --version và phiên bản Docker](docs/docker-version.png)

### Chạy thử một container

Lệnh `docker run hello-world` in thông báo `Hello from Docker!`, xác nhận Docker chạy được container mẫu.

![Lệnh docker run hello-world và kết quả](docs/docker-hello-world.png)

### Tải image RabbitMQ

Lệnh `docker pull rabbitmq:3-management` tải thành công image RabbitMQ có giao diện quản trị.

![Lệnh docker pull rabbitmq:3-management và kết quả tải](docs/docker-pull-rabbitmq.png)

## TaskQueueDemo – Bước 1. Bật RabbitMQ

Chạy lệnh sau trong một cửa sổ terminal và giữ cửa sổ đó mở khi thực hành.

```powershell
docker run --name edusubmit-rabbitmq --rm -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
```

Cổng 5672 dành cho ứng dụng kết nối AMQP, cổng 15672 dành cho trang quản trị. Cả hai cổng chỉ mở trên máy này. Log xác nhận `Server startup complete` và API quản trị chấp nhận tài khoản mặc định `guest / guest`.

Mở [RabbitMQ Management](http://localhost:15672/) để xem Overview, Connections, Channels và Queues. Trong Queues, **Ready** là số thông điệp đang chờ giao, còn **Unacked** là số thông điệp đã giao nhưng worker chưa xác nhận.

![Log khởi động RabbitMQ trong terminal](docs/taskqueuedemo-buoc1-rabbitmq.png)

![Lệnh kiểm tra container, cổng và log RabbitMQ](docs/taskqueuedemo-buoc1-kiem-tra.png)
