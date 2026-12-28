# Kịch bản kiểm thử Bài 6

1. `docker compose up -d`, kiểm tra RabbitMQ Management ở `http://localhost:15672`.
2. Chạy API ở cửa sổ 1.
3. Chạy ba worker với `WORKER_ID=W1`, `W2`, `W3` ở ba cửa sổ khác nhau.
4. Chạy `TaskQueueDemo -- 10`, đối chiếu log worker nhận đủ 10 bài và mỗi bài chỉ được một worker ACK.
5. Chạy worker với `STOP_BEFORE_ACK=1`, gửi một bài rồi dừng worker. RabbitMQ phải chuyển message từ Unacked về Ready. Bật worker lại để nhận và ACK.
