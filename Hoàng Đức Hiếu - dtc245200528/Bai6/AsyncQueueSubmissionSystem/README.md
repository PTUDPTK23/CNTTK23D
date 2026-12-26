# Async Queue Submission System

## Yêu cầu

- .NET 10 SDK
- RabbitMQ đang chạy tại `localhost`

## Chạy

Mở terminal tại thư mục dự án rồi chạy API, grading worker và notification worker ở ba terminal riêng.

```powershell
dotnet run --project src/Submission.Api --urls http://localhost:5000
```

```powershell
$env:WORKER_NAME="W1"
dotnet run --project src/Grading.Worker
```

```powershell
dotnet run --project src/Notification.Worker
```

Có thể chạy thêm worker với tên W2 hoặc W3. Các worker cùng nhận message từ một queue, `prefetch=1` giúp phân phối công việc theo worker rảnh.

## Kiểm tra API

Gửi request trong `requests.http`. API trả HTTP 202 ngay sau khi gửi job vào queue. Dùng URL `statusUrl` trong phản hồi để xem trạng thái, điểm và worker đã chấm.

Ưu tiên nhận giá trị từ 1 đến 3. Queue hỗ trợ priority tối đa 3 và message được lưu bền vững. Worker ACK sau khi chấm xong, loại message sai định dạng bằng NACK không requeue, và requeue lỗi tạm thời.

## Mô phỏng worker bị dừng

Chạy worker với biến môi trường `CRASH_ONCE=true`, sau đó gửi một bài. Worker sẽ dừng trước ACK. RabbitMQ đưa message trở lại queue và worker khác có thể nhận lại.

## Phần notification

Grading worker phát kết quả lên fanout exchange `edusubmit.notifications`. Notification worker và API có queue riêng, nên cả hai đều nhận được kết quả. Khi cần thêm dịch vụ gửi email hoặc cập nhật dashboard, bind queue riêng của dịch vụ vào cùng exchange.
