# Bài 6 - RabbitMQ và Worker Service

Tô Văn Thịnh - dtc245200374

## Hai bài thực hành

- `TaskQueueDemo.slnx` có `MessageSender`, `TaskProcessor` và hợp đồng `Messaging.Contracts`.
- `AsyncQueueSubmissionSystem/AsyncQueueSubmissionSystem.slnx` có `Submission.Api`, `Grading.Worker` và hợp đồng `EduSubmit.Contracts`.
- `requests.http` có các ca kiểm tra API tại `http://localhost:5000`.

## Giải thích

1. Vì sao trả `202`? API đã nhận bài và RabbitMQ đã xác nhận thông điệp. Worker xử lý sau, nên phản hồi có `submissionId` và `statusUrl` để tra cứu.
2. Luồng 5 bước: sinh viên POST bài → API cấp mã → API gửi việc vào RabbitMQ và trả `202` → worker nhận việc và chấm → worker `ack` sau khi chấm xong. Bản giáo trình chưa gửi điểm ngược về API nên `statusUrl` vẫn trả `Processing`.
3. `Ready` là số việc đang chờ giao. `Unacked` là số việc đã giao nhưng worker chưa xác nhận. Nếu worker mất kết nối trước `ack`, RabbitMQ đưa việc đó trở lại hàng đợi.

BT4: Hai consumer nghe cùng một hàng đợi sẽ chia nhau các việc. Để chấm bài và thông báo đều nhận được kết quả, worker chấm có thể phát sự kiện `SubmissionGraded` vào một `fanout` exchange. Mỗi bên dùng hàng đợi riêng để nhận sự kiện.

## Chạy đúng

| API gửi bài | Worker chấm bài |
| --- | --- |
| ![API trả 202 và hàng đợi có bài chờ](./anh/CD1.png) | ![Worker in điểm, hàng đợi trống](./anh/CD2.png) |

## Phá thử

| Thao tác | Dự đoán | Kết quả | Giải thích | Ảnh |
| --- | --- | --- | --- | --- |
| PT1. POST thiếu `answerText` | API trả `202`, worker chưa thể chấm | `202`, worker báo thiếu nội dung, `Unacked = 1` | Ca này để quan sát lỗi đầu vào. Lần giao lại của thông điệp thiếu nội dung được từ chối để tránh lặp mãi. | ![PT1](./anh/PT1.png) |
| PT2. Tắt RabbitMQ rồi POST | API không gửi được việc | `500 BrokerUnreachableException` | API cần kết nối broker để xác nhận đã nhận việc. | ![PT2](./anh/PT2.png) |
| PT3. Dừng worker đang chấm, sau đó bật worker khác | Việc chưa `ack` được giao lại | `Unacked = 1` → `Ready = 1` → W2 in `GIAO LAI`, chấm xong và `ack` | Broker đưa thông điệp đang xử lý về hàng đợi khi kết nối cũ bị đóng. | ![PT3a](./anh/PT3a.png) ![PT3b](./anh/PT3b.png) |
| PT4. Tắt worker, nộp 3 bài rồi bật lại | API vẫn nhận đủ 3 bài | `202` ba lần, `Ready = 3` rồi về `0` | Producer và consumer có thể chạy ở những thời điểm khác nhau. | ![PT4a](./anh/PT4a.png) ![PT4b](./anh/PT4b.png) |

## BT1 và BT2

BT1: `priority` mặc định là `1`. API chấp nhận mức `1–3`. Mức `3` được ghi trong log worker và mức `9` trả `400`. Xem [CD1](./anh/CD1.png) và [CD2](./anh/CD2.png).

BT2: Mười bài được chia cho ba worker. Mỗi mã bài xuất hiện đúng một lần.

| Worker | Mã bài | Số bài |
| --- | --- | --- |
| W1 | 1005, 1008, 1011, 1014 | 4 |
| W2 | 1007, 1010, 1013 | 3 |
| W3 | 1006, 1009, 1012 | 3 |

<details>
<summary>Ảnh các bước TaskQueueDemo</summary>

![Bước 1 - Khởi động RabbitMQ](./anh/b11.png)
![Bước 2 - Tạo solution](./anh/b12.png)
![Bước 3 - Hợp đồng dùng chung](./anh/b13.png)
![Bước 4a - Kết nối RabbitMQ](./anh/b14a.png)
![Bước 4b - Khai báo hàng đợi](./anh/b14b.png)
![Bước 4c - Gửi việc](./anh/b14c.png)
![Bước 5 - Đăng ký worker](./anh/b15.png)
![Bước 6 - Chạy hai worker](./anh/b16.png)
![Bước 7 - Ack và nack](./anh/b17.png)
![Bước 8 - Cấu hình worker](./anh/b18.png)

</details>

<details>
<summary>Ảnh các bước EduSubmit</summary>

![Bước 1 - Hợp đồng dùng chung](./anh/b21.png)
![Bước 2 - API nộp bài](./anh/b22.png)
![Bước 3 - Gửi bài vào hàng đợi](./anh/b23.png)
![Bước 4 - Worker chấm bài](./anh/b24.png)
![Bước 5 - Chạy worker](./anh/b25.png)
![Bước 6 - Tra cứu trạng thái](./anh/b26.png)

</details>
