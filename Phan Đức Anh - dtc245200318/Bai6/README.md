# Bài 6 - Hàng đợi RabbitMQ và Grading Worker

**Sinh viên:** Phan Đức Anh  
**MSSV:** DTC245200318  
**Lớp:** CNTT K23D  
**Học phần:** Phát triển ứng dụng phân tán

## Mục tiêu

`Submission.Api` nhận bài rồi ghi công việc vào hàng đợi bền vững. API trả `202 Accepted` sau khi RabbitMQ xác nhận đã nhận thông điệp; `Grading.Worker` chấm bài ở nền và cập nhật kết quả qua `PUT /api/submissions/{id}/result`. Máy khách tra cứu trạng thái bằng URL trả về.

```text
requests.http -> Submission.Api -> edusubmit.grading.jobs -> Grading.Worker
                         ^                                      |
                         +------ PUT kết quả / GET trạng thái ---+
```

## Chạy trên máy có .NET 10 SDK và Docker Compose

Mở PowerShell tại thư mục `Bai6`:

```powershell
docker compose up -d rabbitmq
docker compose ps
dotnet build Bai6.slnx
```

RabbitMQ Management: http://localhost:15672  
Tài khoản demo: `edusubmit` / `edusubmit_dev`  
Hàng đợi: `edusubmit.grading.jobs` (durable, tối đa 3 mức ưu tiên).

Chạy API ở cửa sổ thứ nhất:

```powershell
dotnet run --project src/Submission.Api --urls http://localhost:5000
```

Chạy ba worker ở ba cửa sổ PowerShell riêng:

```powershell
$env:WORKER_NAME="W1"; $env:GRADING_DELAY_SECONDS="2"; dotnet run --project src/Grading.Worker
$env:WORKER_NAME="W2"; $env:GRADING_DELAY_SECONDS="2"; dotnet run --project src/Grading.Worker
$env:WORKER_NAME="W3"; $env:GRADING_DELAY_SECONDS="2"; dotnet run --project src/Grading.Worker
```

Mở `http://localhost:5000/demo.html` để thử API trên trình duyệt hoặc mở `requests.http` trong VS Code với REST Client. Gửi request nộp hợp lệ; chỉ nhận `202` khi broker xác nhận publish. Chép `submissionId` từ phản hồi để gửi GET trạng thái. Có thể nộp 10 bài và thu bảng worker thực nhận bằng:

```powershell
./scripts/Submit-Batch.ps1
```

Script đợi trạng thái `Graded` rồi ghi `docs/evidence/bt2-worker-assignments.csv`. Việc 10 bài được chia cho W1/W2/W3 phụ thuộc thời điểm mỗi worker hoàn tất; chạy lại có thể cho bảng khác. `prefetch=1` giúp mỗi worker giữ tối đa một bài chưa ACK.

## BT1 - Priority, default và kiểm tra đầu vào

Request thiếu `priority` dùng mặc định `1`. API chỉ nhận `1`, `2`, `3`, gắn priority lên AMQP message, và khai báo queue với `x-max-priority=3` để broker thật sự sắp ưu tiên. Bài ưu tiên 3 được xử lý trước các bài ưu tiên thấp hơn còn đang chờ; RabbitMQ không ngắt một bài đã được worker nhận.

`POST priority=9` hoặc thiếu `answerText` trả HTTP 400 và không gửi thông điệp. Thử cả hai case trong `requests.http`.

## BT2 - Ba worker, mười bài

Ba tiến trình cùng dùng một queue là competing consumers. RabbitMQ giao mỗi message cho một worker; không có hai worker cùng nhận một bản giao bình thường. Dùng `Submit-Batch.ps1` để ghi bảng phân công của phiên thực tế; file CSV được sinh từ `gradedBy` API nhận từ từng worker.

| Worker | Submission được worker chấm trong phiên | Số bài |
| --- | --- | ---: |
| W1 | Được ghi bởi `scripts/Submit-Batch.ps1` | Tự động đếm |
| W2 | Được ghi bởi `scripts/Submit-Batch.ps1` | Tự động đếm |
| W3 | Được ghi bởi `scripts/Submit-Batch.ps1` | Tự động đếm |
| Tổng | 10 submission; không trùng worker | 10 |

Worker mới có thể thêm độc lập, không cần sửa API. Với thời gian chấm 2 giây, ba worker làm nhanh hơn một worker vì có ba consumer xử lý song song.

## BT3 - Dừng worker giữa lúc chấm

1. Đặt `GRADING_DELAY_SECONDS=20`, chạy một worker rồi nộp một bài.
2. Trong Management kiểm tra `Ready=0`, `Unacked=1` khi worker đang giữ bài.
3. Dừng tiến trình worker trước khi hết 20 giây. Đóng channel làm RabbitMQ giao lại message chưa ACK.
4. Khởi động worker khác. Log có `GIAO LẠI`; sau khi cập nhật kết quả worker gửi ACK.

ACK gửi sau khi worker cập nhật API. Nếu worker chết trước ACK, message được giao lại (at-least-once); thao tác PUT kết quả có thể chạy lại an toàn. Thông điệp JSON lỗi được `nack` với `requeue=false`; bản triển khai thực tế nên gắn dead-letter queue để lưu lỗi thay vì loại bỏ.

## BT4 - Vì sao Notification.Worker không được nghe queue chấm?

`Notification.Worker` là ví dụ phá thử: nó khai báo và consume cùng `edusubmit.grading.jobs`. Hai consumer chia nhau công việc, vì vậy Notification.Worker có thể ACK một bài trước Grading.Worker. Bài đó không được chấm, trạng thái API còn `Queued`. Họ không cùng nhận một message; queue phân phối message cho đúng một consumer.

Sửa bằng cách để Grading.Worker phát sự kiện `SubmissionGraded` vào exchange kiểu `fanout`. Grading.Worker dùng queue công việc; Notification.Worker có queue riêng (ví dụ `edusubmit.notifications`) bind vào fanout exchange. Broker sao chép sự kiện tới mỗi queue riêng, nên mỗi dịch vụ nhận bản của mình mà không lấy mất message của dịch vụ khác.

## Bảng phá thử

Các kết quả dưới đây là kết quả cần đối chiếu khi chạy thí nghiệm trong môi trường có RabbitMQ; `scripts/Verify-Bai6.ps1` kiểm tra ba case HTTP không cần broker.

| Thao tác | Dự đoán | Kết quả mong đợi | Giải thích |
| --- | --- | --- | --- |
| POST thiếu `answerText` | API từ chối | 400; queue không đổi | Kiểm tra dữ liệu trước publish |
| POST `priority=9` | API từ chối | 400; queue không đổi | Chỉ cho phép mức 1..3 |
| Dừng RabbitMQ rồi POST hợp lệ | Broker không nhận | 503; không trả 202 | API chỉ xác nhận sau publisher confirm |
| Dừng worker khi đang giữ bài | Message chưa ACK | `Ready` tăng sau khi channel đóng | RabbitMQ giao lại message chưa xác nhận |
| Notification.Worker nghe cùng queue | Hai worker chia việc | Một bài có thể còn `Queued` | Consumer dùng chung queue là competing consumers |

## Build và kiểm tra

```powershell
dotnet build Bai6.slnx
./scripts/Verify-Bai6.ps1
```

`SubmissionStore` và trạng thái hiện đặt trong bộ nhớ để tập trung vào vòng đời queue; khởi động lại API sẽ xóa trạng thái tra cứu. Queue và message vẫn durable/persistent. Khi dùng ngoài bài thực hành, cần lưu trạng thái vào database và đặt credential RabbitMQ qua secret/env thay cho tài khoản demo.

## Thư mục

```text
Bai6/
├── src/EduSubmit.Contracts/     # request, message và kết quả dùng chung
├── src/EduSubmit.Messaging/     # queue topology + x-max-priority
├── src/Submission.Api/          # kiểm tra input, publish, GET trạng thái
├── src/Grading.Worker/          # competing consumer, manual ACK/NACK
├── src/Notification.Worker/     # ví dụ cùng queue để trả lời BT4
├── requests.http
├── scripts/                     # batch 10 bài và kiểm tra HTTP
├── docs/evidence/               # ảnh và log từng bước
├── src/Submission.Api/wwwroot/  # trang demo HTTP cục bộ
└── docker-compose.yml
```
