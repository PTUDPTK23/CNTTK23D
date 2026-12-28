# Bài 8 – Vận hành với Docker Compose

Tạ Tuấn Anh – dtc245200697 – CNTT K23D

| Thư mục | Nội dung |
|---|---|
| `OpsDemo/` | WebApi gọi BackendWorker: cấu hình phân lớp, health check, retry, Idempotency-Key, dừng êm |
| `EduSubmitCompose/` | EduSubmit của Bài 7 chạy bằng Docker Compose; thêm BT4 (Analytics.Worker) |
| `anh/` | Ảnh chụp toàn màn hình của từng bước |

## Cách chạy

Cần Docker Desktop. MSSV nằm trong tệp `.env`, dùng để đặt tên container.

OpsDemo (WebApi cổng 5000, BackendWorker cổng 5100):

```powershell
cd OpsDemo
docker compose up -d --build
docker compose ps
docker compose down
```

EduSubmit (Submission.Api cổng 5200, Notification.Api cổng 5300, trang quản trị RabbitMQ cổng 15672):

```powershell
cd EduSubmitCompose
docker compose --profile client build
docker compose up -d
docker compose run --rm realtime-client
docker compose down
```

`requests.http` có 18 ca cho OpsDemo và 9 ca cho EduSubmit, mỗi ca ghi sẵn kết quả mong đợi. Trong ảnh, `Send-Ca 4` là lệnh tắt gửi ca số 4 của tệp này từ terminal.

## Kết quả OpsDemo

Hai tiến trình chạy bằng `dotnet run`, ca 4 trả 200:

![B1](anh/B1.png)

Hai container `opsdemo-dtc245200697-...` đều healthy, ca 3 trả `runMode` là `docker-compose`:

![B2](anh/B2.png)

Backend lỗi 503 hai lần, WebApi thử lại sau 872 ms và 1351 ms rồi vẫn trả 200, mất 2237 ms:

![B3](anh/B3.png)

| Bước | Kết quả | Ảnh |
|---|---|---|
| O1 | Tạo solution, MSSV dùng chung | [O1](anh/O1.png) |
| O3 | Tắt Backend: ca 4 trả 503 | [O3](anh/O3.png) |
| O4 | `appsettings.json` < biến môi trường `DEMO_RunMode` < dòng lệnh | [O4](anh/O4.png) |
| O5 | Tắt Backend: `/health` vẫn 200, `/health/ready` trả 503 | [O5](anh/O5.png) |
| O6 | Chưa có retry: người dùng nhận 503, 503 rồi mới 200 | [O6](anh/O6.png) |
| O7 | Build hai image, mỗi image khoảng 342 MB, trong khi SDK là 1,3 GB | [O7](anh/O7.png) |
| O8 | Tắt Backend trong compose: ca 2 trả 503, webapi vẫn healthy | [O8](anh/O8.png) |
| O9 | Backend chậm 3 giây: 200 sau 3377 ms. Lỗi 10 lần: thử đủ 4 lần rồi trả 503 | [O9](anh/O9.png) |
| O10 | Ca 18 trả 201, jobId 69701; ca 17 trả 400 | [O10](anh/O10.png) |
| O11 | `stop`: Exited (0), kịp xử lý nốt 1 task; `kill`: Exited (137) | [O11](anh/O11.png) |

## Kết quả EduSubmit

Bốn container, ba cái healthy (worker không có cổng HTTP nên chỉ hiện Up):

![B4](anh/B4.png)

Máy khách chạy trong container, nộp bài 69701 và nhận điểm 8 sau 2 giây:

![B5](anh/B5.png)

Ca 5 trong VS Code, bài 69702 đã `Graded`:

![B6](anh/B6.png)

| Bước | Kết quả | Ảnh |
|---|---|---|
| E1, E2 | Chép code Bài 7, thêm `/health` cho hai API; build 0 lỗi | [E1](anh/E1.png), [E2](anh/E2.png) |
| E3, E4 | 4 Dockerfile và `compose.yaml` | [E3](anh/E3.png), [E4](anh/E4.png) |
| E7 | Ca 1 đến ca 8 đúng mong đợi | [E7](anh/E7.png) |

Bản cuối, chạy cả hai hệ thống cùng lúc:

![CD1](anh/CD1.png)

## Phá thử

Cột dự đoán được ghi và commit trước khi chạy ([ảnh](anh/PT-du-doan.png)).

| Ca | Thao tác | Dự đoán | Kết quả | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1a | Backend làm xong nhưng mất phản hồi; POST không có khóa | WebApi tưởng lỗi nên gửi lại, Backend tạo 2 task cho cùng một job | Đúng. Job 69703 có task 1 và task 2; người dùng chỉ thấy một phản hồi 201 | WebApi nhận 500 nên thử lại sau 1033 ms. Nó không biết Backend đã làm xong lần đầu, còn Backend coi lần gửi lại là yêu cầu mới | [PT1a](anh/PT1a.png) |
| PT1b | Như trên, POST có `Idempotency-Key` | WebApi vẫn gửi lại nhưng Backend nhận ra khóa cũ, chỉ có 1 task | Đúng. Job 69704 chỉ có task 3, phản hồi 200 với `replay: true` | WebApi vẫn thử lại sau 1086 ms, nhưng Backend đã nhớ khóa `dtc245200697-bai-01` nên trả lại kết quả cũ | [PT1b](anh/PT1b.png) |
| PT2 | Dừng Grading.Worker, nộp 3 bài, bật lại | Vẫn nộp được (202), máy khách hết giờ; 3 job chờ trong hàng đợi, bật lại thì chấm đủ theo thứ tự | Đúng. Ready = 3, Consumers = 0; bật lại chấm 69711, 69712, 69713 lúc 14:33:16, :18, :20 | Đây là lỗi một phần: nộp bài vẫn chạy, chỉ việc chấm bị trễ. Job nằm trong hàng đợi bền của RabbitMQ nên không mất | [PT2a](anh/PT2a.png), [PT2b](anh/PT2b.png) |
| PT3 | Dừng RabbitMQ, nộp bài, bật lại | Nộp bài lỗi 500, `/health` vẫn 200; bật lại thì các dịch vụ tự kết nối, còn bài nộp lúc tắt không được chấm | Đúng. Ca 9 trả 500 sau 4 giây. Bật lại, bài mới 69707 được 8 điểm; bài 69706 kẹt ở Processing, đọc điểm trả 404 | RabbitMQ là phụ thuộc chung nên nó tắt là không nộp được. `/health` chỉ hỏi tiến trình còn sống, không hỏi RabbitMQ. Bài 69706 đã lưu trạng thái trước khi gửi job, mà job thì chưa vào hàng đợi | [PT3a](anh/PT3a.png), [PT3b](anh/PT3b.png) |
| PT4 | Đặt `RabbitMq__HostName: localhost` cho worker | Worker không kết nối được và thoát, các container khác vẫn chạy | Đúng. Worker Exited (139), log ghi `Connection failed, host 127.0.0.1:5672`; ba container kia vẫn Up | `localhost` trong container là chính container đó, ở đấy không có RabbitMQ | [PT4](anh/PT4.png), [sửa lại](anh/PT4-sua-lai.png) |

PT2 em chạy lại vài lượt để trang quản trị hiện cột Consumers và cập nhật đủ số Ready, nên mã bài không liền với PT3.

## Giải thích

### 1. Image khác container thế nào?

Image là bản đóng gói chỉ đọc gồm chương trình và runtime. Container là một tiến trình đang chạy được tạo từ image, có tên máy, mạng và trạng thái riêng. Từ một image tạo được nhiều container; xóa container thì image vẫn còn.

`docker images` (các image của bài):

```text
REPOSITORY                           TAG            IMAGE ID       SIZE
edusubmit/analytics-worker           bai8           6a4216e552a9   302MB
edusubmit/realtime-client            bai8           96f0f3cd27c9   303MB
edusubmit/notification-api           bai8           d4e3b8cceacf   342MB
edusubmit/submission-api             bai8           27523bcf0eae   342MB
edusubmit/grading-worker             bai8           10c582be8de9   302MB
opsdemo-dtc245200697-webapi          latest         a53399aeb621   343MB
opsdemo-dtc245200697-backendworker   latest         24ade2ac2300   342MB
rabbitmq                             3-management   e582c0bc7766   392MB
```

`docker compose ps` (bỏ bớt cột):

```text
NAME                                        IMAGE                             STATUS
edusubmit-dtc245200697-analytics-worker-1   edusubmit/analytics-worker:bai8   Up 11 seconds
edusubmit-dtc245200697-grading-worker-1     edusubmit/grading-worker:bai8     Up 37 seconds
edusubmit-dtc245200697-notification-api-1   edusubmit/notification-api:bai8   Up 6 minutes (healthy)
edusubmit-dtc245200697-rabbitmq-1           rabbitmq:3-management             Up 3 minutes (healthy)
edusubmit-dtc245200697-submission-api-1     edusubmit/submission-api:bai8     Up 6 minutes (healthy)
```

`realtime-client` và hai image OpsDemo có ở bảng trên nhưng không có ở bảng dưới: image vẫn còn, chỉ là lúc đó không có container nào chạy từ chúng.

### 2. Vì sao `RabbitMq__HostName` là `rabbitmq` chứ không phải `localhost`?

Mỗi container có mạng riêng, `localhost` là chính nó. Compose đặt các container vào một mạng chung và cho gọi nhau bằng tên service, nên `rabbitmq` trỏ tới container RabbitMQ.

Ở PT4 em đổi thành `localhost`, worker tìm RabbitMQ ở 127.0.0.1:5672 trong chính nó, bị từ chối kết nối và thoát. Bài 7 dùng `localhost` được vì worker chạy thẳng trên máy thật, nơi cổng 5672 của RabbitMQ được mở ra. Code không phải sửa: chỉ đổi biến môi trường, `RabbitMq__HostName` chính là khóa `RabbitMq:HostName`.

```mermaid
flowchart LR
    M[Máy thật] -- ":5200" --> A[submission-api:8080]
    M -- ":5300" --> N[notification-api:8080]
    subgraph mạng của compose
        A -- job --> R[(rabbitmq:5672)]
        R -- job --> W[grading-worker]
        W -- sự kiện --> R
        R -- sự kiện --> N
        R -- sự kiện --> S[analytics-worker]
    end
```

### 3. Ở PT1, một job có hai task là dạng lỗi gì?

Là lỗi bỏ sót khi gửi: Backend đã xử lý xong nhưng phản hồi không tới WebApi (bài giả lập bằng cách trả 500 sau khi đã tạo task). Phía WebApi không phân biệt được "chưa làm" với "làm rồi nhưng mất phản hồi", nên nó thử lại.

Với GET thì thử lại vô hại. Với POST không có khóa, job 69703 bị tạo thành 2 task (số 1 và số 2). Nếu đó là thanh toán thì khách bị trừ tiền hai lần.

Khi có `Idempotency-Key`, job 69704 chỉ có 1 task (số 3) dù cũng bị gửi hai lần. Thao tác như vậy là lũy đẳng: làm nhiều lần vẫn cho kết quả như một lần. Bảng khóa đang nằm trong bộ nhớ của Backend nên khởi động lại là mất; hệ thống thật cần lưu trong CSDL.

## Bài tập thêm

### BT4 – Analytics.Worker trong compose

Em thêm `docker/Analytics.Worker.Dockerfile` và một khối service trong `compose.yaml`, không sửa dịch vụ nào có sẵn ([git status](anh/BT4.png)). Bài 69715 được đếm cả lúc nhận và lúc chấm xong; exchange có thêm hàng đợi `edusubmit.analytics.submission-events`.

![B7](anh/B7.png)

Service này có `restart: on-failure`: nếu thoát vì lỗi thì Docker tự bật lại.
