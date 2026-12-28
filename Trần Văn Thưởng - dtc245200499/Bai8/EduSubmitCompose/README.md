# EduSubmitCompose

Luồng sự kiện: `Submission.Api` ghi job bền vào RabbitMQ `edusubmit.grading.jobs`; `Grading.Worker` chấm bài rồi phát `edusubmit.submission.events`; `Notification.Api` nhận kết quả và cho client truy vấn. Các queue/exchange bền giữ job qua lúc worker dừng. MSSV trong `.env` và `StudentInfo.Mssv` là `dtc245200499`.

## Chạy

```powershell
dotnet build EduSubmitCompose.slnx
docker compose --profile client build
docker compose up -d
docker compose ps
docker compose run --rm realtime-client
```

Submission.Api nhận JSON ở cổng 5200 và trả 202. Worker chạy ngoài API, chấm sau khoảng hai giây. Notification.Api trả kết quả qua `/api/submissions/{id}/notifications`. Worker không publish cổng host. RabbitMQ UI ở cổng 15672.

Trong container, `RabbitMq__HostName` là `rabbitmq`, tên service trong Compose. `localhost` trong worker trỏ lại worker container. Dừng broker rồi gửi bài sẽ trả 503 rõ lý do; bật broker lại thì client có thể gửi bài mới. Xem tối thiểu 8 ca trong `requests.http`.
