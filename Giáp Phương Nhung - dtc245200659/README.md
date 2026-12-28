## Bước 1: Khởi chạy RabbitMQ bằng Docker
- Mục đích: Dựng nhanh một RabbitMQ broker chạy cục bộ bằng Docker mà không cần cài đặt phức tạp trên máy.
- Thực hiện: Chạy container `dusubmit-rabbitmq từ image rabbitmq:3-management, mở hai cổng:
  - Cổng 5672: Dùng cho ứng dụng .NET kết nối và gửi/nhận thông điệp.
  - Cổng 15672: Dùng cho giao diện quản trị web (RabbitMQ Management).
đăng nhập thành công vào `http://localhost:15672` bằng tài khoản mặc định :guest / guest.
![BUOC1](image.png)
## Bước 2: Tạo solution gồm 3 project
- Mục đích: Tổ chức mã nguồn theo kiến trúc rõ ràng, tách biệt hợp đồng dữ liệu dùng chung, bên gửi và bên nhận.
- Thực hiện: Tạo solution TaskQueueDemo.slnx chứa 3 project:
  - Messaging.Contracts (classlib): Chứa hợp đồng dữ liệu dùng chung.
  - MessageSende (console): Ứng dụng đóng vai trò bên gửi thông điệp.
  - TaskProcessor (worker): Ứng dụng nền đóng vai trò bên nhận và xử lý tác vụ.
![BUOC2](image-1.png)
## Bước 3: Định nghĩa hợp đồng dùng chung (TaskMessage.cs)
- Mục đích: Đảm bảo bên gửi và bên nhận dùng chung một nguồn định nghĩa duy nhất về tên hàng đợi và cấu trúc thông điệp
- Thực hiện: Tạo tệp src/Messaging.Contracts/TaskMessage.cs gồm:
  - Hằng số QueueNames.TaskQueue = "demo.task.queue" để tránh lỗi gõ sai tên hàng đợi (trình biên dịch sẽ bắt lỗi ngay nếu gõ sai tên hằng).
  - Record TaskMessage` chứa 4 trường thông tin: TaskId, TaskName, Priority và CreatedAt.
![BUOC3](image-2.png)

## Bước 4a: Khởi tạo kết nối (Connection) và kênh (Channel)
- Mục đích:Thiết lập đường truyền từ ứng dụng gửi (MessageSender) tới RabbitMQ broker.
- Thực hiện:Trong src/MessageSender/Program.cs:
  - Đọc địa chỉ broker từ biến môi trường RabbitMQ__HostName (nếu chưa đặt thì mặc định dùng localhost).
  - Tạo Connection (IConnection): Là một kết nối TCP tới broker (cổng 5672), chi phí tạo đắt nên mở một lần và dùng suốt ứng dụng.
  - Tạo Channel (IChannel): Là kênh logic nhẹ nằm bên trong connection, mọi lệnh gửi/nhận đều thực hiện qua channel.
![BUOC4a](image-3.png)

## Bước 4b: Khai báo hàng đợi (QueueDeclareAsync)
Mục đích: Tạo hàng đợi demo.task.queue theo kiểu idempotent (bên gửi hay bên nhận chạy trước đều được, nếu hàng đợi đã tồn tại đúng cấu hình thì không tạo mới và không báo lỗi).
 Thực hiện: Gọi channel.QueueDeclareAsync(...) với 4 tham số cần nhớ:
  - durable: true: Hàng đợi vẫn tồn tại sau khi RabbitMQ broker khởi động lại.
  - exclusive: false: Cho phép nhiều kết nối dùng chung hàng đợi (không bị xóa khi kết nối đóng).
  - autoDelete: false: Không tự động xóa hàng đợi khi consumer cuối cùng ngắt kết nối.
  - arguments: null: Chưa dùng tham số mở rộng (như TTL, độ dài tối đa, dead-letter).
  - Lưu ý quan trọng: Cùng tên hàng đợi phải khai báo cùng tham số. Nếu đổi tham số (ví dụ từ durable: true sang false), RabbitMQ sẽ báo lỗi PRECONDITION_FAILED. Muốn đổi thì phải xóa hàng đợi cũ trên trang quản trị `http://localhost:15672` (Delete) rồi chạy lại.
![BUOC4b](image-5.png)

## Bước 4c: Tuần tự hóa và gửi thông điệp (BasicPublishAsync)
- Mục đích:Chuyển đối tượng TaskMessage thành JSON, mã hóa UTF-8 sang mảng byte rồi gửi vào hàng đợi demo.task.queue.
- Thực hiện:
  - Sử dụng JsonSerializer.Serialize(message) và Encoding.UTF8.GetBytes(...).
  - Gắn các thuộc tính BasicProperties: ContentType = "application/json", MessageId = message.TaskId, Persistent = true (ghi xuống đĩa để tránh mất tin khi broker khởi động lại).
  - Gọi BasicPublishAsync với exchange: string.Empty (Default exchange, định tuyến theo tên queue).
- Kết quả:Chạy dotnet run --project src/MessageSender in ra 5 dòng [x] Da gui TASK-0001 ... TASK-0005 và thoát ngay (put không chặn)
![BUOC4c](image-6.png)

## Kiểm tra Bước 4: Gửi 5 việc khi CHƯA có bên nhận
- Mục đích:Xác minh thông điệp được lưu trữ an toàn trong hàng đợi demo.task.queue ngay cả khi ứng dụng nhận (TaskProcessor) chưa chạy
- Thực hiện:
  - Chạy dotnet run --project src/MessageSender để gửi 5 công việc vào hàng đợi.
  - Kiểm tra lại trên giao diện quản trị `http://localhost:15672` (tab Queues and Streams) và bằng lệnh rabbitmqctl:powershell
    docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged durable
- Kết quả:
  - Trang 15672 (tab Queues): Hàng đợi demo.task.queue ở trạng thái running, cờ D (durable = true), Ready = 5, Unacked = 0,Total = 5.
  - Terminal: Trả về chính xác demo.task.queue   5   0   true.
  - 5 công việc đang nằm chờ sẵn trong hàng đợi, chưa có bên nào nhận xử lý.
![BUOC4](image-7.png)
![BUOC4](image-8.png)

## Bước 5: Xây dựng Worker Service (TaskProcessor)
- Mục đích:Tạo ứng dụng chạy nền lâu dài (BackgroundService), kết nối bền vững tới RabbitMQ (hỗ trợ tự động kết nối lại với AutomaticRecoveryEnabled = true) để lắng nghe và xử lý các công việc từ hàng đợi demo.task.queue.
- Thực hiện:
  - Cấu hình src/TaskProcessor/Program.cs đăng ký IConnection dưới dạng Singleton (kèm AutomaticRecoveryEnabled = true, NetworkRecoveryInterval = 10s) và đăng ký dịch vụ nền QueueWorker.
  - Tạo lớp src/TaskProcessor/QueueWorker.cs kế thừa BackgroundService, khai báo hàng đợi demo.task.queue (durable: true), xử lý mô phỏng và gửi xác nhận BasicAckAsync (autoAck: false).
  - Biên dịch và chạy kiểm tra:powershell
    dotnet build src/TaskProcessor
    dotnet run --project src/TaskProcessor
![BUOC5](image-9.png)
![BUOC5](image-10.png)

## Bước 6: Đăng ký Consumer trong BackgroundService (QueueWorker)
- Mục đích: Triển khai cơ chế notify (đẩy thông điệp) —QueueWorker không phải liên tục hỏi hàng đợi, RabbitMQ sẽ tự động gọi sự kiện ReceivedAsync mỗi khi có thông điệp mới.
- Thực hiện:
  - Cập nhật src/TaskProcessor/QueueWorker.cs theo Mã nguồn 6.5:
    - Đọc thẳng mảng byte bằng ea.Body.Span (tối ưu bộ nhớ, không sao chép mảng).
    - Kiểm tra an toàn if (task is null): nếu JSON bị hỏng sẽ ghi cảnh báo và từ chối thông điệp bằng BasicNackAsync(..., requeue: false).
    - Giữ autoAck: false để chủ động xác nhận xử lý (BasicAckAsync) đảm bảo độ tin cậy.
  - Biên dịch lại dự án bằng dotnet build src/TaskProcessor.
  - Mở song song 2 Terminal: 1 chạy TaskProcessor lắng nghe trước, 1 chạy MessageSender gửi 5 công việc mới.
![BUOC6](image-11.png)

## Bước 7: Xác nhận xử lý thông điệp (BasicAck/ BasicNack)
- Mục đích: Đảm bảo độ tin cậy khi xử lý công việc theo sơ đồ quyết định 3 tình huống (Mã nguồn 6.6), tránh mất việc hoặc lặp vô tận khi gặp lỗi.
- Thực hiện:
  - Cập nhật src/TaskProcessor/QueueWorker.cs với multiple: false (tránh ack nhầm thông điệp chưa xử lý) theo 3 nhánh:
    1.Đọc được & xử lý thành công: Gọi BasicAckAsync(tag, multiple: false) để xác nhận hoàn tất và xóa khỏi hàng đợi.
    2.Lỗi tạm thời trong lúc xử lý (Exception): Gọi BasicNackAsync(tag, multiple: false, requeue: true) để trả thông điệp lại hàng đợi thử lại sau.
    3.JSON hỏng / không đọc được (JsonException hoặc task is null):Gọi BasicNackAsync(tag, multiple: false, requeue: false) để từ chối và loại bỏ, tránh vòng lặp lỗi.
  - Biên dịch lại bằng `dotnet build src/TaskProcessor và chạy kiểm tra với 2 Terminal (TaskProcessor lắng nghe và MessageSender gửi thông điệp).
![BUOC7](image-12.png)

## Kiểm tra Bước 6–7: Hai Worker chia việc, xử lý lỗi tạm và loại bỏ thông điệp hỏng
- Mục đích: Kiểm chứng thực tế khả năng phân tải giữa nhiều worker (round-robin), đảm bảo mỗi công việc chỉ được xử lý ở đúng một worker và cơ chế ack/nack hoạt động chính xác.
- Thực hiện:
  - Mở đồng thời 3 cửa sổ Terminal tại `D:\Bai6\TaskQueueDemo:
    - Terminal 1 (Worker 1):dotnet run --project src/TaskProcessor
    - Terminal 2 (Worker 2): dotnet run --project src/TaskProcessor -- --Worker:Name=W2
    - Terminal 3 (MessageSender): Gửi 5 công việc vào hàng đợi demo.task.queue bằng lệnh:powershell
      dotnet run --project src/MessageSender -- 5
  - Thực hiện thêm kiểm chứng các nhánh lỗi theo kịch bản slide (BasicNackAsync với requeue: true cho lỗi tạm thời và requeue: false cho thông điệp JSON hỏng).
![KIEMTRA BUOC6+7](image-13.png)

## Bước 8: Cấu hình và vòng đời kết nối (appsettings.json, Singleton Connection & Channel)
- Mục đích: Loại bỏ việc mã cứng (hardcode) địa chỉ máy chủ và thông số worker; quản lý đúng vòng đời IConnection(dùng lâu dài, tự động kết nối lại) và IChannel (tự đóng gọn khi ứng dụng dừng).
- Thực hiện:
  - Cập nhật src/TaskProcessor/appsettings.json để khai báo cấu hình tập trung:
    - RabbitMQ:HostName: "localhost"
    - Worker:Name: "W1"
    - Worker:DelaySeconds: 2
    - Worker:PrefetchCount: 1
  - Cập nhật src/TaskProcessor/QueueWorker.cs:
    - Đọc các tham số Worker:Name, Worker:DelaySeconds, Worker:PrefetchCount từ IConfiguration.
    - Áp dụng BasicQosAsync(prefetchSize: 0, prefetchCount: _prefetchCount, global: false) để mỗi worker chỉ giữ tối đa 1 thông điệp chưa xác nhận (ack).
    - Dùng await using var channel để kênh tự động đóng gọn khi Host hủy stoppingToken.
  - Hỗ trợ ghi đè cấu hình linh hoạt qua:
    - Biến môi trường (PowerShell):$env:RabbitMQ__HostName="10.0.0.5"
    - Đối số dòng lệnh:dotnet run --project src/TaskProcessor -- --Worker:Name=W2
  - Dừng các tiến trình cũ, biên dịch lại bằng dotnet build src/TaskProcessor và chạy kiểm chứng với 2 worker ([W1] mặc định từ appsettings.json và [W2] ghi đè từ dòng lệnh).
![BUOC8](image-14.png)