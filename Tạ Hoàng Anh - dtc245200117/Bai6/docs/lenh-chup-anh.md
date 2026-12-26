# Lệnh chụp ảnh nộp lại Bài 6

Chạy từng khối trong **PowerShell**. Chụp toàn màn hình Windows, thấy taskbar. Mỗi ảnh cần thấy thao tác, kết quả, đường dẫn thư mục có MSSV và mã commit ngắn. Chạy `Get-Location` và `git rev-parse --short HEAD` trong terminal xuất hiện trên ảnh. Lưu ảnh PNG tối đa 1 MB vào thư mục `Bai6/anh/` với tên bên dưới.

## Chuẩn bị

Mở Docker Desktop. Chạy các dòng dưới đây mỗi khi mở một cửa sổ PowerShell mới để vào đúng bản Bài 6 đang sửa. Địa chỉ `127.0.0.2` dành cho broker thử riêng.

```powershell
Set-Location -LiteralPath 'C:\Users\haido\.codex\worktrees\bai6-pr\repo\Tạ Hoàng Anh - dtc245200117\Bai6'
$env:RabbitMQ__HostName = '127.0.0.2'
```

Trong cửa sổ chuẩn bị, tạo thư mục ảnh, build hai solution và bật broker. Nếu container này đã có sẵn thì dùng `docker start edusubmit-rabbitmq` thay cho `docker run`. Chờ `Ping succeeded` trước khi chạy các project.

```powershell
New-Item -ItemType Directory -Force anh | Out-Null
dotnet build .\TaskQueueDemo\TaskQueueDemo.slnx
dotnet build .\AsyncQueueSubmissionSystem\AsyncQueueSubmissionSystem.slnx
docker run -d --name edusubmit-rabbitmq -p 127.0.0.2:5672:5672 -p 127.0.0.2:15672:15672 rabbitmq:3-management
docker exec edusubmit-rabbitmq rabbitmq-diagnostics -q ping
```

Để chạy lại **TaskQueueDemo**, gửi trước từ một cửa sổ rồi chạy worker ở cửa sổ khác. Mỗi cửa sổ chạy hai dòng chuẩn bị ở trên trước.

```powershell
dotnet run --no-build --project .\TaskQueueDemo\src\MessageSender -- 5 'Minh chung'
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged
```

```powershell
dotnet run --no-build --project .\TaskQueueDemo\src\TaskProcessor
```

Thấy đủ năm dòng `Acked` thì có thể dừng TaskProcessor bằng Ctrl+C. Ảnh gửi và ảnh nhận của TaskQueueDemo đã có trong `docs/`.

## CD1.png · EduSubmit chạy và chấm

Xếp cửa sổ API, worker và cửa sổ gửi yêu cầu cạnh nhau. Chạy hai dòng chuẩn bị trong từng cửa sổ. Giữ cửa sổ API mở cho đến hết PT4.

**Cửa sổ API**

```powershell
dotnet run --no-build --project .\AsyncQueueSubmissionSystem\src\Submission.Api -- --urls http://localhost:5000
```

**Cửa sổ worker**

```powershell
$env:SubmissionApi__BaseUrl = 'http://localhost:5000'
$env:WORKER_NAME = 'W1'
$env:GRADING_DELAY_SECONDS = '2'
dotnet run --no-build --project .\AsyncQueueSubmissionSystem\src\Grading.Worker
```

**Cửa sổ gửi yêu cầu**. Giữ cửa sổ này cho các bước sau. Hàm dưới đây in mã HTTP và nội dung phản hồi, kể cả khi API trả lỗi.

```powershell
function Send-Bai6([string]$Json) {
    try {
        $r = Invoke-WebRequest -UseBasicParsing -Uri 'http://localhost:5000/api/submissions' -Method Post -ContentType 'application/json' -Body $Json
        "HTTP $([int]$r.StatusCode) $($r.Content)"
    } catch {
        if (-not $_.Exception.Response) { throw }
        "HTTP $([int]$_.Exception.Response.StatusCode) $($_.ErrorDetails.Message)"
    }
}
$valid = '{"assignmentId":1,"studentId":"SV001","answerText":"RabbitMQ chuyen viec cham bai sang worker chay nen.","priority":3}'
Send-Bai6 $valid
```

Chụp `CD1.png` khi thấy API nghe ở cổng 5000, HTTP 202 và dòng worker `Da cham` của cùng mã bài, có `priority=3`.

## PT1.png · Thiếu answerText

```powershell
Send-Bai6 '{"assignmentId":1,"studentId":"PT1"}'
```

Chụp khi terminal hiện lệnh và HTTP 400. Bản nộp kiểm tra đầu vào tại API theo lời giải BT1 ở trang 61 của slide, nên yêu cầu này không vào hàng đợi.

## PT2.png · Tắt RabbitMQ rồi POST bài hợp lệ

Giữ API chạy và dừng Grading.Worker bằng Ctrl+C. Trong cửa sổ gửi yêu cầu, tắt broker thử nghiệm rồi gửi một bài hợp lệ.

```powershell
git rev-parse --short HEAD
docker stop edusubmit-rabbitmq
docker ps -a --filter 'name=edusubmit-rabbitmq' --format '{{.Names}} {{.Status}}'
Send-Bai6 $valid
```

Chụp `PT2.png` khi cửa sổ gửi yêu cầu hiện `Exited` và HTTP 500, còn cửa sổ API hiện `BrokerUnreachableException`. Bật lại broker và chờ listener sẵn sàng.

```powershell
docker start edusubmit-rabbitmq
docker exec edusubmit-rabbitmq rabbitmq-diagnostics -q check_port_listener 5672
```

## PT3a.png và PT3b.png · Dừng W1 giữa lúc chấm rồi bật W2

Giữ API và RabbitMQ chạy. Trước khi gửi bài PT3, kiểm tra hàng đợi `edusubmit.grading.jobs` đang trống. Nếu còn job từ lần chạy trước, dùng một broker thử riêng và trỏ cả API lẫn hai worker tới broker đó. Các lệnh kiểm tra hàng đợi bên dưới dùng tên container `edusubmit-rabbitmq`, thay bằng tên container thử riêng nếu có.

Trong cửa sổ worker, chạy W1 với thời gian chấm dài để có thời gian dừng khi job vẫn chưa được ACK.

```powershell
$env:WORKER_NAME = 'W1'
$env:GRADING_DELAY_SECONDS = '300'
dotnet run --no-build --project .\AsyncQueueSubmissionSystem\src\Grading.Worker
```

Trong cửa sổ gửi yêu cầu, gửi đúng một bài và kiểm tra hàng đợi.

```powershell
git rev-parse --short HEAD
Send-Bai6 '{"assignmentId":1,"studentId":"PT3","answerText":"Kiem tra giao lai bai khi dung worker."}'
docker exec edusubmit-rabbitmq rabbitmqctl -q list_queues name messages_ready messages_unacknowledged
```

Khi thấy `Ready = 0` và `Unacked = 1`, bấm Ctrl+C trong cửa sổ W1. Chạy lại lệnh `list_queues` và chụp `PT3a.png` khi cả hai lần kiểm tra đều còn trên màn hình. Kết quả sau khi dừng W1 là `Ready = 1` và `Unacked = 0`.

Sau khi chụp PT3a, chạy W2 trong cửa sổ worker.

```powershell
git rev-parse --short HEAD
$env:WORKER_NAME = 'W2'
$env:GRADING_DELAY_SECONDS = '2'
dotnet run --no-build --project .\AsyncQueueSubmissionSystem\src\Grading.Worker
```

Chụp `PT3b.png` khi W2 in `GIAO LAI` và `Da cham` cho đúng mã bài trong PT3a. Dừng W2 trước khi sang PT4.

## CD2.png và PT4a.png · Dừng worker rồi nộp ba bài

Để Grading.Worker tắt. Giữ API và RabbitMQ chạy.

```powershell
1..3 | ForEach-Object {
    $job = @{ assignmentId = 1; studentId = "PT4-SV$_"; answerText = 'Thu nop khi worker dang tat.' }
    Send-Bai6 ($job | ConvertTo-Json -Compress)
}
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged consumers
```

- `PT4a.png` chụp terminal có ba mã HTTP 202 và dòng `edusubmit.grading.jobs` với `Ready=3`, `Unacked=0`. Giữ worker tắt để hai giá trị này hiện khi chụp CD2.
- `CD2.png` mở [RabbitMQ Queues](http://127.0.0.2:15672/#/queues), đăng nhập bằng tài khoản demo `guest` / `guest` và chụp bảng có cột Ready, Unacked. Dòng `edusubmit.grading.jobs` cần hiện Ready = 3, Unacked = 0.

Sau khi chụp, chạy lại lệnh Grading.Worker ở mục CD1 để xử lý ba bài. Kiểm tra hàng đợi một lần nữa rồi chụp `PT4b.png` khi thấy ba dòng `Da cham` và `Ready = 0`, `Unacked = 0`. Sau đó có thể dừng API và worker bằng Ctrl+C rồi chạy `docker stop edusubmit-rabbitmq`.

Nhúng ảnh vào README và nhật ký theo tên đã lưu. Nếu giá trị trên ảnh khác mô tả, ghi lại giá trị thực tế và kiểm tra trước khi dùng làm minh chứng.
