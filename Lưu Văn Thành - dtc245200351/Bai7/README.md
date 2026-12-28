# Bài 7 — RabbitMQ & SignalR (`dtc245200351`)

## Cấu hình định danh & messaging
- MSSV: `dtc245200351` (mã bài cơ sở: `35101`)
- Cổng dịch vụ: `Submission.Api` (`5200`), `Notification.Api` (`5300`)
- Queue & Exchange: `edusubmit.grading.jobs`, `edusubmit.submission.events`, `submission.graded`, `edusubmit.notifications.submission-graded`

## Phá thử (PT1–PT4)

| Mã | Kịch bản phá thử | Dự đoán hành vi | Cơ chế / Lý do | Kết quả thực tế |
| --- | --- | --- | --- | --- |
| PT1 | Tắt `Grading.Worker`, gửi `POST /api/submissions` | API vẫn trả `202`; job nằm chờ trong `edusubmit.grading.jobs`; bật lại worker thì chấm tiếp | Queue `durable: true` + `autoAck: false` | |
| PT2 | Worker lỗi trước khi `BasicAckAsync` | Message không mất, được requeue/giao lại khi kênh/kết nối đóng | Chỉ ack sau khi xử lý & publish event | |
| PT3 | Tắt `Notification.Api` lúc worker chấm, bật lại | Event không rơi mất; lên lại nhận tiếp từ `edusubmit.notifications.submission-graded` | Notification queue `durable: true` + bind `submission.graded` | |
| PT4 | Gửi trùng / gọi `GET` khi chưa có notify | Chưa có trả `404`, có rồi trả `200`, trạng thái nhất quán | Store theo `SubmissionId` + group SignalR `submission:{id}` | |

## Ảnh minh chứng
- B4: 4 cửa sổ chạy + `RealtimeClient` nhận SignalR
- B5: RabbitMQ Management (Connections / Queues / Ready / Unacked)
- B6: `requests.http` phản hồi `200 Graded`
- PT1–PT4: Ảnh trạng thái queue (`Ready` / `Unacked` / log sau khi bật lại)