# Danh mục ảnh minh chứng

Ảnh thực tế chụp trên máy Windows ngày 18/12/2026. Chỉ cắt vùng cửa sổ/đầu ra cần thiết để bỏ phần giao diện không liên quan và khoảng trống; không chỉnh sửa dòng lệnh, log, số liệu hoặc mã trạng thái.

| STT | Ảnh | Nội dung | Tệp ảnh đã gửi |
|---:|---|---|---|
| 01 | [01-build.png](01-build.png) | Build hai solution và Notification.Worker thành công trên .NET SDK 10.0.403; Docker chưa cài tại thời điểm build. | image(20261218-015648).webp |
| 02 | [02-docker-engine.png](02-docker-engine.png) | Docker Desktop: Engine running sau khi cài WSL 2. | image(20261218-032516).webp |
| 03 | [03-rabbitmq-container.png](03-rabbitmq-container.png) | Docker kéo image rabbitmq:3-management và container edusubmit-rabbitmq ở trạng thái Up. | image(20261218-032742).webp |
| 04 | [04-rabbitmq-overview.png](04-rabbitmq-overview.png) | RabbitMQ Management hoạt động, RabbitMQ 3.13.7. | image(20261218-033443).webp |
| 05 | [05-demo-send5.png](05-demo-send5.png) | MessageSender gửi 5 công việc TASK-0001 đến TASK-0005. | image(20261218-033758).webp |
| 06 | [06-demo-ready10.png](06-demo-ready10.png) | Hai lần gửi được tích lũy: demo.task.queue Ready=10, Unacked=0, Total=10. | image(20261218-034153).webp |
| 07 | [07-demo-send5-repeat.png](07-demo-send5-repeat.png) | Gửi đợt 5 công việc mới để quan sát hai worker chia nhau. | image(20261218-034515).webp |
| 08 | [08-demo-w1.png](08-demo-w1.png) | TaskProcessor W1 xử lý TASK-0001, 0003, 0005, đều ACK. | image(20261218-034551).webp |
| 09 | [09-demo-w2.png](09-demo-w2.png) | TaskProcessor W2 xử lý TASK-0002, 0004, đều ACK. | image(20261218-034618).png |
| 10 | [10-demo-errors-sender.png](10-demo-errors-sender.png) | Gửi một lỗi tạm, một JSON hỏng và ba công việc priority 3. | image(20261218-034707).webp |
| 11 | [11-demo-ack-nack-w1.png](11-demo-ack-nack-w1.png) | W1: NACK requeue=true với lỗi tạm, requeue=false với JSON hỏng; priority 3 xử lý 1 giây. | image(20261218-034739).png |
| 12 | [12-demo-ack-nack-w2.png](12-demo-ack-nack-w2.png) | W2: nhận GIAO LAI, ACK lỗi tạm sau xử lý và ACK hai việc priority 3. | image(20261218-034750).webp |
| 13 | [13-submission-api.png](13-submission-api.png) | Submission.Api lắng nghe http://localhost:5000. | image(20261218-034849).png |
| 14 | [14-post4.png](14-post4.png) | POST đến bài số 4/4, các phản hồi nhìn thấy có HTTP 202 và status Processing. | image(20261218-034928).png |
| 15 | [15-grading-ready4.png](15-grading-ready4.png) | edusubmit.grading.jobs có Ready=4, Unacked=0; demo.task.queue đã rỗng. | image(20261218-034959).webp |
| 16 | [16-grading-w1-four.png](16-grading-w1-four.png) | Grading W1 chấm bài 1001–1004, cả bốn score=8 và ACK. | image(20261218-035121).png |
| 17 | [17-api-invalid.png](17-api-invalid.png) | Thiếu answerText, JSON hỏng và priority 9 đều trả HTTP 400. | image(20261218-035242).webp |
| 18 | [18-api-get.png](18-api-get.png) | GET / và GET 1001 trả HTTP 200; mã không tồn tại trả HTTP 404. | image(20261218-035335).webp |
| 19 | [19-bt1-priority.png](19-bt1-priority.png) | Priority 3 được nhận (202, ID 1005); priority 9 bị từ chối (400). | image(20261218-035421).webp |
| 20 | [20-bt2-post10-start.png](20-bt2-post10-start.png) | Bắt đầu đợt gửi 10 bài, HTTP 202, ID bắt đầu 1006. | image(20261218-035709).webp |
| 21 | [21-bt2-post10-end.png](21-bt2-post10-end.png) | Kết thúc đợt gửi 10 bài, HTTP 202, ID cuối 1015. | image(20261218-035831).webp |
| 22 | [22-bt2-w1.png](22-bt2-w1.png) | W1 ACK 1006, 1009, 1012, 1015; cũng xác nhận BT1 ID 1005 priority 3. | image(20261218-035937).png |
| 23 | [23-bt2-w2.png](23-bt2-w2.png) | W2 ACK 1007, 1010, 1013. | image(20261218-035947).png |
| 24 | [24-bt2-w3.png](24-bt2-w3.png) | W3 ACK 1008, 1011, 1014. | image(20261218-035957).png |
| 25 | [25-bt3-post1016.png](25-bt3-post1016.png) | POST bài 1016 được chấp nhận, HTTP 202. | image(20261218-040137).webp |
| 26 | [26-bt3-slow1016.png](26-bt3-slow1016.png) | Worker SLOW nhận 1016, dự kiến chấm 30 giây, chưa ACK trong ảnh. | image(20261218-040152).webp |
| 27 | [27-bt3-ready1016.png](27-bt3-ready1016.png) | Sau khi đóng SLOW, hàng đợi chấm bài Ready=1, Unacked=0. | image(20261218-040227).webp |
| 28 | [28-bt4-notification1016.png](28-bt4-notification1016.png) | Notification.Worker nghe chung queue, ghi nhật ký bài 1016 nhưng không chấm. | image(20261218-040334).webp |
| 29 | [29-post1017.png](29-post1017.png) | Bài kiểm thử mới 1017 được tiếp nhận, HTTP 202. | image(20261218-040536).webp |
| 30 | [30-grading-w1-1017.png](30-grading-w1-1017.png) | Sau khi đóng Notification, mở W1: bài 1017 chấm 8, ACK. | image(20261218-040551).png |
| 31 | [31-bt3-slow1018.png](31-bt3-slow1018.png) | Lặp lại BT3: SLOW nhận bài 1018, chấm 30 giây; chưa ACK trong ảnh. | image(20261218-040704).webp |
| 32 | [32-bt3-redelivered1018.png](32-bt3-redelivered1018.png) | W1 nhận lại chính ID 1018, có GIAO LAI, score=8 và ACK. | image(20261218-040743).webp |
| 33 | [33-queues-before-stop.png](33-queues-before-stop.png) | Hai hàng đợi Ready=0, Unacked=0; queue chấm bài có 1 consumer, durable=true. | image(20261218-040821).webp |
| 34 | [34-broker-running-202.png](34-broker-running-202.png) | Lần đầu thử mục 21 khi broker vẫn chạy: HTTP 202, ID 1019. | image(20261218-040919).webp |
| 35 | [35-broker-stopped-503.png](35-broker-stopped-503.png) | Dừng container rồi thử lại: HTTP 503 Service Unavailable. | image(20261218-041103).webp |
