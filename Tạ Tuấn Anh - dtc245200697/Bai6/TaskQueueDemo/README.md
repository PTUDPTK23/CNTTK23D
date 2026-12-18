# TaskQueueDemo – Bài 6

## Bước 1: Bật RabbitMQ

Chạy trong PowerShell và để cửa sổ này mở trong lúc thực hành:

```powershell
docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

- AMQP: `localhost:5672`
- Trang quản trị: <http://localhost:15672> (tài khoản mặc định `guest` / `guest`)
- Kiểm tra container ở cửa sổ khác: `docker ps --filter name=edusubmit-rabbitmq`

Ảnh RabbitMQ `rabbitmq:3-management` đã được tải ở bước chuẩn bị trang 28.
