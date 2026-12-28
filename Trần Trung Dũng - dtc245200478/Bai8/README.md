# Bài 8 · Vận hành hệ thống phân tán bằng Docker Compose

**Trần Trung Dũng · dtc245200478 · CNTT K23D**

Bài nộp gồm [OpsDemo](OpsDemo) và [EduSubmitCompose](EduSubmitCompose). Cả hai dùng .NET 10, Docker Compose và cùng mã sinh viên trong `StudentInfo.cs` và `.env`. Bốn số cuối `0478` cho mã khởi đầu `47801`. Hai hệ thống có bộ đếm riêng.

## Chạy thử

### OpsDemo

Chạy `dotnet build` tại `OpsDemo`. Mở hai cửa sổ tại thư mục đó, mỗi cửa sổ chạy một lệnh dưới đây.

```powershell
dotnet run --project src/BackendWorker
dotnet run --project src/WebApi
```

Gửi ca 4 trong [16 ca OpsDemo](OpsDemo/requests.http). Dừng cả hai tiến trình bằng Ctrl+C trước khi chuyển sang Compose.

```powershell
docker compose up -d --build --wait
docker compose ps
docker compose logs webapi backendworker
```

WebApi công bố cổng **5050** vì máy có tiến trình Server dùng 5000. BackendWorker dùng **5100**. Trong mạng Compose, WebApi gọi `http://backendworker:8080`. Có thể kiểm tra nguồn cấu hình bằng ca 3, trong đó đối số dòng lệnh ghi đè biến môi trường `DEMO_RunMode`, tiếp đến là cấu hình JSON.

Chạy các ca theo thứ tự trên phiên mới. Ca 11 xóa lỗi kéo dài trước PT1. Kiểm tra `docker compose stop backendworker` rồi gửi lại ca 1 và 2. Khi thử trên máy, `/health` trả **200 Healthy** còn `/health/ready` trả **503 Unhealthy**. Dùng `docker compose down` khi kết thúc.

### EduSubmitCompose

Chạy trong `EduSubmitCompose`. Lệnh build có profile để đóng gói luôn máy khách, còn lệnh up mặc định chỉ khởi động bốn dịch vụ chính.

```powershell
dotnet build EventDrivenNotificationSystem.slnx
docker compose --profile client build
docker compose up -d --wait
docker compose ps -a
docker compose run --rm realtime-client
```

| Dịch vụ | Cổng máy thật | Vai trò |
|---|---|---|
| submission-api | 5200 | Nhận bài và đưa job vào `edusubmit.grading.jobs` |
| grading-worker | Không công bố | Chấm sau khoảng 2 giây, phát `submission.graded` rồi xác nhận job |
| notification-api | 5300 | Lưu kết quả và đẩy qua SignalR đến nhóm của mã bài |
| rabbitmq | 15672 và 5673 | [Quản trị](http://localhost:15672) và AMQP. Trên máy, 5672 đã có một broker khác sử dụng. |
| realtime-client | Không công bố | Kết nối SignalR, nộp bài, theo dõi mã nhận được tối đa 15 giây |

Các cổng chỉ lắng nghe trên máy cục bộ. Trong mạng Compose, AMQP vẫn dùng `rabbitmq:5672`. Có thể đổi cổng host bằng biến `AMQP_PORT`. Healthcheck của broker dùng `check_port_connectivity` trước khi các ứng dụng phụ thuộc bắt đầu.

Trong [10 ca EduSubmit](EduSubmitCompose/requests.http), ca 5 và 6 tra bài `47801` của lần chạy client đầu tiên. Để tra bài của ca 4, thay mã trên URL bằng `submissionId` vừa nhận và đợi worker chấm. Ca 9 dành cho PT3. Ca 8 thiếu dữ liệu trả lời và ca 10 sai cú pháp JSON đều trả 400. Ca 7 tra mã không tồn tại trả 404.

## Sáu bước chạy trên máy

| Bước | Kết quả quan sát | Ảnh |
|---|---|---|
| B1 | PID WebApi 1116, BackendWorker 18864. Ca 4 trả 200 sau 410 ms. | [Hai tiến trình](anh/B1.png) |
| B2 | Hai container healthy. Ca 3 đọc `docker-compose` và địa chỉ backend theo tên dịch vụ. | [Cấu hình](anh/B2.png) |
| B3 | Sau hai lỗi 503, WebApi đợi 761 và 1.411 ms. Ca 6 thành công sau 2.421 ms. | [Log retry](anh/B3.png) |
| B4 | Bốn container Up, ba healthy. Worker không chạy HTTP nên không có HTTP healthcheck. | [Container và cổng](anh/B4.png) |
| B5 | Bài 47801 nhận 202 lúc 09:28:21 UTC và điểm 8 qua SignalR lúc 09:28:24 UTC. Broker có hai kết nối lâu dài. | [Client và Connections](anh/B5.png) |
| B6 | Với 47801, Notification.Api trả 200 Graded và `studentId=dtc245200478`. Submission.Api vẫn lưu Processing vì chỉ ghi nhận tiếp nhận. | [Đối chiếu hai API](anh/B6.png) |

Ca 8 của OpsDemo mô phỏng chậm 3 giây. Mỗi lần gọi chỉ được chờ 2 giây, nên WebApi thử lại và trả 200 sau 2.937 ms. Ca 10 gặp lỗi liên tiếp, trả 503 sau 4.421 ms. Giới hạn là 3 lần thử lại ngoài lần đầu và 15 giây cho cả chuỗi. Độ trễ thay đổi giữa các lần chạy do jitter.

## Bốn ca phá thử

Dự đoán được ghi trong commit đầu `d329dbc`. Các ảnh phía dưới ghi kết quả trên máy, đồng hồ của trang kiểm thử là giờ Việt Nam và log container dùng UTC.

| Ca và thao tác | Dự đoán | Kết quả thấy | Ảnh | Giải thích |
|---|---|---|---|---|
| PT1 · Bật `lose-reply` một lần trước mỗi POST, lần đầu bỏ khóa và lần sau thêm khóa | Job đầu sinh hai task, job sau sinh một | 47801 tạo #1 và #2. 47802 chỉ tạo #3, lần sau báo TRUNG KHOA. Ca 16 đếm 3 task. | ![PT1a](anh/PT1a.png) ![PT1b](anh/PT1b.png) | Bỏ sót khi gửi phản hồi khiến WebApi thử lại POST. Khóa cũ trả về kết quả cũ, bảo đảm lũy đẳng trong phiên chạy. |
| PT2 · Dừng worker, chạy client với `--no-deps` rồi gửi ca 4 hai lần | API nhận cả ba bài. Các job chờ và được chấm lần lượt sau khi bật lại | Client chờ hết 15 giây. Ready 3, Consumers 0. Bật lại, 47803, 47804, 47805 nhận 8, 6, 6 điểm lúc 09:29:12, 14, 16 UTC. Ready và Unacked về 0. | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) | Đây là lỗi một phần. Hàng đợi durable giữ job trong khi worker dừng. Một consumer với prefetch 1 xử lý theo thứ tự quan sát được. |
| PT3 · Dừng broker, chạy ca 9 và 1, khởi động lại và nộp bài mới | POST 500 nhưng health 200. Consumer kết nối lại và bài mới có điểm | POST trả 500, health 200. Sau khi hai consumer kết nối lại, bài 47807 được 8 điểm. | ![PT3a](anh/PT3a.png) ![PT3b](anh/PT3b.png) | RabbitMQ là phụ thuộc chung. `/health` nông chỉ kiểm tra tiến trình. Thư viện tự khôi phục kết nối đã thiết lập. Bài nộp lỗi không tự vào queue. |
| PT4 · Đổi host của worker sang `localhost` trong tệp ghép riêng | Worker thoát. Hai API và broker vẫn chạy | Grading-worker Exited (139), lỗi Connection refused tại `127.0.0.1:5672`. Ba dịch vụ chính còn lại healthy. Analytics đã được dừng riêng trước PT4. | ![PT4](anh/PT4.png) | Lần kết nối đầu trỏ về chính worker, không tới tên service `rabbitmq`. Cấu hình mặc định chưa bật thử lại kết nối ban đầu. |

### Lệnh tái hiện PT2 đến PT4

```powershell
docker compose stop grading-worker
docker compose run --rm --no-deps realtime-client
# Gửi ca 4 thêm hai lần, kiểm tra Queues
docker compose start grading-worker
docker compose logs grading-worker

docker compose stop rabbitmq
# Gửi ca 9 rồi ca 1
docker compose start rabbitmq
# Đợi hai hàng đợi chấm và thông báo có consumer
docker compose run --rm --no-deps realtime-client

docker compose -f compose.yaml -f compose.pt4.yaml up -d --no-deps grading-worker
docker compose ps -a
docker compose logs grading-worker
docker compose up -d --no-deps grading-worker
```

## Ba câu giải thích

### 1. Image khác container thế nào?

Image đóng gói ứng dụng, runtime và lệnh khởi động. Container là một phiên chạy từ image, có trạng thái, mạng và lớp ghi riêng. Trên máy có năm image do EduSubmit build, nhưng khi chạy mặc định chỉ có ba container .NET và một container RabbitMQ dùng image có sẵn. Máy khách và Analytics chỉ chạy khi được gọi. Dưới đây là đầu ra trên máy trước khi thử lỗi.

```text
docker images --filter "reference=edusubmit-dtc245200478-*" --format "table {{.Repository}}\t{{.Tag}}\t{{.ID}}\t{{.Size}}"
REPOSITORY                                TAG       IMAGE ID       SIZE
edusubmit-dtc245200478-notification-api   latest    3a207007c3fe   342MB
edusubmit-dtc245200478-submission-api     latest    e43cbb726f62   342MB
edusubmit-dtc245200478-grading-worker     latest    f3a137da769a   302MB
edusubmit-dtc245200478-realtime-client    latest    c58c09464db5   303MB
edusubmit-dtc245200478-analytics-worker   latest    c6c68dbbbdb4   302MB

docker compose ps --format "table {{.Name}}\t{{.Status}}\t{{.Ports}}"
NAME                                        STATUS                   PORTS
edusubmit-dtc245200478-grading-worker-1     Up 7 seconds
edusubmit-dtc245200478-notification-api-1   Up 8 seconds (healthy)   127.0.0.1:5300->8080/tcp
edusubmit-dtc245200478-rabbitmq-1           Up 2 minutes (healthy)   127.0.0.1:15672->15672/tcp, 127.0.0.1:5673->5672/tcp
edusubmit-dtc245200478-submission-api-1     Up 8 seconds (healthy)   127.0.0.1:5200->8080/tcp
```

### 2. Vì sao dùng RabbitMq__HostName=rabbitmq?

Mỗi container có không gian mạng riêng. `localhost` của grading-worker trỏ về chính worker, nơi không có dịch vụ AMQP. [Ảnh PT4](anh/PT4.png) cho thấy lỗi kết nối và trạng thái Exited. DNS của Compose phân giải `rabbitmq` thành địa chỉ nội bộ của container broker. Dấu `__` ánh xạ về khóa `RabbitMq:HostName` trong .NET. Cổng 5673 chỉ dành cho máy thật, các container vẫn kết nối tới 5672.

### 3. Vì sao một job thành hai task?

Đây là lỗi bỏ sót khi gửi phản hồi. Backend đã lưu task, sau đó mô phỏng mất phản hồi thành công bằng HTTP 500. Khi WebApi thử lại POST, backend không có khóa để nhận ra hai lần gửi của job 47801 nên tạo #1 và #2. Với job 47802, hai lần gửi dùng cùng `Idempotency-Key: dtc245200478-bai-01`. Backend tra khóa và trả lại #3. Tổng cộng hai job tạo ba task. Bảng khóa và dữ liệu của API chỉ ở RAM. Muốn giữ tính lũy đẳng qua nhiều bản sao hoặc sau khi khởi động lại, cần lưu khóa và kết quả trong kho chung có ràng buộc duy nhất.

## Bài nâng cao

### BT3 · Khi RabbitMQ chưa sẵn sàng

Bật bằng `docker compose -f compose.yaml -f compose.bt3.yaml up -d --wait`. Tệp ghép bật `restart: on-failure` cùng logic trong [Grading.Worker](EduSubmitCompose/src/Grading.Worker/Program.cs) và [Submission.Api](EduSubmitCompose/src/Submission.Api/Program.cs). Dùng Compose mặc định cho PT3 và PT4 để quan sát hành vi ban đầu.

Sau khi đổi cấu hình, API được tạo lại và bộ đếm bắt đầu lại. Với broker dừng, bài 47801 trả 503, GET trả Failed và `retryAfterSeconds` bằng 5. Khi khởi động worker trước broker, các lần chờ là 1,1 / 2,4 / 4,2 / 8,1 / 8,5 giây. Lần thứ 6 kết nối thành công, bài mới 47802 nhận 8 điểm.

HTTP 503 cho máy khách biết dịch vụ đang tạm thời không sẵn sàng. HTTP 500 không phân biệt tình huống này với lỗi xử lý khác. Header `Retry-After` giúp máy khách giãn lần gọi tiếp theo, tránh dồn yêu cầu lên broker vừa phục hồi. API chỉ chuyển sang Failed khi chưa kết nối được broker. Với lỗi mơ hồ sau khi gửi, cần khóa lũy đẳng trước khi tự động gửi lại POST như PT1.

[Ảnh phản hồi 503](anh/BT3a.png) · [Ảnh kết nối lại](anh/BT3b.png)

### BT4 · Thêm dịch vụ thống kê

Bật bằng `docker compose --profile analytics up -d --build`. [Analytics.Worker](EduSubmitCompose/src/Analytics.Worker/Program.cs) nhận `submission.graded` qua queue `edusubmit.analytics.submission-graded`. Hàng đợi thông báo được gắn riêng vào cùng exchange, nên SignalR và thống kê đều nhận sự kiện. Worker thống kê bỏ qua MessageId đã đếm trong cùng phiên.

Trong lần chạy BT4 trước khi bật BT3, bài 47808 đạt 8 điểm và 47809 đạt 6 điểm. Tổng 14 chia 2 được **7,00**. [Ảnh log và hai binding](anh/BT4.png).

## Tái hiện ảnh

Các ảnh trong [anh](anh) là ảnh chụp bảng kiểm thử do [kiem-thu.cjs](kiem-thu.cjs) chạy trên máy, thay cho bố cục cửa sổ VS Code và PowerShell trong slide. Công cụ khởi chạy các lệnh, đọc yêu cầu từ hai tệp HTTP, hiển thị trực tiếp đầu ra và chụp toàn trang bằng Chrome. B5 và PT2a hiển thị thêm trang quản trị RabbitMQ. Chân trang ghi thư mục và commit tại lúc chạy.

Có thể chạy các ca bằng tay theo hướng dẫn trên. Để tự động chụp lại, cần Windows, PowerShell 7, Node.js, Chrome và gói Playwright. Lệnh dưới đây **ghi lại ảnh** và tạm dừng một số dịch vụ của Bài 8 trong lúc thử lỗi. Bắt đầu với phiên mới để bộ đếm khớp, không chạy đồng thời hai bộ kiểm thử trên cùng cổng.

```powershell
# Tại Bai8, cài Playwright vào thư mục tạm nếu chưa có
npm install --prefix "$env:TEMP/bai8-tools" playwright
$env:NODE_PATH = "$env:TEMP/bai8-tools/node_modules"

Push-Location OpsDemo
dotnet build
docker compose build
Pop-Location
node kiem-thu.cjs ops

Push-Location EduSubmitCompose
docker compose --profile client --profile analytics build
docker compose up -d --wait
Pop-Location
node kiem-thu.cjs edu
node kiem-thu.cjs bt4
node kiem-thu.cjs bt3

# Dừng bộ dịch vụ, giữ volume broker
Push-Location EduSubmitCompose
docker compose --profile analytics --profile client down
Pop-Location
```
