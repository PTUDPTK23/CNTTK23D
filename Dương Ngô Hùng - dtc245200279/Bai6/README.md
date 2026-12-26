# Bài 6 – Hàng đợi thông điệp: RabbitMQ và Worker Service

Sinh viên: **Dương Ngô Hùng** – MSSV **dtc245200279** – lớp CNTT K23D.

| Thư mục | Nội dung | README |
|---|---|---|
| [TaskQueueDemo/](TaskQueueDemo/) | Phần 2: MessageSender + TaskProcessor (Worker Service), ack/nack, prefetch, cấu hình, PI 6.2, phá thử 6 ca | [TaskQueueDemo/README.md](TaskQueueDemo/README.md) |
| [AsyncQueueSubmissionSystem/](AsyncQueueSubmissionSystem/) | Phần 3: EduSubmit – API trả 202, Grading.Worker, 3 thí nghiệm, phá thử, BT1–BT4 | [AsyncQueueSubmissionSystem/README.md](AsyncQueueSubmissionSystem/README.md) |

Chỉ dùng gói `RabbitMQ.Client 7.2.2`. Build cả hai solution: 0 lỗi. RabbitMQ chạy bằng Docker:

```powershell
docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

## Đối chiếu thang điểm

| Tiêu chí | Minh chứng |
|---|---|
| 1. Chạy được | TaskQueueDemo gửi/nhận (ảnh `b4`, `b6`, `b7`); POST :5000 trả 202 (`e3`); Grading.Worker in "Da cham" (`e5`); BT1 priority + 400 (`bt1`) |
| 2. requests.http | `AsyncQueueSubmissionSystem/requests.http`: 9 ca – GET /, nộp đúng 202, hỏi trạng thái, 404, thiếu answerText, JSON hỏng, priority 3 và 9, ghi chú tắt RabbitMQ |
| 3. Giải thích | README Phần 3: vì sao 202, luồng 5 bước, Ready/Unacked, bảng BT2, trả lời BT4 + đề xuất fanout |
| 4. Phá thử | TaskQueueDemo 6 ca, EduSubmit 5 ca (có ca thiếu answerText), đủ 4 cột + ảnh |
| 5. Git & PR | Thư mục `Bai6/`, PR `Bai6 - dtc245200279 - Dương Ngô Hùng`, không có `bin/`, `obj/` |
