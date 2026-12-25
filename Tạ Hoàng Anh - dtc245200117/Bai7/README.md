# Bài 7 - Event-driven và pub/sub

Sinh viên Tạ Hoàng Anh, MSSV `dtc245200117`.

## Bước 0 - RabbitMQ và thông tin sinh viên

Theo hướng dẫn sinh viên mục 1.3 (trang 5), đặt hostname của RabbitMQ là `rmq-dtc245200117` và MSSV trong cả hai thư viện hợp đồng là `dtc245200117`.

Đã chuẩn bị hai tệp thông tin sinh viên cho PubSubDemo và EventDrivenNotificationSystem. Chưa tạo project ở bước này. Các giá trị dự kiến là `Last4 = 0117`, `Tag = [dtc245200117]`, tiền tố sự kiện `EVT-0117-` và mã bài nộp đầu tiên `11701` khi triển khai phần EduSubmit.

Máy đã kiểm tra có .NET `10.0.402`, Docker Server `29.8.2` và image `rabbitmq:3-management`. Container Bài 6 đã tắt được đổi tên thành `edusubmit-rabbitmq-bai6` để giữ dữ liệu cũ và dành tên `edusubmit-rabbitmq` cho Bài 7.

Chạy trong PowerShell tại thư mục Bai7 để có lệnh khởi động trong ảnh B1.

```powershell
docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200117 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

Chờ `Server startup complete` rồi mở trang quản trị tại `http://localhost:15672`, đăng nhập tài khoản demo `guest` và mật khẩu `guest`.

Ảnh `anh/B1.png` cần thấy PowerShell với lệnh docker run, trang Overview với node `rabbit@rmq-dtc245200117`, đường dẫn chứa MSSV và thanh tác vụ có đồng hồ. Giữ chữ đọc được và dung lượng ảnh tối đa 1 MB.

Kết quả Bước 0 đã quan sát: RabbitMQ 3.13.7 chạy với node `rabbit@rmq-dtc245200117`. Kiểm tra `rabbitmq-diagnostics -q ping` trả `Ping succeeded`, trang quản trị trả HTTP 200. Ảnh B1 cho thấy trang Overview, lệnh khởi động, đường dẫn chứa MSSV và đồng hồ máy. Ảnh PNG có dung lượng 390.055 byte, dưới 1 MB.

![B1 - PowerShell khởi động RabbitMQ và trang Overview mang MSSV](anh/B1.png)

## Phần 2 - PubSubDemo

### Bước 1 - Tạo solution và ba project (trang 7)

Đã tạo solution PubSubDemo gồm EventContracts, EventPublisher và EventSubscriber. Hai chương trình tham chiếu EventContracts và dùng RabbitMQ.Client 7.2.2 theo hướng dẫn. Đã kiểm tra P1-1 build với 0 cảnh báo, 0 lỗi và P1-2 solution có đúng ba project.

### Bước 2 - Hợp đồng sự kiện và MSSV (trang 7-9)

Đã tạo StudentInfo.cs và EventContracts.cs. Publisher dùng chương trình kiểm tra hợp đồng theo trang 8. Phần tạo solution và hợp đồng đã được thực hiện chung trước khi thống nhất dùng thứ tự của hướng dẫn sinh viên.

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

Ảnh bổ sung phần hợp đồng sự kiện cho thấy các khai báo trong hợp đồng, build thành công, publisher in đúng MSSV, exchange demo.events, 5 routing key và mã sự kiện EVT-0117-b51501.

[Ảnh minh chứng các bước P và E](docs/bai7.md)

### Dự đoán wildcard trước khi chạy PT1

Dấu * khớp đúng một từ. Dấu # khớp không hoặc nhiều từ, các từ được phân cách bằng dấu chấm.

| Routing key | order.* | order.# | # | *.created |
| --- | --- | --- | --- | --- |
| order.created | Nhận | Nhận | Nhận | Nhận |
| order.paid | Nhận | Nhận | Nhận | Không nhận |
| order.created.v2 | Không nhận | Nhận | Nhận | Không nhận |
| order | Không nhận | Nhận | Nhận | Không nhận |
| user.registered | Không nhận | Không nhận | Nhận | Không nhận |

Dự đoán PT1 khi phát order.created.v2 là order.* không nhận, còn order.# và # nhận vì sau order có hai từ. Ảnh PT1 ghi nhận publisher phát sự kiện và subscriber order.# nhận tin. Subscriber order.* đã được dừng trước lượt phát, nên ảnh không trực tiếp xác nhận kết quả của mẫu này; kết luận order.* không khớp là theo quy tắc wildcard.

Ảnh B2 cho thấy publisher và ba subscriber nhận lần lượt 3 / 2 / 5 sự kiện. Ảnh B3 cho thấy exchange demo.events có đủ ba binding.

### Bước 3 - Publisher kết nối RabbitMQ và khai báo exchange (trang 9-10)

Đã cập nhật EventPublisher theo hướng dẫn sinh viên trang 9. Publisher mở connection tên EventPublisher-dtc245200117, khai báo demo.events với type Topic, durable true, autoDelete false và arguments null. Console.ReadLine giữ kết nối mở để quan sát tab Connections.

Khai báo lặp lại cùng tham số được RabbitMQ chấp nhận. Các thành phần sau sẽ khai báo cùng cấu hình khi được triển khai. EventSubscriber hiện giữ chương trình mẫu, sẽ tạo hàng đợi riêng và binding ở Bước 5.

| Kiểm tra đã chạy | Mong đợi | Kết quả thực tế |
| --- | --- | --- |
| Build PubSubDemo | Không lỗi | 0 Warning(s), 0 Error(s) |
| Publisher khai báo exchange | Thành công, log có MSSV | EventPublisher da khai bao exchange demo.events |
| Publisher khai báo lặp lại | Thành công | Lần chạy tiếp theo không báo lỗi |
| Liệt kê exchange | demo.events, topic, durable true, auto_delete false | demo.events topic true false |

### Kiểm thử theo hướng dẫn trang 10

| Ca | Mong đợi | Kết quả đã kiểm tra |
| --- | --- | --- |
| P3-1 | Publisher khai báo demo.events thành công | Log có MSSV dtc245200117 và demo.events |
| P3-2 | Exchange kiểu topic, có durable | API quản trị xác nhận type topic, durable true, auto_delete false; ảnh P3-exchange.png thấy demo.events, topic và Features D |
| P3-3 | Tên connection có MSSV và đang chạy khi publisher chờ Enter | API quản trị và ảnh P3-connections.png đều xác nhận EventPublisher-dtc245200117, state running |
| P3-4 | Tạm đổi Topic thành Fanout sẽ lỗi | RabbitMQ trả code 406, PRECONDITION_FAILED, received fanout but current is topic |
| P3-5 | Tắt RabbitMQ rồi chạy publisher sẽ lỗi kết nối | BrokerUnreachableException: None of the specified endpoints were reachable |

Sau P3-4 đã khôi phục ExchangeType.Topic và build lại với 0 cảnh báo, 0 lỗi. Sau P3-5 đã chạy lại container cùng tên edusubmit-rabbitmq, hostname rmq-dtc245200117, có --rm và hai cổng 5672, 15672. Container được chạy nền để tiếp tục kiểm thử. Publisher khai báo lại được exchange và kiểm tra broker trả Ping succeeded.

Ảnh Bước 3 đã chụp toàn màn hình với thao tác, kết quả, MSSV và đồng hồ. Publisher giữ kết nối trong lúc chụp, thể hiện cả lệnh chạy và dòng khai báo exchange thành công.



Bước 3 đã hoàn thành kiểm thử P3-1 đến P3-5 và có hai ảnh minh chứng. Ảnh B2 và B3 được chụp sau khi hoàn thành các subscriber ở Bước 6.

### Bước 4 - Publisher phát 5 sự kiện (trang 10-12)

Đã đối chiếu mã và các ca P4-1 đến P4-3 trong hướng dẫn sinh viên. Publisher duyệt RoutingKeys.All và gửi mỗi routing key một DemoEvent lên demo.events. Các trường EventId, EventType, Message, Version và Timestamp được tuần tự hóa JSON rồi chuyển thành UTF-8.

Thuộc tính thông điệp gồm ContentType application/json, MessageId bằng EventId, Type bằng routing key và Persistent true. Publisher dùng mandatory false và kết thúc sau khi phát xong năm sự kiện.

| Ca | Mong đợi trước khi chạy | Kết quả thực tế |
| --- | --- | --- |
| P4-1 | Năm dòng Da phat với tiền tố EVT-0117-, rồi dòng Xong | Đủ năm routing key order.created, order.paid, order.shipped, user.registered, user.updated. Năm EventId khác nhau, log có MSSV dtc245200117 |
| P4-2 | Chưa có subscriber nên tab Queues không có hàng đợi | Trước khi chạy và sau khi phát đều không có hàng đợi. API quản trị xác nhận 0 hàng đợi sau khi phát |
| P4-3 | Sự kiện không được lưu để subscriber nhận sau | Không có hàng đợi nào được bind nên RabbitMQ bỏ sự kiện; mandatory false nên publisher không nhận lỗi vì không định tuyến được |

Build kiểm tra 0 cảnh báo, 0 lỗi. Lượt chạy trong ảnh lúc 08:52:18 sinh các mã EVT-0117-3bef49, EVT-0117-856211, EVT-0117-da8acd, EVT-0117-cead43 và EVT-0117-5e77d5 tương ứng năm routing key. Trang Queues trong cùng ảnh ghi All queues (0).

Lệnh chạy tại Bai7/PubSubDemo.

```powershell
$env:RabbitMQ__HostName = 'localhost'
dotnet run --project src/EventPublisher
```

Ảnh bổ sung Bước 4 thấy lệnh chạy publisher, năm sự kiện đã phát, hàng đợi trống, MSSV và thanh tác vụ có đồng hồ.


### Bước 5 - Subscriber tạo hàng đợi riêng và binding (trang 12-13)

Đã đối chiếu hướng dẫn sinh viên. Subscriber khai báo topic exchange demo.events, tạo queue theo mẫu, durable false, exclusive true và autoDelete true. Chương trình giữ kết nối chờ Enter để quan sát queue; chưa đăng ký consumer ở bước này.

| Ca | Mong đợi | Kết quả chạy thật |
| --- | --- | --- |
| P5-1 | Hai subscriber in hai tên queue | demo.subscriber.order.star và demo.subscriber.hash |
| P5-2 | Exchange có hai binding | order.* tới order.star và # tới hash |
| P5-3 | Phát 5 sự kiện, Consumers 0 | order.star Ready 3, hash Ready 5, cả hai Consumers 0 |
| P5-4 | Enter để đóng hai subscriber | Hai queue tự xóa, broker còn 0 queue |

Lượt kiểm tra lúc 08:58:52 dùng EVT-0117-2a2bfb cho order.created. Một sự kiện được chép vào mọi queue có binding khớp. Có queue và binding thì thông điệp nằm chờ được dù chưa có consumer.

Đã build với 0 cảnh báo, 0 lỗi. Ảnh P5-queues.png chụp lúc 09:14 cho thấy hai subscriber chạy bản Bước 5 được build từ commit e6cd3be, chỉ tạo queue và binding, chưa đăng ký consumer. Publisher phát đủ 5 sự kiện lúc 09:14:38. Lệnh rabbitmqctl xác nhận demo.subscriber.order.star có Ready 3, demo.subscriber.hash có Ready 5; cả hai Unacked 0 và Consumers 0. Ảnh có thao tác, kết quả, đường dẫn chứa MSSV, mã commit Bước 5 và đồng hồ máy. Kết quả đóng subscriber tự xóa queue ở P5-4 được thể hiện trong ảnh P5-autodelete.png bên dưới.


Ảnh P5-autodelete.png chụp lúc 09:16 cho thấy hai subscriber đã kết thúc sau khi nhấn Enter. Lệnh list_queues lần đầu có hai queue Ready 3 và 5; lần sau không còn dòng queue nào. Ảnh giữ đường dẫn chứa MSSV và mã commit e6cd3be, xác nhận hai queue exclusive được xóa khi kết nối của chúng đóng.


### Bước 6 - Subscriber nhận tin và ACK (trang 13-15)

Subscriber dùng AsyncEventingBasicConsumer để đọc JSON thành DemoEvent, in EventId và routing key, xử lý 500 ms rồi BasicAckAsync. Consumer dùng autoAck false. Bản ở bước này chưa có kho chống trùng.

| Ca | Mong đợi | Kết quả chạy thật |
| --- | --- | --- |
| P6-1 | order.* nhận 3 sự kiện | Nhận order.created, order.paid, order.shipped |
| P6-2 | user.* nhận 2 sự kiện | Nhận user.registered, user.updated |
| P6-3 | # nhận cả 5 | Nhận đủ 5 routing key |
| P6-4 | Hai queue nhận bản sao có cùng EventId | EVT-0117-503b40 xuất hiện ở order.* và # |
| P6-5 | demo.events có 3 binding | order.*, user.*, # tới ba queue riêng |

Lượt kiểm tra lúc 08:59:56 nhận lần lượt 3 / 2 / 5 dòng Nhan. Sau khi xử lý xong, cả ba queue có Ready 0, Unacked 0, Consumers 1. Build 0 cảnh báo, 0 lỗi.

Ảnh B2 đã chụp lúc 09:07:20–09:07:22, thấy lệnh chạy publisher và ba subscriber, đường dẫn chứa MSSV, log [dtc245200117] và đồng hồ máy. Publisher phát đủ 5 sự kiện; order.* nhận 3, user.* nhận 2, # nhận 5. EVT-0117-9df1b4 xuất hiện ở cả order.* và #, thể hiện hai bản sao của cùng sự kiện. Các mã còn lại trong ảnh là EVT-0117-0650d4, EVT-0117-8dec45, EVT-0117-c13dac và EVT-0117-1573d9.

![B2 - Publisher phát 5 sự kiện, ba subscriber nhận 3 / 2 / 5](anh/B2.png)

Ảnh B3 đã chụp lúc 09:11, thấy exchange demo.events kiểu topic, durable true và bảng Bindings đủ ba dòng: # tới demo.subscriber.hash, order.* tới demo.subscriber.order.star, user.* tới demo.subscriber.user.star. Góc phải hiển thị node rabbit@rmq-dtc245200117; ảnh có thanh tác vụ và đồng hồ máy. Ba subscriber được giữ chạy trong lúc chụp.

![B3 - Exchange demo.events với ba binding và node mang MSSV](anh/B3.png)

### Bước 7 - Chống trùng và các chế độ phát (trang 15-18)

Đã đối chiếu hướng dẫn sinh viên đến hết Phần 2. Subscriber lưu EventId đã xử lý trong ConcurrentDictionary. Khi TryAdd trả false, chương trình in Bo qua trung lap và vẫn ACK. Kho này nằm trong RAM, mất khi tiến trình khởi động lại.

Publisher hỗ trợ all, dup, v2 và routing key tùy chọn kèm số lượng. V2 dùng đối tượng JSON có thêm Priority, giữ nguyên record DemoEvent của subscriber để kiểm tra tương thích khi thêm trường.

| Ca | Mong đợi | Kết quả chạy thật |
| --- | --- | --- |
| P7-1 | dup gửi hai lần cùng EventId, nhận một lần rồi bỏ trùng | Ảnh P7-duplicate.png: EVT-0117-4d6573 được phát hai lần lúc 09:18:10; subscriber có một dòng Nhan và một dòng Bo qua trung lap cùng mã |
| P7-2 | v2 vẫn được subscriber dùng DemoEvent đọc thành công | Ảnh P7-v2.png: nhận EVT-0117-96967d lúc 09:19:01 với v2.0 và thông báo co Priority, không báo lỗi |
| P7-3 | Subscriber order.* thứ hai không dùng được queue exclusive của kết nối đầu | Ảnh P7-exclusive.png: subscriber thứ hai báo code 405 RESOURCE_LOCKED cho demo.subscriber.order.star trong khi subscriber thứ nhất còn chạy |

Đã kiểm tra thêm order.created 3 tạo đủ ba EventId và ba dòng nhận. Chế độ mặc định phát đủ năm routing key như Bước 4. Trong PT1, publisher phát order.created.v2 và subscriber order.# nhận tin. Subscriber order.* được dừng trước lúc phát, nên ảnh không ghi nhận trực tiếp kết quả của nó. Theo quy tắc topic, order.* không khớp hai từ sau order, còn order.# khớp. Sau khi xử lý, queue của order.* có Ready 0 và Unacked 0. Build 0 cảnh báo, 0 lỗi.

Ảnh P7-1 cho thấy thao tác phát dup, hai lần gửi cùng EventId và kết quả bỏ trùng. Hai cửa sổ phía trên có đường dẫn chứa MSSV và lệnh git rev-parse --short HEAD trả 0566b7a; ảnh có đồng hồ máy.


Ảnh P7-2 cho thấy publisher chạy chế độ v2 và subscriber đang chạy nhận được cùng EventId EVT-0117-96967d với phiên bản 2.0. Hai cửa sổ phía trên hiển thị đường dẫn chứa MSSV và mã commit 0566b7a; ảnh có đồng hồ máy. Subscriber vẫn dùng record DemoEvent, bỏ qua trường JSON mới Priority khi giải tuần tự.


Ảnh P7-3 chụp lúc 09:20 cho thấy subscriber order.* đầu tiên còn chạy ở trái trên. Cửa sổ phải trên chạy thêm subscriber order.* và nhận lỗi 405 RESOURCE_LOCKED do queue exclusive thuộc kết nối đầu tiên. Ảnh có lệnh chạy, kết quả, đường dẫn chứa MSSV, mã commit 0566b7a và đồng hồ máy.


Các lệnh chạy publisher trong PubSubDemo.

```powershell
dotnet run --project src/EventPublisher
dotnet run --project src/EventPublisher -- dup
dotnet run --project src/EventPublisher -- v2
dotnet run --project src/EventPublisher -- order.created 3
dotnet run --project src/EventPublisher -- order.created.v2
```

PubSubDemo đã hoàn thành đến Bước 7. Hai ảnh B2.png và B3.png ghi lại kết quả các subscriber và binding. Ba ảnh P7-duplicate.png, P7-v2.png và P7-exclusive.png ghi lại chống trùng, tương thích phiên bản 2.0 và queue exclusive. Phần 4 PT1–PT4 đã chạy và có ảnh minh chứng bên dưới.

## Phần 3 - EduSubmit 7.3

### Bước 1 - Tạo solution và năm project (trang 18-20)

Đã tạo EventDrivenNotificationSystem.slnx với năm project net10.0: EduSubmit.Contracts, Submission.Api, Grading.Worker, Notification.Api và Submission.RealtimeClient. Bốn chương trình tham chiếu EduSubmit.Contracts. Submission.Api, Grading.Worker và Notification.Api dùng RabbitMQ.Client 7.2.2; máy khách dùng Microsoft.AspNetCore.SignalR.Client 10.0.15.

Hai project web được cấu hình launchSettings.json với profile http, không tự mở trình duyệt: Submission.Api chạy cổng 5200, Notification.Api chạy cổng 5300. Cả hai appsettings.json có RabbitMq.HostName là localhost. Đã thêm .gitignore, bỏ Class1.cs mẫu; bin/obj không đưa vào Git.

| Ca | Mong đợi | Kết quả thực tế |
| --- | --- | --- |
| E1-1 | dotnet build không lỗi | Build succeeded, 0 Warning(s), 0 Error(s) |
| E1-2 | Solution có đúng 5 project | dotnet sln list liệt kê đủ năm project, tệp slnx có 5 Project |

Bước này tạo khung chương trình theo hướng dẫn; các chức năng REST, chấm bài, nhận sự kiện và SignalR được triển khai ở các bước sau. Hướng dẫn không yêu cầu ảnh B riêng tại E1; ảnh B4-B6 ở phần dưới ghi lại các bước chạy tương ứng.


Ảnh bổ sung E1-build.png chụp lúc 09:26 cho thấy lệnh dotnet sln list liệt kê đủ năm project và dotnet build --no-restore --nologo kết thúc Build succeeded in 1.4s. Ảnh có đường dẫn chứa MSSV, mã commit b2261f1 và đồng hồ máy. Ảnh được chụp sau khi hoàn thành E2, xác nhận cấu trúc solution của E1 vẫn đủ năm project và build thành công.


### Bước 2 - Hợp đồng chung và MSSV (trang 20-22)

StudentInfo.cs dùng MSSV dtc245200117 và SubmissionIdBase = int.Parse(Mssv[^4..]) * 100. Với bốn số cuối 0117, giá trị cơ sở là 11700; bài đầu tiên sẽ có mã 11701 khi API tăng bộ đếm ở Bước 3. Tag là [dtc245200117].

Messages.cs có bốn tên kênh đúng hướng dẫn: edusubmit.grading.jobs, edusubmit.submission.events, submission.graded và edusubmit.notifications.submission-graded. Sáu record dùng chung gồm SubmitAssignmentRequest, GradingJobMessage, SubmissionGradedEvent, SubmissionAcceptedResponse, SubmissionStatusResponse và SubmissionNotification, giữ đúng trường và kiểu dữ liệu trong tài liệu.

GradingJobMessage là công việc cần một worker xử lý. SubmissionGradedEvent là sự kiện kết quả đã chấm, mang đủ thông tin để dịch vụ nhận phản ứng. SubmissionNotification là dữ liệu thông báo cho máy khách SignalR.

| Ca | Mong đợi | Kết quả thực tế |
| --- | --- | --- |
| E2-1 | Build solution sau khi thêm hợp đồng không lỗi | Build succeeded, 0 Warning(s), 0 Error(s) |

Ảnh minh chứng được tập hợp trong docs/bai7.md. Bước 1-2 không có ảnh B bắt buộc riêng trong hướng dẫn. Chưa triển khai Bước 3, chưa có endpoint nộp bài hoặc luồng chấm bài chạy thực tế.

Ảnh E2-contract.png cho thấy MSSV, công thức SubmissionIdBase, các khai báo trong Messages.cs và Build succeeded. Mã commit trong ảnh là b2261f1.


### Bước 3 - Submission.Api (trang 22-25)

API nhận bài tại POST /api/submissions, tạo mã từ 11701, lưu trạng thái Processing trong RAM và gửi GradingJobMessage vào edusubmit.grading.jobs. Trả 202 kèm Location và statusUrl. GET theo mã đọc trạng thái trong API. requests.http có 8 ca theo hướng dẫn, các ca Notification.Api chờ bước 6.

| Ca | Kết quả kiểm tra thực tế |
| --- | --- |
| E3-1 | GET / trả 200 và MSSV dtc245200117 |
| E3-2 | POST trả 202, submissionId 11701, Processing |
| E3-3 | GET /api/submissions/11701 trả 200 Processing |
| E3-4 | GET mã 99999 trả 404 |
| E3-5 | POST JSON hỏng trả 400 |
| E3-6 | RabbitMQ có Ready 1, Unacked 0, Consumers 0 trước khi chạy worker |

Build 0 cảnh báo, 0 lỗi. API đã gửi một job vào RabbitMQ khi kiểm tra. Ảnh E3-submission.png ghi lại queue có Ready 1, Unacked 0 và Consumers 0 trước khi chạy worker.

### Bước 4 - Worker chấm bài (trang 26-27)

Grading.Worker nhận job từ edusubmit.grading.jobs, giả lập chấm 2 giây rồi ACK. Điểm dựa trên độ dài câu trả lời. Ở bước này worker chưa phát sự kiện, nên trạng thái ở Submission.Api vẫn là Processing.

| Ca | Kết quả kiểm tra thực tế |
| --- | --- |
| E4-1 | Worker nhận job 11701 từ E3, in score=6 |
| E4-2 | rabbitmqctl báo Ready 0, Unacked 0, Consumers 1 khi worker chạy |
| E4-3 | Trạng thái API giữ Processing theo thiết kế, chưa có đường trả kết quả từ worker |

Build 0 cảnh báo, 0 lỗi. Ở bước này worker chưa phát kết quả về API nên trạng thái vẫn là Processing sau khi job được chấm. Luồng cập nhật Graded được thêm ở Bước 5–6 qua sự kiện submission.graded và Notification.Api.

### Bước 5 - Worker phát sự kiện submission.graded (trang 27-29)

Worker khai báo exchange topic edusubmit.submission.events, durable true. Sau khi chấm, worker tạo SubmissionGradedEvent và phát với routing key submission.graded trước khi ACK job. Worker không gọi Notification.Api. Nếu worker dừng giữa lúc phát và ACK, sự kiện có thể được phát lại.

Build thành công với 0 cảnh báo, 0 lỗi. Kết quả chạy E5 có trong E5-publish.png: worker chấm bài 11702 được 6 điểm và phát submission.graded. E5-bindings.png xác nhận exchange edusubmit.submission.events là topic và chưa có binding ở bước này.

Ảnh E3-submission.png cho thấy API chạy cổng 5200, POST trả 202 với mã 11701 và Processing. Queue có Ready 1, Unacked 0, Consumers 0. Ảnh có đường dẫn MSSV, commit 04d2dac và đồng hồ máy.


Ảnh E4-worker.png cho thấy worker Bước 4 chấm bài 11701 được 6 điểm. Queue từ Ready 1 về 0, Unacked 0, Consumers 1. API vẫn trả Processing. Worker được chạy từ commit 05ee844, API và lệnh kiểm tra dùng HEAD 04d2dac.


Ảnh E5-publish.png cho thấy worker chấm bài 11702 được 6 điểm và in Da phat event submission.graded. Danh sách exchange có edusubmit.submission.events kiểu topic. Queue công việc về Ready 0, Unacked 0, Consumers 1. Ảnh có đường dẫn MSSV và HEAD 04d2dac. Ảnh E5-bindings.png xác nhận trang exchange hiển thị no bindings, type topic, durable true và node rabbit@rmq-dtc245200117.



### Bước 6 - Notification.Api nhận sự kiện (trang 29-32)

Notification.Api chạy dịch vụ nền đăng ký queue edusubmit.notifications.submission-graded bền với routing key submission.graded. Khi nhận sự kiện, dịch vụ lưu thông báo trong RAM rồi ACK. GET /api/submissions/{id}/notifications trả thông báo đã lưu hoặc 404.

### Bước 7 - Notification.Api thêm SignalR (trang 32-34)

Hub /hubs/submissions cho phép máy khách gọi WatchSubmission để vào nhóm submission:{id}. Dịch vụ nền gửi SubmissionGraded tới nhóm tương ứng sau khi lưu sự kiện. requests.http thêm ca 9 kiểm tra negotiate.

Build E6 và E7 thành công với 0 cảnh báo, 0 lỗi khi dùng thư mục đầu ra riêng vì API và worker đang chạy giữ các DLL trong thư mục bin. E6-notification.png cho thấy GET trả Graded, score 6 cho bài 11701 và Notification.Api gửi SignalR tới nhóm submission:11701. E7-signalr.png ghi lại negotiate thành công. Client SignalR đã được kiểm tra trực tiếp ở B4 và CD1.



### Bước 8 - Client SignalR (trang 34-35)

Submission.RealtimeClient kết nối hub /hubs/submissions, đăng ký nhận SubmissionGraded, gửi bài tới Submission.Api rồi gọi WatchSubmission theo mã trả về. Client chờ tối đa 15 giây để nhận điểm.

### Bước 9 - requests.http (trang 36-37)

requests.http có tám ca theo hướng dẫn và một ca kiểm tra SignalR negotiate bổ sung. Ca 3 trả 202 Processing, ca 4 đọc trạng thái Processing, ca 5 đọc kết quả Graded sau khi worker và Notification.Api xử lý. Ca 6–7 trả 404, ca 8 gửi JSON hỏng để kiểm tra 400. Nếu mã bài khác 11701, cập nhật @id theo kết quả ca 3.

Build solution thành công với 0 cảnh báo, 0 lỗi sau E8. B4–B6 ghi lại client SignalR, kết nối RabbitMQ và kết quả requests.http. Phần 4 PT1–PT4 cũng đã hoàn thành và có ảnh minh chứng.

Ảnh B4.png ghi lại bốn cửa sổ Submission.Api, Notification.Api, Grading.Worker và Submission.RealtimeClient. Client nhận SignalR cho submission 11701 với score=8; worker và Notification.Api ghi log cùng mã bài. Ảnh CD1.png là lần chạy toàn luồng khác: nộp bài 11701 lúc 11:11:57, worker chấm và client nhận score=8 lúc 11:11:59.

![B4 - Client nhận kết quả qua SignalR](anh/B4.png)

![CD1 - Chạy toàn luồng EduSubmit, client nhận điểm qua SignalR](anh/CD1.png)

Ảnh B5.png tại RabbitMQ Connections hiển thị Notification.Api-dtc245200117 và Grading.Worker-dtc245200117, cả hai ở trạng thái running.

![B5 - Hai kết nối RabbitMQ](anh/B5.png)

Ảnh B6.png chụp ca 5 trong requests.http. Notification.Api trả 200 OK cho submission 11701, MSSV dtc245200117, status Graded và score 8.

![B6 - Ca 5 trả kết quả Graded](anh/B6.png)

## Phần 4 - Phá thử

### PT1 - Wildcard với routing key có ba từ

Dự đoán trước khi chạy đã ghi ở bảng wildcard đầu README. Khi phát order.created.v2, ảnh PT1.png cho thấy publisher phát một tin và subscriber order.# nhận tin đó. Subscriber order.* đã được dừng trước khi phát, nên ảnh không chứng minh nó bỏ qua tin trong cùng lượt. Dấu * khớp đúng một từ, còn # khớp không hoặc nhiều từ. Sau order có hai từ created và v2, vì vậy theo quy tắc chỉ order.# khớp trong hai mẫu này.

![PT1 - So sánh order.* và order.#](anh/PT1.png)

### PT2 - Notification.Api tắt khi worker phát sự kiện

Dự đoán trước khi chạy: nếu hàng đợi bền đã được khai báo và bind, khi Notification.Api tắt, worker vẫn chấm và phát sự kiện. Sau khi gửi hai bài và worker xử lý xong, hàng đợi notification dự kiến có hai tin Ready, Consumers 0. Khi bật lại Notification.Api, dịch vụ nhận các tin đang chờ và ghi log cho từng bài.

Kết quả PT2: khi Notification.Api tắt, queue edusubmit.notifications.submission-graded có Ready 2, Unacked 0, Consumers 0. Bật lại Notification.Api, log nhận submission 11701 và 11702, mỗi bài score=8. Hàng đợi bền giữ sự kiện trong lúc dịch vụ nhận tắt.

![PT2a - Hai sự kiện chờ trong queue](anh/PT2a.png)

![PT2b - Notification nhận hai sự kiện khi bật lại](anh/PT2b.png)

### PT3 - Routing key sai một ký tự

Dự đoán trước khi chạy: Worker vẫn chấm bài và phát với routing key submission.grade. Notification.Api đang bind submission.graded nên dự kiến không nhận sự kiện. Client đã theo dõi bài sẽ chờ hết 15 giây rồi báo quá thời gian.

Kết quả PT3: Worker chấm submission 11704, score=8 và báo đã phát sự kiện. Dòng code tạm dùng submission.grade. Client chờ 15 giây rồi báo quá thời gian. Routing key này không khớp submission.graded mà Notification.Api đã bind nên thông báo cho bài 11704 không đến.

![PT3 - Routing key sai và Client hết thời gian chờ](anh/PT3.png)

### PT4 - Cùng EventId được phát hai lần

Dự đoán trước khi chạy: khi có khối processedIds, subscriber in Nhan một lần và Bo qua trung lap một lần cho cùng EventId. Khi tạm comment khối chống trùng rồi chạy lại subscriber, cùng EventId sẽ được in Nhan hai lần. Sau khi chụp, khối chống trùng đã được khôi phục.

Kết quả PT4a: với chống trùng, EVT-0117-9f8fca có một dòng Nhan và một dòng Bo qua trung lap. PT4b: khi comment khối chống trùng, EVT-0117-a81cd3 có hai dòng Nhan, gồm lần 2 - TRUNG. Đã bỏ comment và khôi phục code.

Nếu xử lý thanh toán hai lần, hệ thống có thể trừ tiền hai lần. Kiểm tra EventId giúp bỏ qua bản sao đã xử lý.

![PT4a - Có chống trùng](anh/PT4a.png)

![PT4b - Tạm bỏ chống trùng](anh/PT4b.png)

## Ba câu giải thích

### 1. Sự kiện khác yêu cầu thế nào? Vì sao worker không gọi Notification.Api bằng HTTP?

Yêu cầu đề nghị một bên thực hiện công việc, còn sự kiện thông báo một việc đã xảy ra. Khi chấm xong, Grading.Worker phát `submission.graded` lên exchange `edusubmit.submission.events`. Notification.Api tự nhận qua hàng đợi đã bind và gửi SignalR tới nhóm đang theo dõi bài. Worker không cần biết địa chỉ HTTP hay số lượng dịch vụ nhận điểm. Ví dụ ở B4, bài 11701 được nộp lúc 10:00:15 và client nhận điểm 8 lúc 10:00:17, khoảng 2 giây. Luồng của bài này là Submission.Api → hàng đợi `edusubmit.grading.jobs` → Grading.Worker → `submission.graded` → Notification.Api → SignalR nhóm `submission:11701` → client.

### 2. Vì sao mỗi subscriber có một hàng đợi riêng?

Các hàng đợi riêng được bind vào cùng exchange để mỗi subscriber nhận bản sao của sự kiện khớp routing key. Nếu nhiều worker dùng chung một hàng đợi như Bài 6, mỗi job thường được giao cho một worker để chia tải. Ở B2, publisher phát 5 sự kiện, `order.*` nhận 3, `user.*` nhận 2 và `#` nhận 5. Theo quy tắc topic, `order.created.v2` có ba từ nên `order.*` không khớp, còn `order.#` khớp; ảnh PT1 ghi nhận `order.#` nhận tin, nhưng subscriber `order.*` đã dừng trước lúc phát. Mỗi hàng đợi giữ phần tin phù hợp với binding của mình.

### 3. Vì sao worker phát trước, ACK sau? Subscriber làm gì khi tin có thể được giao ít nhất một lần?

Worker phát sự kiện kết quả trước khi ACK job để nếu tiến trình dừng trước khi phát, RabbitMQ còn có thể giao lại job. Nếu ACK trước rồi tiến trình dừng, job có thể mất trong khi sự kiện chưa được phát. Khi dừng sau khi phát và trước ACK, tin có thể được xử lý lại, nên subscriber cần xử lý lặp an toàn. Trong PT4a, EventId `EVT-0117-9f8fca` được nhận một lần rồi báo bỏ trùng lúc 10:27:01. Trong PT4b, khi tạm bỏ kiểm tra EventId, `EVT-0117-a81cd3` xuất hiện hai lần. Code hiện dùng bộ nhớ RAM để bỏ trùng, nên cần lưu dấu xử lý bền nếu muốn giữ khả năng này qua lần khởi động lại. Để bảo đảm broker đã nhận sự kiện trước khi ACK job, triển khai thực tế còn cần xác nhận từ broker (publisher confirms).

## Phần 5 - Bài tập

### BT1 - Analytics.Worker

Submission.Api phát thêm submission.received sau khi đẩy job. Analytics.Worker có hàng đợi bền edusubmit.analytics.submission-events, bind submission.received và submission.graded trên exchange edusubmit.submission.events. Worker đếm theo routing key và ACK sau khi in sự kiện. Bộ đếm nằm trong RAM và được đặt lại khi khởi động lại.

Build toàn solution thành công với 0 cảnh báo, 0 lỗi. Ảnh B7 ghi lại Analytics.Worker nhận submission.received và submission.graded cho cùng bài 11701, với thống kê đã nhận 1 bài và đã chấm 1 bài.

### BT3 - Nhật ký thông báo

Notification.Api ghi mỗi SubmissionGradedEvent thành một dòng JSON trong src/Notification.Api/notifications.jsonl trước khi lưu và gửi SignalR. Nếu ghi tệp gặp IOException hoặc UnauthorizedAccessException, dịch vụ ghi log lỗi và NACK với requeue=false. Tệp nhật ký sinh khi chạy được bỏ qua trong Git.

Nếu requeue=true và lỗi ghi tệp vẫn còn, cùng một tin có thể bị giao lại liên tục, gây vòng lặp. Với requeue=false, tin bị loại hoặc chuyển tới dead-letter exchange nếu đã cấu hình.

### Thảo luận mở rộng

Để Submission.Api trả trạng thái Graded, có thể cho dịch vụ này đăng ký submission.graded và cập nhật kho trạng thái theo SubmissionId. Worker tiếp tục phát sự kiện qua exchange và không cần gọi API.
Ảnh B7.png cho thấy Analytics.Worker nhận submission.received và submission.graded cho bài 11701, thống kê đã nhận 1 bài và đã chấm 1 bài. Notification.Api cũng ghi nhận bài 11701. Tệp notifications.jsonl tại thư mục Notification.Api có một dòng chứa SubmissionId 11701. Chưa thử nhánh lỗi ghi tệp của BT3.

![B7 - Analytics nhận hai sự kiện và thống kê](anh/B7.png)
