# RabbitMQ Topic Demo — MSSV dtc245200627

Project theo ảnh: contract dùng chung, topic exchange, queue riêng cho subscriber, binding theo pattern và consumer ack sau xử lý.

## Chạy RabbitMQ

Cần Docker Desktop đang chạy. Tại thư mục project:

```powershell
docker compose up -d
```

Management UI: http://localhost:15672 — tài khoản `guest` / `guest`.

## Chạy subscriber

```powershell
dotnet run --project src/EventSubscriber -- "order.*"
```

Có thể mở terminal thứ hai với binding `user.#`. Mỗi subscriber tạo queue riêng và tự bind vào exchange `demo.events`.

## Publish sự kiện

```powershell
dotnet run --project src/EventPublisher -- "order.created"
dotnet run --project src/EventPublisher -- "order.paid"
dotnet run --project src/EventPublisher -- "user.registered"
```

`order.*` nhận hai event order; `user.#` nhận event user. Publisher không khai báo queue và publish với `mandatory: false`.

## Cấu trúc

- `src/EventContracts`: `StudentInfo`, exchange/routing key và `DemoEvent` dùng chung.
- `src/EventPublisher`: khai báo topic exchange và publish JSON event.
- `src/EventSubscriber`: khai báo exchange giống publisher, tạo queue riêng, bind theo pattern, xử lý rồi ack.
- `docker-compose.yml`: RabbitMQ Management trên cổng 5672 và 15672.

Đổi MSSV tại `src/EventContracts/StudentInfo.cs` nếu cần.
