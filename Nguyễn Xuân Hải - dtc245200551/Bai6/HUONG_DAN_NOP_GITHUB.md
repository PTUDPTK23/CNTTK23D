# Hướng dẫn nộp Bài 6 lên GitHub

**Sinh viên:** Nguyễn Xuân Hải - DTC245200551 - CNTT K23D

## 1. Đưa bài vào repository của lớp

1. Giải nén ZIP, bên trong có một thư mục `Bai6`.
2. Mở repository của lớp đã clone trên máy (đúng repository và nhánh dùng cho các bài trước). Đảm bảo đang ở nhánh nộp bài của bạn, không trực tiếp sửa nhánh chính của lớp.
3. Sao chép nguyên thư mục `Bai6` vào thư mục sinh viên `dtc245200551.Nguyễn Xuân Hải` nếu đây là đúng tên thư mục trên repo. Không đổi tên thư mục sinh viên nếu repo lớp đặt tên khác.
4. Không đưa file ZIP bên ngoài, bin/, obj/, .vs/ hay file cá nhân vào repository. Không ghi đè bài của sinh viên khác.
5. README, 2 solution, mã nguồn, requests.http, ảnh minh chứng và báo cáo PDF nằm sẵn bên trong Bai6.

## 2. Kiểm tra và commit

Bài giảng yêu cầu ít nhất 8 commit theo bước. Các commit phải là thay đổi có thực, không tạo commit rỗng. Mở PowerShell tại thư mục sinh viên chứa Bai6 bên trong repo (không mở tại thư mục ZIP Downloads độc lập).

Kiểm tra:
```powershell
git status
git branch --show-current
```

Nếu Bai6 là thư mục mới chưa được add vào Git, có thể stage và commit theo nhóm sau. Nếu Bai6 đã commit một phần, kiểm tra git status và chỉ commit những thay đổi thực tế còn lại, không viết lại lịch sử.

```powershell
git add Bai6/.gitignore Bai6/TaskQueueDemo/TaskQueueDemo.slnx Bai6/TaskQueueDemo/src/Messaging.Contracts/Messaging.Contracts.csproj Bai6/TaskQueueDemo/src/MessageSender/MessageSender.csproj Bai6/TaskQueueDemo/src/TaskProcessor/TaskProcessor.csproj
git commit -m "Bai6 - B2: tao solution TaskQueueDemo"

git add Bai6/TaskQueueDemo/src/Messaging.Contracts/TaskMessage.cs
git commit -m "Bai6 - B3: them hop dong TaskMessage"

git add Bai6/TaskQueueDemo/src/MessageSender/Program.cs
git commit -m "Bai6 - B4: gui thong diep RabbitMQ"

git add Bai6/TaskQueueDemo/src/TaskProcessor/Program.cs Bai6/TaskQueueDemo/src/TaskProcessor/QueueWorker.cs Bai6/TaskQueueDemo/src/TaskProcessor/appsettings.json
git commit -m "Bai6 - B7: Worker Service ack nack"

git add Bai6/AsyncQueueSubmissionSystem/AsyncQueueSubmissionSystem.slnx Bai6/AsyncQueueSubmissionSystem/src/EduSubmit.Contracts/EduSubmit.Contracts.csproj Bai6/AsyncQueueSubmissionSystem/src/Submission.Api/Submission.Api.csproj Bai6/AsyncQueueSubmissionSystem/src/Grading.Worker/Grading.Worker.csproj
git commit -m "Bai6 - E1: tao solution EduSubmit"

git add Bai6/AsyncQueueSubmissionSystem/src/EduSubmit.Contracts/Messages.cs
git commit -m "Bai6 - E2: hop dong submission va priority"

git add Bai6/AsyncQueueSubmissionSystem/src/Submission.Api/Program.cs Bai6/AsyncQueueSubmissionSystem/src/Submission.Api/appsettings.json
git commit -m "Bai6 - E3: API tra 202 va gui job"

git add Bai6/AsyncQueueSubmissionSystem/src/Grading.Worker/Program.cs Bai6/AsyncQueueSubmissionSystem/LoiGiai/Notification.Worker
git commit -m "Bai6 - E5: Grading Worker va Notification"

git add Bai6/AsyncQueueSubmissionSystem/requests.http Bai6/CHAY_BAI6.cmd Bai6/scripts Bai6/HUONG_DAN_CHUP_ANH.md
git commit -m "Bai6 - bo sung kiem thu va menu chay"

git add Bai6/README.md Bai6/images Bai6/BaoCao_Bai6_DTC245200551.pdf Bai6/HUONG_DAN_NOP_GITHUB.md
git commit -m "Bai6 - tong hop anh minh chung va bao cao"

git status
git log --oneline -12
```

Không chạy `git add .` nếu repo đang có thay đổi của các bài khác.

## 3. Đẩy nhánh và tạo Pull Request

Nếu đã xác nhận đang ở đúng nhánh cá nhân:
```powershell
git push -u origin HEAD
```

Mở GitHub, vào repository lớp, bấm Compare & pull request hoặc New pull request. Chọn base là nhánh giảng viên yêu cầu, compare là nhánh cá nhân vừa đẩy. Kiểm tra Files changed chỉ chứa Bai6 trong thư mục của mình.

**Tiêu đề PR:** Bai6 - DTC245200551 - Nguyễn Xuân Hải

**Mô tả PR:**

- Nguyễn Xuân Hải - DTC245200551 - CNTT K23D.
- TaskQueueDemo: producer/worker, durable queue, ACK/NACK, prefetch.
- AsyncQueueSubmissionSystem: REST API HTTP 202, RabbitMQ, Grading.Worker, kiểm thử Priority và ba worker.
- Minh chứng chạy thực tế, redelivery, Notification.Worker, kiểm thử lỗi HTTP, README và báo cáo.
- Các phép thử chưa thực hiện riêng và giới hạn của BT4 được nêu rõ trong README.

Sau khi xem Files changed, bấm Create pull request. Không merge vào nhánh chính nếu giảng viên chưa yêu cầu. File ZIP này không chứa commit Git hay PR đã tạo; cần làm bước nộp trên repo của lớp.
