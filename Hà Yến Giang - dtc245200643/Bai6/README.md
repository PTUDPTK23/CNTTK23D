 ## Bài 6 - RABBITMQ: TASK QUEUE DEMO
- **Họ tên:** Hà Yến Giang
- **MSSV:** DTC245200643
- **Lớp:** CNTT K23D

# PHẦN 1
## BƯỚC 1
 ![tao solution](img/buoc2-tao-solution.png)

## BƯỚC 4
![gui 5 thong diep](img/buoc4-gui-5-thong-diep.png)
![kiem tra queues](img/buoc4-kiem-tra-queues.png)

## BƯỚC 6-7
### 1. Hai Worker cùng xử lý thông điệp
Khởi chạy hai Worker W1 và W2, gửi 5 công việc từ MessageSender. Hai Worker cùng nhận và xử lý các công việc trong RabbitMQ. Sau khi xử lý thành công, Worker gửi ACK để xác nhận thông điệp.
![Hai worker xu ly 5 cong viec](img/buoc6-7-hai-worker.png)

### 2. Xử lý lỗi tạm thời và Requeue
Gửi một công việc có tên `tam-thoi`. Worker mô phỏng lỗi lần đầu và gửi NACK với `requeue=true`. RabbitMQ đưa thông điệp trở lại hàng đợi để Worker nhận lại và xử lý thành công.
![Xu ly loi tam thoi va requeue](img/buoc6-7-requeue.png)

### 3. Từ chối thông điệp JSON không hợp lệ
Gửi một thông điệp JSON bị lỗi định dạng. Worker phát hiện lỗi và gửi NACK với `requeue=false`, RabbitMQ loại thông điệp khỏi hàng đợi.
![Tu choi thong diep JSON hong](img/buoc6-7-nack.png)

### 4. Kiểm tra trạng thái RabbitMQ Queue
Sau khi hoàn thành xử lý, kiểm tra RabbitMQ Management. Các thông số Ready, Unacked và Total đều bằng 0.
![Kiem tra queues sau xu ly](img/buoc6-7-kiem-tra-queues.png)

## BƯỚC 8
### 1. Khởi chạy hai Worker với cấu hình riêng
Khởi chạy hai Worker W1 và W2. Worker W1 sử dụng tên mặc định trong `appsettings.json`, Worker W2 sử dụng tham số dòng lệnh `--Worker:Name=W2`. Cả hai cùng kết nối RabbitMQ với `PrefetchCount=1` và `DelaySeconds=2`.
![Hai worker chay voi cau hinh rieng](img/buoc8-connection-worker.png)

### 2. Kiểm tra Build chương trình
Thực hiện Build dự án TaskProcessor vào thư mục `publish/TaskProcessorV2`. Kết quả Build thành công và tạo file `TaskProcessor.dll` để chạy Worker.
![Build TaskProcessor thanh cong](img/buoc8-build.png)

### 3. Kiểm tra vòng đời và dừng Worker
Sử dụng `Ctrl + C` để dừng hai Worker. Host gửi tín hiệu hủy đến Worker thông qua `CancellationToken`, Worker kết thúc hoạt động và giải phóng Channel đã sử dụng.
![Dung worker an toan](img/buoc8-shutdown.png)

# PHẦN 2: AsyncQueueSubmissionSystem
## BƯỚC 1
 ![tao solution](img/E1-tao-solution.png)

## BƯỚC 1 - 3: API nhận bài và trả HTTP 202
![API trả 202](img/E3-api-tra-202.png)
![API trả 404](img/E3-api-tra-404.png)

## BƯỚC 5: Chạy Grading.Worker và chấm bài
![Worker chấm 4 bài](img/E5-worker-cham-bai.png)
![RabbitMQ hàng đợi đã xử lý hết](img/E5-queue-ready-0-unacked-0.png)

## BƯỚC 6: Kiểm tra trạng thái bài nộp
![Kiểm tra trạng thái Processing](img/E6-kiem-tra-trang-thai.png)