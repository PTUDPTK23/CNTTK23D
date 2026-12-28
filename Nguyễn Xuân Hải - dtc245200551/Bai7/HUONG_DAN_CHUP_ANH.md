# BÀI 7 – Hướng dẫn chạy và chụp ảnh trọng tâm

Nguyễn Xuân Hải — DTC245200551 — CNTTK23D

## A. Chuẩn bị (chỉ cần làm một lần)

1. Giải nén file ZIP, mở **thư mục Bai7** bằng VS Code (File > Open Folder).
2. Mở Docker Desktop, chờ Engine running. Cài extension **REST Client** (Thunder Client không đọc Send Request theo đúng đề).
3. Mở terminal PowerShell bằng Terminal > New Terminal. Kiểm tra:

```powershell
dotnet --version
docker version
```

.NET phải là 10.0.x; Docker phải có Client và Server. Không cần Node.js.

4. Từ Bai7, build hai solution (không cần tạo lại project):

```powershell
dotnet build .\PubSubDemo\PubSubDemo.slnx
dotnet build .\EventDrivenNotificationSystem\EventDrivenNotificationSystem.slnx
```

Nếu NuGet bị chặn nhưng đã có gói trong cache: thử lại từng lệnh với `--ignore-failed-sources`.
Nếu báo NU1101/NU1102 thì vẫn còn thiếu gói, cần có mạng tới nuget.org. Kiểm tra .NET 10, RabbitMQ.Client 7.2.2 và SignalR.Client 10.0.15 theo đề.
Sau khi build lần đầu, các lệnh run dưới đây có thể thêm `--no-build` trước `--` để tiết kiệm RAM; KHÔNG dùng --no-build cho PT3/PT4 sau khi sửa code.

### B1 – RabbitMQ

Nếu container cũ của Bài 6 còn chạy (lệnh xóa chỉ dành cho container tên này; bỏ qua nếu cần giữ dữ liệu cũ):

```powershell
docker rm -f edusubmit-rabbitmq
docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200551 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

Đợi "Server startup complete". GIỮ terminal này mở. Vào http://localhost:15672 (guest / guest), tab Overview.
**Chụp B1.png:** bố trí terminal thấy lệnh docker run và trình duyệt thấy `rabbit@rmq-dtc245200551`, giữ đồng hồ Windows.

## B. PubSubDemo (B2, B3, PT1, PT4)

Mỗi lệnh sau chạy trong MỘT terminal riêng. Tất cả đứng ở thư mục Bai7/PubSubDemo.
Để chia 4 terminal trong VS Code, bấm dấu + và Split Terminal; nếu dùng Windows Terminal, chia pane.

Terminal 1:
```powershell
dotnet run --project src/EventSubscriber -- "order.*"
```
Terminal 2:
```powershell
dotnet run --project src/EventSubscriber -- "user.*"
```
Terminal 3:
```powershell
dotnet run --project src/EventSubscriber -- "#"
```
Đợi cả ba có dòng Subscriber dang nghe. Terminal 4:
```powershell
dotnet run --project src/EventPublisher
```

**Chụp B2.png:** đúng 4 terminal, Publisher 5 dòng Da phat, order.* 3 dòng Nhan, user.* 2 dòng, # 5 dòng. Các EventId có EVT-0551-... và MSSV. Để các subscriber chạy.
**Chụp B3.png:** RabbitMQ > Exchanges > demo.events > Bindings (3 dòng order.*, user.*, #), hostname MSSV ở góc phải. Đừng bật order.# trước khi chụp B3.

### PT1 – wildcard

Ghi dự đoán PT1 ở README trước. Dừng terminal user.* bằng Ctrl+C (giữ order.* và #). Trong terminal đó chạy:

```powershell
dotnet run --project src/EventSubscriber -- "order.#"
```

Trong terminal Publisher chạy:

```powershell
dotnet run --project src/EventPublisher -- order.created.v2
```

**Chụp PT1.png:** Publisher phát order.created.v2; order.* không có dòng nhận mới; order.# và # có dòng cùng EventId. 4 terminal trên một ảnh. Đối chiếu giờ và ID.

### PT4 – xử lý trùng

Ghi dự đoán PT4 ở README trước. Giữ order.* chạy, có thể tắt # và order.# để bớt chật. Trong terminal Publisher:

```powershell
dotnet run --project src/EventPublisher -- dup
```

**Chụp PT4a.png:** Publisher phát hai dòng cùng EventId; subscriber nhận một lần và "Bo qua trung lap" ở lần thứ hai.

Dừng order.* bằng Ctrl+C. Mở PubSubDemo/src/EventSubscriber/Program.cs. Tìm đoạn `if (!processedIds.TryAdd(evt.EventId, 0))`. Bôi đen từ if đến dấu } ngay sau return; bấm Ctrl+/ trong VS Code để comment cả khối. Lưu Ctrl+S. Chạy lại subscriber và publisher:

```powershell
dotnet run --project src/EventSubscriber -- "order.*"
# terminal Publisher riêng, sau khi subscriber đang nghe:
dotnet run --project src/EventPublisher -- dup
```

**Chụp PT4b.png:** cùng EventId được in "Nhan" hai lần. Dừng subscriber, chọn khối vừa comment, Ctrl+/ để khôi phục, lưu. Dừng toàn bộ terminal PubSubDemo (Ctrl+C từng terminal, KHÔNG dừng RabbitMQ).

## C. EduSubmit (B4, B5, B6, PT2, PT3, B7)

Tất cả terminal phần này đứng ở **Bai7/EventDrivenNotificationSystem**. Nếu đang ở PubSubDemo, `cd ..\EventDrivenNotificationSystem`. Từ Bai7 thì `cd EventDrivenNotificationSystem`.

Terminal 1:
```powershell
dotnet run --project src/Submission.Api
```
Chờ Now listening on: http://localhost:5200.

Terminal 2:
```powershell
dotnet run --project src/Notification.Api
```
Chờ "Notification.Api dang nghe event submission.graded" và cổng 5300.

Terminal 3:
```powershell
dotnet run --project src/Grading.Worker
```
Chờ Worker dang nghe job.

Terminal 4:
```powershell
dotnet run --project src/Submission.RealtimeClient
```
**Chụp B4.png:** 4 terminal cùng ảnh: API nhận 55101, worker chấm và phát, Notification.Api nhận và gửi SignalR, client "SignalR: submission 55101 da cham xong, score=8" (điểm/mã thực tế từ máy). Nếu đã từng nộp, mã có thể khác; ghi đúng mã.
**Chụp B5.png:** RabbitMQ > Connections. Thấy Grading.Worker-dtc245200551, Notification.Api-dtc245200551 và hostname MSSV.

### B6 – kiểm thử REST

Giữ 3 dịch vụ chạy. Mở requests.http trong VS Code và lần lượt bấm Send Request trên ca 1, 2, 3.
- Ca 1, 2: 200.
- Ca 3: 202 Processing. Ghi submissionId trả về (nếu B4 là 55101, thường ca này là 55102).
- Sửa biến `@id` đầu file thành mã ca 3, lưu Ctrl+S.
- Ca 4: 200 Processing (API không nhận kết quả chấm).
- Chờ worker chấm ít nhất 2 giây, ca 5: 200 Graded + score.
- Ca 6, 7: 404. Ca 8: 400. Ca 9: 200 (thêm, không bắt buộc).

**Chụp B6.png:** để requests.http bên trái (thấy ca 4/5 và @id nếu vừa màn hình), ca 5 phản hồi bên phải thấy HTTP 200, "status":"Graded", "score", studentId dtc245200551 và mã bài. Có thể cho thấy ca 4 Processing ở một pane phụ nếu đủ chỗ; không cần chụp 8 ảnh riêng. Ghi kết quả cả 8 ca trong README.

### PT2 – tắt dịch vụ thông báo

Ghi dự đoán trước. Lưu ý Notification.Api phải từng chạy và bind queue. Dừng riêng terminal 2 bằng Ctrl+C. Giữ API + Worker chạy. Trong requests.http bấm Send Request ca 3 đúng hai lần. Chờ Worker chấm cả hai.
**Chụp PT2a.png:** RabbitMQ > Queues and Streams, hàng đợi edusubmit.notifications.submission-graded có Ready 2, Consumers 0 (bấm hàng đợi nếu bảng không hiện Consumers); cạnh đó có log worker chấm 2 mã.
Chạy lại terminal 2:
```powershell
dotnet run --project src/Notification.Api
```
**Chụp PT2b.png:** Notification.Api mới chạy nhận đúng hai mã bài, có thể kèm Queues Ready 0. Điền mã thực tế vào README.

### PT3 – sai routing key

Ghi dự đoán trước. Dừng Worker (terminal 3), mở src/Grading.Worker/Program.cs.
Tìm dòng có chú thích PT3, đổi TẠM:
```csharp
routingKey: MessagingNames.SubmissionGradedRoutingKey,
```
thành:
```csharp
routingKey: "submission.grade",
```
Lưu rồi chạy lại Grading.Worker. Khi worker đã nghe, chạy lại Submission.RealtimeClient, đợi đủ 15 giây.
**Chụp PT3.png:** code hiện key sai, worker vẫn "Da phat", client "Qua thoi gian cho thong bao SubmissionGraded". Giữ MSSV trên ảnh.
Dừng Worker, sửa lại routing key thành MessagingNames.SubmissionGradedRoutingKey, lưu và chạy lại Worker. Không nộp bản sai.

### B7 – cộng điểm BT1

Giữ 3 dịch vụ chạy đúng. Mở terminal riêng:
```powershell
dotnet run --project src/Analytics.Worker
```
Chờ Analytics.Worker dang nghe hai event rồi nộp bài mới ở requests.http ca 3 hoặc RealtimeClient.
**Chụp B7.png:** Analytics.Worker hiện submission.received và submission.graded có cùng mã bài, số đếm tăng. Nếu Analytics mới bắt đầu và đây là bài đầu nó nhận thì 1/0 -> 1/1. Không bắt buộc có đúng 1 nếu hàng đợi đã từng chạy.

BT3 tùy chọn, đã có mã: dừng Notification.Api rồi chạy:
```powershell
dotnet run --project src/Notification.Api -- --Notifications:WriteJsonl=true
```
Nộp thêm một bài; thư mục làm việc của Notification.Api có notifications.jsonl. Không cần chụp thêm nếu đã nộp B7, vì điểm cộng tối đa 0,5. Chạy lại bình thường nếu không cần ghi tệp.

## D. Nộp bài lên GitHub

1. Ảnh cần chụp đúng 12 ảnh bắt buộc: B1-B6, PT1, PT2a, PT2b, PT3, PT4a, PT4b. B7 là ảnh cộng điểm thứ 13. Slide 58 còn liệt kê CD1.png (ảnh chạy đúng) nhưng không có điểm riêng trong bảng; nếu giảng viên yêu cầu, chụp thêm lần chạy đúng sau khi khôi phục PT3/PT4.
2. Win+Shift+S hoặc Print Screen rồi lưu PNG/JPG vào Bai7/anh; ảnh đọc được, ≤1 MB, không cắt đồng hồ và MSSV. Không dùng ảnh mẫu.
3. Mở README.md: điền số liệu, EventId, thời gian thực tế, dự đoán đã ghi; không để các chỗ [điền...] khi nộp.
4. Copy thư mục Bai7 vào thư mục sinh viên trong repo lớp. KHÔNG upload bin/obj; .gitignore đã có. Nếu upload web thủ công, loại bỏ các thư mục build.
5. Cần ít nhất 8 commit theo bước, không gom 1 commit duy nhất. Ví dụ dưới đây chạy từ thư mục gốc repo lớp; nếu Bai7 nằm trong thư mục tên sinh viên, cd vào thư mục sinh viên trước khi dùng. Commit từng nhóm ngay khi đã hoàn thành và chụp ảnh tương ứng (nếu chưa có ảnh, bỏ đường dẫn ảnh khỏi lệnh, bổ sung ở commit PT/ảnh sau).

```powershell
git status
git add Bai7/.gitignore Bai7/anh/B1.png
git commit -m "Bai7 - B0: RabbitMQ MSSV"
git add Bai7/PubSubDemo/PubSubDemo.slnx Bai7/PubSubDemo/src/EventContracts
git commit -m "Bai7 - P1: contract va MSSV"
git add Bai7/PubSubDemo/src/EventPublisher
git commit -m "Bai7 - P2: publisher topic"
git add Bai7/PubSubDemo/src/EventSubscriber Bai7/anh/B2.png Bai7/anh/B3.png
git commit -m "Bai7 - P3: subscriber va binding"
git add Bai7/EventDrivenNotificationSystem/EventDrivenNotificationSystem.slnx Bai7/EventDrivenNotificationSystem/src/EduSubmit.Contracts Bai7/EventDrivenNotificationSystem/src/Submission.Api
git commit -m "Bai7 - E1: Submission API va contract"
git add Bai7/EventDrivenNotificationSystem/src/Grading.Worker
git commit -m "Bai7 - E2: worker phat event"
git add Bai7/EventDrivenNotificationSystem/src/Notification.Api
git commit -m "Bai7 - E3: notification SignalR"
git add Bai7/EventDrivenNotificationSystem/src/Submission.RealtimeClient Bai7/EventDrivenNotificationSystem/requests.http Bai7/anh/B4.png Bai7/anh/B5.png Bai7/anh/B6.png
git commit -m "Bai7 - E4: client va REST test"
git add Bai7/EventDrivenNotificationSystem/src/Analytics.Worker Bai7/anh/B7.png
git commit -m "Bai7 - BT1: analytics worker"
git add Bai7/README.md Bai7/HUONG_DAN_CHUP_ANH.md Bai7/anh
git commit -m "Bai7 - PT: minh chung va giai thich"
git status
git log --oneline -12
git push
```

Tạo PR từ branch Bài 7 của em về branch lớp đã chỉ định.
**Tiêu đề PR:** Bai7 - DTC245200551 - Nguyễn Xuân Hải

**Mô tả PR:** PubSubDemo topic exchange; hệ thống EduSubmit RabbitMQ + SignalR; REST 8 ca; thử PT1–PT4; Analytics.Worker; README và ảnh theo MSSV.

Lưu ý: Mã nguồn dùng đúng hợp đồng và phiên bản được nêu trong tài liệu. Môi trường tạo file chưa có dotnet và Docker, vì vậy chưa xác nhận build hoặc kết quả thực thi. Cần chạy kiểm thử trên máy em trước khi nộp.
