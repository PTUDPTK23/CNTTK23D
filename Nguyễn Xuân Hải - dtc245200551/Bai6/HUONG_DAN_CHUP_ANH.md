# Hướng dẫn mở, chạy và chụp ảnh để nộp GitHub

Nguyễn Xuân Hải – DTC245200551 – CNTT K23D

## A. Chuẩn bị

1. Giải nén ZIP bằng Extract All. Mở đúng thư mục Bai6 (nhìn thấy CHAY_BAI6.cmd).
2. Mở Docker Desktop, đợi Engine running. Nếu chưa có Docker Desktop, cần cài và bật WSL2 theo bài giảng. Kiểm tra máy đủ tài nguyên (ảo hóa hỗ trợ và đang bật).
3. Nhấp đúp CHAY_BAI6.cmd. Menu chỉ điều khiển các project trên máy, không sửa mã. Mỗi lựa chọn mở cửa sổ riêng. Đừng đóng menu.
4. Chọn 1, đợi cả hai solution và Notification.Worker báo Build succeeded, 0 Error(s). Nếu lỗi NU1301/NU1101, gửi nguyên màn hình, không chạy bước tiếp theo. Nếu thiếu SDK, kiểm tra dotnet --version.
5. Chọn 2. Đợi Docker chạy, chọn 19 mở trình duyệt, đăng nhập guest/guest, vào Queues and Streams (hoặc Queues).

Chụp bằng Win+Shift+S; giữ tên cửa sổ, dòng lệnh, kết quả và tên queue rõ ràng. Không cần chụp mã nguồn. Không chụp mật khẩu hoặc tài khoản GitHub. Chỉ gửi ảnh thật, không sửa các con số.

## B. TaskQueueDemo

| Thứ tự | Chọn menu hoặc thao tác | Chụp gì | Tên gợi ý |
|---|---|---|---|
| 1 | 1 | Build succeeded và 0 Error(s) của cả 2 solution | 01-build.png |
| 2 | 2, 19 | Docker container Running, trang Overview | 02-rabbitmq.png |
| 3 | 3 (chưa bật worker) | 5 dòng Da gui TASK | 03-sender.png |
| 4 | Tab Queues | demo.task.queue Ready=5, Unacked=0 | 04-demo-ready5.png |
| 5 | 4 rồi 5 thật nhanh | Log W1 và W2 có Nhan / Xong / ack. Nếu W2 không nhận việc, chạy chọn 3 thêm lần nữa sau khi cả hai đã Listening | 05-demo-workers.png |
| 6 | 6 khi worker đang chạy | Log lỗi tạm (nack requeue=true), GIAO LAI, thông điệp hỏng (nack requeue=false) và priority 3 (xu ly 1s) | 06-ack-nack.png |
| 7 | Tab Queues khi xử lý xong | demo.task.queue Ready=0, Unacked=0 | 07-demo-empty.png |

Có thể gửi nhiều ảnh cho một hàng. Ctrl+C trong các cửa sổ TaskProcessor W1/W2, chụp dòng tổng số việc và NACK nếu có; không dừng RabbitMQ.

## C. AsyncQueueSubmissionSystem

| Thứ tự | Chọn menu hoặc thao tác | Chụp gì | Tên gợi ý |
|---|---|---|---|
| 8 | 7 | Now listening on http://localhost:5000 | 08-api.png |
| 9 | 8 (chưa bật Grading.Worker) | 4 POST đều HTTP/1.1 202 Accepted + Processing, submissionId | 09-post202.png |
| 10 | Tab Queues | edusubmit.grading.jobs Ready=4, Unacked=0 | 10-edu-ready4.png |
| 11 | 10, nhập ID có thật từ bước 9 (thường 1001) | GET 200, 404, thiếu answerText 400, JSON hỏng 400, priority 9 400 (chụp nhiều ảnh nếu cần) | 11-http-tests.png |
| 12 | 9 | W1 Da cham 4 submission, score, ACK | 12-grade4.png |
| 13 | Tab Queues | edusubmit.grading.jobs Ready=0, Unacked=0 | 13-edu-empty.png |
| 14 | 11 | POST priority 3 -> 202 và priority 9 -> 400 | 14-priority-http.png |
| 15 | W1 | Log in priority=3 và Da cham | 15-priority-worker.png |

### Thí nghiệm tắt/bật worker

- Dừng Grading W1 bằng Ctrl+C. Chọn 12 (gửi ba bài). Chụp Queue Ready=3, Unacked=0: 16-ready3.png.
- Chọn 9, đợi log chấm đủ ba bài: 17-restart-worker.png.

### BT2 ba worker / 10 bài

- Giữ W1, chọn 13 và 14 (W2/W3). Đợi cả ba báo đang lắng nghe.
- Chọn 15 để nộp 10 bài. Trong 10 giây đầu quan sát trang Queues / chọn 20 (cột consumers=3; Ready/Unacked thay đổi). Chụp màn hình nếu thấy Unacked=3.
- Chờ hoàn tất, chụp đủ từng cửa sổ W1, W2, W3, sao cho thấy mọi dòng Da cham của đợt 10 bài và submissionId. Tên: 18-BT2-W1.png, 19-BT2-W2.png, 20-BT2-W3.png. Bắt đầu từ mã đầu tiên của đợt 10 bài, không tính các đợt trước.

### BT3 giao lại

- Dừng cả ba Grading.Worker, giữ API và RabbitMQ.
- Chọn 16 (SLOW 30 giây), đợi Listening. Chọn 17 gửi 1 bài.
- Mở Queues ngay: Ready 0, Unacked 1. Chụp 21-BT3-unacked.png và dòng Nhan #... trong SLOW.
- Trong 30 giây **đóng cửa sổ SLOW bằng X trước khi chấm xong**, chờ kết nối đóng (refresh trang). Chụp Ready=1, Unacked=0: 22-BT3-ready.png.
- Chọn 13 bật W2. Chụp dòng GIAO LAI và Da cham cùng ID: 23-BT3-redelivered.png.

### BT4 Notification cùng queue

- Chờ queue rỗng, chỉ giữ Grading W2. Chọn 18 mở Notification.Worker và đợi Listening.
- Chọn 8 nộp 4 bài mới. Chụp log của cả hai (24-BT4-grade.png, 25-BT4-notification.png). Đối chiếu ID: job được Notification ACK không chấm bên Grading.
- Dừng Notification ngay sau khi thử yên, không sử dụng cho các bài mới bình thường.

## D. Bảng phá thử (ít nhất 4 dòng theo từng phần)

Các ca API thiếu answerText, JSON hỏng, priority 9 đã có trong lựa chọn 10. Thêm ca broker tắt khi các queue rỗng, dừng worker; để API chạy. Mở PowerShell, nhập:
```powershell
docker stop edusubmit-rabbitmq
```
Chọn 21, chụp POST 503. Chọn 3, chụp lỗi kết nối sender. Sau đó `docker start edusubmit-rabbitmq` (đợi broker sẵn sàng).

Ba phá thử TaskQueueDemo bổ sung, chạy sau các kiểm thử chính:
- Mở thư mục Bai6, nhấp thanh địa chỉ File Explorer, gõ powershell rồi Enter.
- Sau khi đảm bảo mọi TaskProcessor đã dừng, RabbitMQ chạy và demo.task.queue tồn tại, chạy từng ca trong cửa sổ PowerShell. Đóng ca trước bằng Ctrl+C rồi làm ca sau.
```powershell
dotnet run --project TaskQueueDemo/src/TaskProcessor -- --Worker:QueueName=demo.task.wrong
```
Chọn 3, chụp Queues có 2 queue, job nằm demo.task.queue; dừng worker sai tên. Chạy:
```powershell
dotnet run --project TaskQueueDemo/src/TaskProcessor -- --Worker:Durable=false
```
Chụp lỗi PRECONDITION_FAILED. Chạy:
```powershell
dotnet run --project TaskQueueDemo/src/TaskProcessor -- --Worker:SkipAck=true
```
Chụp dòng SKIP ACK và Unacked=1. Dừng, chụp Ready tăng. Chọn 4 bình thường để xử lý phần tồn. Gửi ảnh 26–30 (tên tự đặt) cho mình để tính kết quả thực tế.

## E. Git & PR (thực hiện sau khi đã có repo đúng)

Bài giảng yêu cầu thư mục Bai6, ít nhất 8 commit theo bước, chỉ sửa thư mục của mình và một PR: **Bai6 - DTC245200551 - Nguyễn Xuân Hải**. Không đưa bin/, obj/ lên GitHub.
Chưa tự tạo commit vì chưa xác định repo/nhánh của lớp. Sau khi copy Bai6 vào đúng thư mục sinh viên trong repo đã clone, từ thư mục cha của Bai6, có thể tạo các commit theo nhóm thay đổi thực tế:
1. Solution/3 csproj TaskQueueDemo, .gitignore.
2. Messaging.Contracts/TaskMessage.cs.
3. MessageSender/Program.cs.
4. TaskProcessor/Program.cs, QueueWorker.cs, appsettings.json.
5. Solution/3 csproj AsyncQueueSubmissionSystem.
6. EduSubmit.Contracts/Messages.cs.
7. Submission.Api/Program.cs và appsettings.
8. Grading.Worker/Program.cs và Notification.Worker.
9. requests.http, README, CHAY_BAI6.cmd, scripts, hướng dẫn.
10. Ảnh chụp thật, cập nhật README và bảng kết quả.

Mỗi nhóm dùng git add đúng đường dẫn, git commit với thông điệp rõ ràng, kiểm tra git status trước khi đẩy. Không tạo commit rỗng hay sửa lịch sử để đạt số lượng. Chưa nộp PR cho đến khi kiểm tra build/run và có ảnh.

## F. Nếu gặp lỗi

- Docker không chạy: mở Docker Desktop và chờ Running. Không chạy broker trước khi Docker Engine sẵn sàng.
- Docker pull lỗi mạng: kiểm tra kết nối; không đổi registry lạ.
- NuGet NU1301/NU1101: thử mạng khác như trước đây, chạy build lại và gửi ảnh nếu không tải được RabbitMQ.Client.
- Address already in use 5000: đóng API cũ đang dùng cổng rồi thử lựa chọn 7.
- RabbitMQ port already allocated: kiểm tra container hoặc RabbitMQ khác, tránh tạo nhiều broker.
- Ready không đúng: kiểm tra Consumers; đợi các worker cũ xử lý xong trước khi bước tiếp theo. Không xóa message thật để tạo số liệu đẹp.
