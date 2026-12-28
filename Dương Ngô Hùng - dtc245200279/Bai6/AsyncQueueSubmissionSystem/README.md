# AsyncQueueSubmissionSystem – EduSubmit nộp bài qua hàng đợi (Phần 3, PI 6.3)

API nhận bài, xếp việc chấm vào hàng đợi RabbitMQ `edusubmit.grading.jobs` rồi trả **202 Accepted** ngay; `Grading.Worker` chấm ở nền theo tốc độ riêng.

| Project | Mẫu | Vai trò |
|---|---|---|
| `src/EduSubmit.Contracts` | classlib | `MessagingNames.GradingQueue` + 4 record: `SubmitAssignmentRequest`, `GradingJobMessage`, `SubmissionAcceptedResponse`, `SubmissionStatusResponse` |
| `src/Submission.Api` | web, cổng 5000 | PRODUCER: `POST /api/submissions` → cấp mã, gửi việc, trả 202 + `statusUrl`; `GET /api/submissions/{id}` |
| `src/Grading.Worker` | console, không cổng | CONSUMER: chấm 2 giây rồi mới ack; `autoAck: false`, prefetch 1 |
| `src/Notification.Worker` | console | Chỉ dùng cho BT4: nghe CÙNG hàng đợi để quan sát |

Gói NuGet duy nhất: `RabbitMQ.Client 7.2.2`. Build: 0 Warning, 0 Error. Các ca thử nằm trong [requests.http](requests.http) (9 ca); thân JSON dùng cho curl nằm trong `samples/`.

## Chạy (ba cửa sổ)

```powershell
docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management   # cửa sổ 1
dotnet run --project src/Submission.Api                                                       # cửa sổ 2
dotnet run --project src/Grading.Worker                                                       # cửa sổ 3
# Worker khác tên / chấm lâu hơn:
$env:WORKER_NAME="W2"; $env:GRADING_DELAY_SECONDS="10"; dotnet run --project src/Grading.Worker
```

## Vì sao trả 202, luồng 5 bước

1. Máy khách `POST /api/submissions`.
2. API cấp mã (`Interlocked.Increment`, bắt đầu từ 1001), lưu trạng thái `Processing`.
3. API publish `GradingJobMessage` (JSON, Persistent, MessageId = mã bài) vào `edusubmit.grading.jobs`.
4. API trả **202 Accepted** + `Location` + `statusUrl` sau ≈ 0,1 s: API mới *nhận trách nhiệm*, chưa có điểm, nên không trả 200.
5. `Grading.Worker` nhận việc, chấm 2 giây, **xong mới ack**; broker xóa thông điệp. Máy khách hỏi lại theo `statusUrl`.

**Ready** = việc đang chờ được giao; **Unacked** = đã giao cho worker nhưng worker chưa xác nhận. Worker sập khi còn Unacked thì việc quay về Ready.

Bản giáo trình chưa có vòng phản hồi: worker chấm xong nhưng GET vẫn trả `Processing` (xem [e5-hang-doi-ve-0](docs/e5-hang-doi-ve-0.png)). Vòng phản hồi để Bài 7 (sự kiện).

## Kết quả từng bước

| Bước | Kiểm tra | Ảnh |
|---|---|---|
| E1 | Solution 3 project, tham chiếu Contracts, build thành công | [e1-build](docs/e1-build.png) |
| 1–3 | Chưa có worker: 4 lần POST đều 202, `Location: /api/submissions/1004`; GET 1001 → 200 Processing; GET 9999 → 404; JSON hỏng → 400; Ready = 4 | [e3-post-202](docs/e3-post-202.png), [e3-get-404-400](docs/e3-get-404-400.png), [e3-queues-15672](docs/e3-queues-15672.png) |
| 4–5 | Bật worker: 4 dòng "Da cham submission 1001…1004: score=8", cách nhau 2 giây; hàng đợi về Ready 0, Unacked 0 | [e5-worker-cham-4-bai](docs/e5-worker-cham-4-bai.png), [e5-hang-doi-ve-0](docs/e5-hang-doi-ve-0.png) |
| 6 | GET sau khi chấm vẫn `Processing` (giáo trình chưa có vòng phản hồi) | [e5-hang-doi-ve-0](docs/e5-hang-doi-ve-0.png) |

## Thí nghiệm

**Thí nghiệm 1 – tắt worker, nộp bài, bật lại.** 0 worker chạy, 3 lần POST đều 202 sau ≈ 0,1 s, Ready = 3. Bật worker: chấm tiếp 1005, 1006, 1007. Không bài nào mất.
Ảnh: [tn1-worker-tat-nop-3-bai](docs/tn1-worker-tat-nop-3-bai.png), [tn1-ready-3-15672](docs/tn1-ready-3-15672.png), [tn1-bat-lai-cham-3-bai](docs/tn1-bat-lai-cham-3-bai.png).

**Thí nghiệm 2 (BT3) – tắt worker giữa lúc chấm.** W1 chấm 10 giây, nhận #1008 → Ready 0, Unacked 1. Kill W1 → Ready 1, Unacked 0. Bật W2 → "Nhan #1008 GIAO LAI", chấm xong và ack. Nhờ `autoAck: false` bài không mất (at-least-once: không mất, nhưng có thể chấm trùng nếu worker sập sau khi chấm mà trước khi ack).
Ảnh: [tn2-w1-bi-tat](docs/tn2-w1-bi-tat.png), [tn2-unacked-roi-ready](docs/tn2-unacked-roi-ready.png), [tn2-w2-giao-lai](docs/tn2-w2-giao-lai.png).

**Thí nghiệm 3 (BT2) – ba worker, mười bài.**

| Worker | Bài đã chấm | Số bài |
|---|---|---:|
| W1 | 1009 · 1012 · 1015 · 1018 | 4 |
| W2 | 1010 · 1013 · 1016 | 3 |
| W3 | 1011 · 1014 · 1017 | 3 |
| Tổng | không bài nào trùng | 10 |

Lúc đang chạy: Ready 7, Unacked 3, Consumers 3. 10 bài × 2 giây xong trong ≈ 8 giây (10:11:18 → 10:11:26), một worker sẽ cần ≈ 20 giây.
Giải thích: các worker là *consumer cạnh tranh* trên một hàng đợi; broker giao vòng tròn, mỗi thông điệp cho đúng một consumer. Prefetch 1 làm mỗi worker chỉ cầm 1 việc chưa ack, nên Unacked = 3 và việc chia theo tốc độ thật. Thêm worker không phải sửa API.
Ảnh: [tn3-gui-10-bai](docs/tn3-gui-10-bai.png), [tn3-w1](docs/tn3-w1.png), [tn3-w2](docs/tn3-w2.png), [tn3-w3](docs/tn3-w3.png).

## Phá thử

| Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|
| POST thiếu `answerText` (trước BT1) | 400 | **202**; worker in "Nhan #1019" rồi lỗi, Unacked 1 kẹt mãi | Không kiểm tra đầu vào; `Grade(null)` ném lỗi trước ack | [pt1-thieu-answertext](docs/pt1-thieu-answertext.png), [pt1-worker](docs/pt1-worker.png) |
| POST JSON hỏng `{ abc` | 400 | 400, không vào hàng đợi | Minimal API từ chối khi đọc body | [e3-get-404-400](docs/e3-get-404-400.png) |
| Tắt RabbitMQ rồi POST | 503 | **500** `BrokerUnreachableException` | Phụ thuộc chuyển sang broker: không có broker thì không nhận bài | [pt2-tat-rabbitmq](docs/pt2-tat-rabbitmq.png) |
| `docker pause` RabbitMQ rồi POST | Lỗi ngay | **Treo**: sau 100 giây curl tự bỏ, API chưa trả lời | Không đặt thời hạn chờ khi kết nối/gửi | [pt3-docker-pause](docs/pt3-docker-pause.png) |
| Notification.Worker nghe chung queue (BT4) | Cả hai cùng nhận | Notification lấy mất 3/4 bài (1004–1006), Grading chỉ chấm 1003 | Một hàng đợi = các bên chia nhau | [bt4-gui-4-bai](docs/bt4-gui-4-bai.png), [bt4-grading-worker](docs/bt4-grading-worker.png), [bt4-notification-worker](docs/bt4-notification-worker.png) |

Ca "bên nhận gõ sai tên hàng đợi" đã chạy thật ở Phần 2 ([TaskQueueDemo – pt3](../TaskQueueDemo/docs/pt3-sai-ten-hang-doi.png)).

## BT1 – Priority

Thêm `int Priority = 1` ở **cuối** `SubmitAssignmentRequest` và `GradingJobMessage` (có mặc định nên máy khách và worker cũ vẫn chạy). API kiểm tra ở cửa vào: thiếu `studentId`/`answerText` → 400, priority ngoài 1..3 → 400. Worker in priority.

Kết quả: priority 3 → 202, worker in `Nhan #1001 (priority=3)`; priority 9 → 400 `priority chi nhan 1 (thuong), 2 (cao), 3 (khan).`; thiếu answerText → 400 (ca phá thử bắt buộc đã được chặn); không gửi priority → mặc định 1.
Ảnh: [bt1-priority-400](docs/bt1-priority-400.png), [bt1-worker-in-priority](docs/bt1-worker-in-priority.png).

Priority ở đây chỉ để in ra; muốn broker giao việc khẩn trước cần khai báo hàng đợi với `x-max-priority`.

## BT4 – hai dịch vụ cùng nghe một hàng đợi

Không, hai bên **không** cùng nhận: mỗi thông điệp chỉ đến một consumer, nên Notification "ăn mất" bài của Grading và các bài đó không bao giờ được chấm.

**Đề xuất sửa (fanout):** API (hoặc worker sau khi chấm) publish vào một exchange kiểu `fanout`, ví dụ `edusubmit.submissions`. Mỗi dịch vụ khai báo **hàng đợi riêng** và bind vào exchange đó: `edusubmit.grading.jobs` cho Grading.Worker, `edusubmit.notifications` cho Notification.Worker. Exchange sao chép mỗi thông điệp vào mọi hàng đợi đã bind, nên cả hai cùng nhận. Muốn tăng tốc chấm vẫn chạy nhiều Grading.Worker trên hàng đợi của nó (chia việc). Thêm dịch vụ mới chỉ cần thêm hàng đợi + binding, không sửa bên gửi.

| | Một hàng đợi, nhiều consumer | Fanout, mỗi dịch vụ một hàng đợi |
|---|---|---|
| Mỗi thông điệp đến | MỘT consumer (chia việc) | MỌI hàng đợi (sao chép) |
| Dùng khi | Nhiều worker cùng làm một loại việc | Nhiều dịch vụ làm việc khác nhau trên cùng sự kiện |
