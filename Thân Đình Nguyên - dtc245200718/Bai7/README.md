# BÀI 7 – EVENT-DRIVEN VÀ PUBLISH/SUBSCRIBE

- Họ tên: Thân Đình Nguyên
- MSSV: dtc245200718

## PT1 – Kiểm tra sự khác nhau giữa order.* và order.#

### Dự đoán
Em dự đoán khi Publisher phát sự kiện order.created.v2
thì Subscriber đăng ký order.# sẽ nhận được sự kiện,
còn Subscriber đăng ký order.* sẽ không nhận được.

### Kết quả thực tế
Subscriber order.* không nhận được sự kiện.
Subscriber order.# nhận được sự kiện order.created.v2.

### Giải thích
Ký tự * chỉ khớp với đúng một từ, còn ký tự # có thể
khớp với không hoặc nhiều từ. Vì order.created.v2
có hai từ phía sau order nên chỉ order.# nhận được.
## PT2 – Tắt Notification.Api

### Dự đoán
Em dự đoán khi tắt Notification.Api, Worker vẫn chấm
bài bình thường. Các sự kiện sẽ được lưu trong hàng
đợi RabbitMQ và được xử lý khi Notification.Api chạy lại.

### Kết quả thực tế
Khi tắt Notification.Api, Worker vẫn chấm bài bình thường.
RabbitMQ hiển thị Ready = 2. Khi bật lại Notification.Api,
hệ thống nhận đủ hai sự kiện 71801 và 71802.

### Giải thích
Hàng đợi được khai báo durable, exclusive = false và
autoDelete = false nên vẫn tồn tại khi Notification.Api
ngắt kết nối. RabbitMQ giữ các sự kiện chờ đến khi
dịch vụ hoạt động trở lại.
## PT3 – Sai routing key

### Dự đoán
Em dự đoán Worker vẫn chấm bài và phát sự kiện,
nhưng Notification.Api không nhận được do sai routing key.
Máy khách sẽ hết thời gian chờ sau 15 giây.

### Kết quả thực tế

RealtimeClient kết nối SignalR thành công và nộp bài
71801 với trạng thái Processing. Sau 15 giây chờ,
client không nhận được thông báo SubmissionGraded
và báo quá thời gian chờ.

### Giải thích

Do routing key được sửa thành submission.grade
trong khi hàng đợi của Notification.Api được binding
với submission.graded nên sự kiện không khớp.
RabbitMQ không chuyển sự kiện đến hàng đợi thông báo,
dẫn đến client hết thời gian chờ.

## Ảnh minh chứng

### RabbitMQ khởi động và giao diện quản trị

![RabbitMQ khởi động và giao diện quản trị](anh/01-rabbitmq-khoi-dong.png)

### Publisher và Subscriber trao đổi sự kiện

![Publisher và Subscriber trao đổi sự kiện](anh/02-pubsub-publisher-subscriber.png)

### Binding của topic exchange

![Binding của topic exchange](anh/03-topic-exchange-bindings.png)

### Các dịch vụ xử lý bài nộp và thông báo

![Các dịch vụ xử lý bài nộp và thông báo](anh/04-dich-vu-xu-ly-submission.png)

### Các kết nối dịch vụ đến RabbitMQ

![Các kết nối dịch vụ đến RabbitMQ](anh/05-rabbitmq-connections.png)

### Kiểm tra API và trạng thái chấm bài

![Kiểm tra API và trạng thái chấm bài](anh/06-api-submission-response.png)

### PT1: kiểm tra order.* và order.#

![PT1: kiểm tra order.* và order.#](anh/07-pt1-order-wildcards.png)

### RabbitMQ giữ sự kiện trong hàng đợi

![RabbitMQ giữ sự kiện trong hàng đợi](anh/08-rabbitmq-queues.png)

### PT2: Notification.Api xử lý sự kiện sau khi chạy lại

![PT2: Notification.Api xử lý sự kiện sau khi chạy lại](anh/09-pt2-notification-reconnect.png)

### PT3: sai routing key khiến client hết thời gian chờ

![PT3: sai routing key khiến client hết thời gian chờ](anh/10-pt3-sai-routing-key.png)

### Publisher phát sự kiện với routing key

![Publisher phát sự kiện với routing key](anh/11-publisher-routing-key.png)

