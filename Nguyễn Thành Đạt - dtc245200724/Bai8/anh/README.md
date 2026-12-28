# Checklist ảnh minh chứng Bài 8

Ảnh PNG được chụp từ ứng dụng thật, đã cắt bỏ viền cửa sổ và khung chat. Ảnh B5 và PT2a ghép từ hai ảnh chụp thật để thấy đồng thời terminal và RabbitMQ Management.

## OpsDemo

- [x] `B1.png` — Hai tiến trình `dotnet run` đang chạy; request `/api/status` trả kết quả và MSSV.
- [x] `B2.png` — Hai container OpsDemo đang chạy; `/api/config` trả MSSV và `docker-compose`.
- [x] `B3.png` — `/api/status` retry sau hai HTTP 503 và thành công; log WebApi ghi hai lần retry.

## EduSubmitCompose

- [~] `B4.png` — Bốn container Up, có cột PORTS; Submission.Api, Notification.Api và RabbitMQ healthy. Grading.Worker chỉ hiện Up vì Compose hiện chưa khai báo healthcheck cho worker.
- [x] `B5.png` — Ảnh ghép từ `B5-client.png` và `B5-rabbit.png`: realtime-client nhận kết quả chấm, RabbitMQ Connections hiện các kết nối mang MSSV.
- [x] `B6.png` — Submission `72401` trả `Graded`, MSSV `dtc245200724`, score 8.

## PT1 — OpsDemo mất phản hồi

- [x] `PT1a.png` — POST không có Idempotency-Key trả lỗi 500; backend vẫn có task đã lưu.
- [x] `PT1b.png` — POST có Idempotency-Key retry và nhận `replay: true`; số task giữ nguyên 3.

## PT2 — Dừng Grading.Worker

- [x] `PT2a.png` — Worker dừng, realtime-client không nhận grading; RabbitMQ `edusubmit.grading.jobs` có 1 message Ready.
- [x] `PT2b.png` — Sau khi bật worker, log thể hiện các submission được xử lý.

## PT3 — Dừng RabbitMQ

- [x] `PT3a.png` — Broker dừng; `/health` vẫn healthy, nộp bài trả 503 và `docker compose ps` ghi broker stopped.
- [x] `PT3b.png` — Sau khi bật broker và chờ 30 giây, submission `72406` được chấm `Graded`.

## PT4 — Sai hostname RabbitMQ

- [x] `PT4.png` — Grading.Worker dùng tạm `RabbitMQ__HostName: localhost`; `docker compose ps -a` và log ghi `BrokerUnreachableException`.

Đã khôi phục `RabbitMQ__HostName: rabbitmq`; worker đang chạy và lắng nghe queue bình thường.
