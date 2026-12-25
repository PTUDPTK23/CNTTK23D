# Bài 7 - Event-driven và pub/sub

Sinh viên Tạ Hoàng Anh, MSSV `dtc245200117`.

## Bước 0 - RabbitMQ và thông tin sinh viên

Theo slide trang 22 và hướng dẫn sinh viên mục 1.3, đặt hostname của RabbitMQ là `rmq-dtc245200117` và MSSV trong cả hai thư viện hợp đồng là `dtc245200117`.

Đã chuẩn bị hai tệp thông tin sinh viên cho PubSubDemo và EventDrivenNotificationSystem. Chưa tạo project ở bước này. Các giá trị dự kiến là `Last4 = 0117`, `Tag = [dtc245200117]`, tiền tố sự kiện `EVT-0117-` và mã bài nộp đầu tiên `11701` khi triển khai phần EduSubmit.

Máy đã kiểm tra có .NET `10.0.402`, Docker Server `29.8.2` và image `rabbitmq:3-management`. Container Bài 6 đã tắt được đổi tên thành `edusubmit-rabbitmq-bai6` để giữ dữ liệu cũ và dành tên `edusubmit-rabbitmq` cho Bài 7.

Chạy trong PowerShell tại thư mục Bai7 để có lệnh khởi động trong ảnh B1.

```powershell
docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200117 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

Chờ `Server startup complete` rồi mở trang quản trị tại `http://localhost:15672`, đăng nhập tài khoản demo `guest` và mật khẩu `guest`.

Ảnh `anh/B1.png` cần thấy PowerShell với lệnh docker run, trang Overview với node `rabbit@rmq-dtc245200117`, đường dẫn chứa MSSV và thanh tác vụ có đồng hồ. Giữ chữ đọc được và dung lượng ảnh tối đa 1 MB.

Kết quả Bước 0 đã quan sát: RabbitMQ 3.13.7 chạy với node `rabbit@rmq-dtc245200117`. Kiểm tra `rabbitmq-diagnostics -q ping` trả `Ping succeeded`, trang quản trị trả HTTP 200. Ảnh B1 cho thấy trang Overview, lệnh khởi động, đường dẫn chứa MSSV và đồng hồ máy. Ảnh PNG có dung lượng 390.055 byte, dưới 1 MB.

![B1 - PowerShell khởi động RabbitMQ và trang Overview mang MSSV](../anh/B1.png)

## Bước 1 - Event contract và routing key

Đối chiếu slide trang 23-24 với hướng dẫn sinh viên Phần 2, Bước 1-2 (trang 7-9). Để biên dịch hợp đồng, đã tạo solution PubSubDemo gồm EventContracts, EventPublisher và EventSubscriber. Hai chương trình tham chiếu EventContracts và dùng RabbitMQ.Client 7.2.2 theo hướng dẫn. Publisher ở bước này là chương trình kiểm tra hợp đồng.

Tệp dùng chung EventContracts.cs định nghĩa exchange topic dự kiến demo.events, năm routing key order.created, order.paid, order.shipped, user.registered, user.updated và record DemoEvent gồm EventId, EventType, Message, Version, Timestamp.

EventId định danh sự kiện để subscriber có thể chống trùng. EventType thể hiện loại sự kiện. Version cho biết phiên bản cấu trúc dữ liệu. Tên exchange, routing key và record được đặt trong cùng thư viện để hai bên dùng chung hợp đồng.

Chạy kiểm tra từ thư mục Bai7.

```powershell
dotnet build PubSubDemo/PubSubDemo.slnx
dotnet sln PubSubDemo/PubSubDemo.slnx list
dotnet run --no-build --project PubSubDemo/src/EventPublisher
```

| Ca kiểm tra trong hướng dẫn | Mong đợi | Kết quả thực tế |
| --- | --- | --- |
| P1-1 | Build không lỗi | 0 Warning(s), 0 Error(s) |
| P1-2 | Solution có đúng 3 project | EventContracts, EventPublisher, EventSubscriber |
| P2-1 | Publisher in 3 dòng có MSSV | Cả ba dòng bắt đầu bằng [dtc245200117] |
| P2-2 | Có 5 routing key | So routing key: 5 |
| P2-3 | EventId có 0117, hậu tố thay đổi mỗi lần chạy | EVT-0117-ae8791 và EVT-0117-23a9ce |

Ảnh bổ sung Bước 1 cho thấy các khai báo trong hợp đồng, build thành công, publisher in đúng MSSV, exchange demo.events, 5 routing key và mã sự kiện EVT-0117-b51501.

![Bước 1 - Event contract, build và kết quả kiểm tra publisher](../anh/P1-contract.png)

### Dự đoán wildcard trước khi chạy PT1

Dấu * khớp đúng một từ. Dấu # khớp không hoặc nhiều từ, các từ được phân cách bằng dấu chấm.

| Routing key | order.* | order.# | # | *.created |
| --- | --- | --- | --- | --- |
| order.created | Nhận | Nhận | Nhận | Nhận |
| order.paid | Nhận | Nhận | Nhận | Không nhận |
| order.created.v2 | Không nhận | Nhận | Nhận | Không nhận |
| order | Không nhận | Nhận | Nhận | Không nhận |
| user.registered | Không nhận | Không nhận | Nhận | Không nhận |

Dự đoán PT1 khi phát order.created.v2 là order.* không nhận, order.# và # nhận vì sau order có hai từ. Đây là dự đoán theo bảng trên, kết quả thực tế và ảnh PT1 sẽ được bổ sung khi thực hiện ca phá thử.

Ảnh B2 được chụp ở bước các subscriber đã nhận tin, thấy publisher và ba subscriber nhận 3 / 2 / 5 sự kiện. Ảnh B3 chụp bảng Bindings có đủ ba dòng. Hai ảnh này thuộc các bước sau.
