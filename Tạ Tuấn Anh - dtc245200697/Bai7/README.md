# Bài 7 – Event-driven và pub/sub với RabbitMQ

Tạ Tuấn Anh – dtc245200697 – CNTT K23D

| Thư mục | Nội dung |
|---|---|
| `PubSubDemo/` | Publisher và subscriber tối giản: topic exchange, `*`, `#`, chống xử lý trùng |
| `EventDrivenNotificationSystem/` | EduSubmit 7.3: nộp bài, chấm, phát sự kiện, đẩy thông báo SignalR; thêm BT1 và BT3 |
| `anh/` | Ảnh chụp toàn màn hình của từng bước |

## Cách chạy

Cần .NET 10 và Docker. Mỗi lệnh `dotnet run` chạy ở một cửa sổ riêng.

```powershell
docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200697 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

PubSubDemo (chạy subscriber trước):

```powershell
cd PubSubDemo
dotnet run --project src/EventSubscriber -- "order.*"
dotnet run --project src/EventPublisher                      # 5 sự kiện
dotnet run --project src/EventPublisher -- order.created 3   # 1 key, 3 lần
dotnet run --project src/EventPublisher -- dup               # cùng EventId 2 lần
dotnet run --project src/EventPublisher -- v2                # sự kiện phiên bản 2.0
```

EduSubmit:

```powershell
cd EventDrivenNotificationSystem
dotnet run --project src/Submission.Api            # cổng 5200
dotnet run --project src/Notification.Api          # cổng 5300
dotnet run --project src/Grading.Worker
dotnet run --project src/Analytics.Worker          # BT1
dotnet run --project src/Submission.RealtimeClient
```

`requests.http` có 9 ca. Mã bài nộp bắt đầu từ 69701 mỗi khi bật lại Submission.Api.

## Kết quả PubSubDemo

![B1](anh/B1.png)

| Subscriber | Nhận (ảnh B2) |
|---|---|
| `order.*` | 3: order.created, order.paid, order.shipped |
| `user.*` | 2: user.registered, user.updated |
| `#` | cả 5 |

![B2](anh/B2.png)

Ba binding của exchange `demo.events`:

![B3](anh/B3.png)

| Bước | Kiểm tra | Kết quả | Ảnh |
|---|---|---|---|
| P1 | Build 3 project | 0 lỗi, 0 cảnh báo | [P1](anh/P1.png) |
| P2 | Hợp đồng sự kiện | Mã sự kiện có 4 số cuối MSSV: `EVT-0697-...` | [P2](anh/P2.png) |
| P3 | Khai báo exchange | `demo.events`, topic, durable | [P3](anh/P3.png), [exchanges](anh/P3-exchanges.png) |
| P3-4 | Khai báo lại thành fanout | 406 PRECONDITION_FAILED | [exchanges](anh/P3-exchanges.png) |
| P3-5 | Tắt broker | `BrokerUnreachableException`; bật lại thì phát được | [P3-5](anh/P3-5.png) |
| P4 | Phát khi chưa có hàng đợi | Phát 5 tin không lỗi, 0 hàng đợi, tin mất | [P4](anh/P4.png) |
| P5 | Hàng đợi và binding | `order.*` chờ 3 tin, `#` chờ 5 tin | [P5](anh/P5.png), [bindings](anh/P5-bindings.png) |
| P7 | `dup`, `v2` | Lần 2 bị bỏ qua; tin v2.0 vẫn đọc được | [P7](anh/P7.png) |
| P7-3 | Mở `order.*` thứ hai | 405 RESOURCE_LOCKED do hàng đợi exclusive | [P7](anh/P7.png) |

## Kết quả EduSubmit

Máy khách nộp bài 69701 lúc 17:30:30 và nhận điểm 8 qua SignalR lúc 17:30:32:

![B4](anh/B4.png)

Hai kết nối `Grading.Worker-dtc245200697` và `Notification.Api-dtc245200697`:

![B5](anh/B5.png)

Ca 5 của `requests.http` trong VS Code: bài 69701 đã `Graded`, 8 điểm:

![B6](anh/B6.png)

| Bước | Kết quả | Ảnh |
|---|---|---|
| E1, E2 | Tạo solution, hợp đồng chung và MSSV; build 0 lỗi | [E1](anh/E1.png), [E2](anh/E2.png) |
| E3 | POST trả 202, job nằm chờ trong `edusubmit.grading.jobs`; 404 và 400 đúng | [E3](anh/E3.png) |
| E4 | Worker bật sau vẫn lấy được job 69701, score=8 | [E4](anh/E4.png) |
| E5 | Worker phát sự kiện, exchange chưa có binding nên tin bị bỏ, không báo lỗi | [E5](anh/E5.png) |
| E6 | Hỏi ngay: 404; sau 3 giây: Graded, 8 điểm; Submission.Api vẫn Processing | [E6](anh/E6.png) |
| E7 | `negotiate` trả 200 | [E7](anh/E7.png) |
| E9 | 9 ca `requests.http` đúng mong đợi | [E9](anh/E9.png) |

Chạy lại toàn bộ ở bản cuối:

![CD1](anh/CD1.png)

## Phá thử

Cột dự đoán được ghi và commit trước khi chạy.

| Ca | Thao tác | Dự đoán | Kết quả | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | Chạy `order.*` và `order.#`, phát `order.created.v2` | `order.*` không nhận vì `*` chỉ thay một từ; `order.#` nhận | Đúng. EVT-0697-ff0410 đến `order.#` và `#`, không đến `order.*` | Key có 3 từ. `*` thay đúng một từ nên `order.*` chỉ khớp key 2 từ; `#` thay không, một hoặc nhiều từ | [PT1](anh/PT1.png) |
| PT2 | Tắt Notification.Api, nộp 2 bài, bật lại | Worker vẫn chấm bình thường; 2 sự kiện chờ trong hàng đợi bền, bật lại thì nhận đủ | Đúng. Ready = 2 khi tắt; bật lại nhận 69701 và 69702, Ready về 0 | Hàng đợi durable và không autoDelete nên còn đó khi dịch vụ tắt. Ở P4 chưa có hàng đợi nào nên tin mất | [PT2a](anh/PT2a.png), [PT2b](anh/PT2b.png) |
| PT3 | Worker phát sai routing key `submission.grade` | Worker không báo lỗi; máy khách không nhận được gì và hết giờ sau 15 giây | Đúng. Worker vẫn in "Da phat event", máy khách hết giờ, GET thông báo trả 404 | Không binding nào khớp nên exchange bỏ tin, và `mandatory: false` nên publisher không được báo. Vì vậy routing key phải lấy từ hằng số trong Contracts | [PT3](anh/PT3.png) |
| PT4 | Phát `dup` khi có và không có khối `TryAdd` | Có khối: lần 2 bị bỏ qua; không có khối: cùng một EventId bị xử lý 2 lần | Đúng. EVT-0697-2d6ff6 xử lý 1 lần; bỏ khối thì EVT-0697-71ee3d xử lý 2 lần | Broker không lọc trùng, subscriber phải tự nhớ EventId. Với `order.paid`, xử lý hai lần có thể là ghi nhận thanh toán hai lần | [PT4a](anh/PT4a.png), [PT4b](anh/PT4b.png) |

## Giải thích

### 1. Sự kiện khác yêu cầu thế nào? Vì sao worker không gọi Notification.Api bằng HTTP?

Yêu cầu là bảo một bên cụ thể làm việc và quan tâm việc đó có xong không, ví dụ job "hãy chấm bài 69701". Sự kiện là thông báo một việc đã xảy ra, ví dụ "bài 69701 đã chấm xong, 8 điểm"; bên phát không biết ai nhận.

Nếu worker gọi HTTP thì nó phải biết địa chỉ Notification.Api, và khi dịch vụ đó tắt thì worker bị lỗi theo. Ở PT2, Notification.Api tắt mà worker vẫn chấm xong 69701 và 69702. Khi thêm Analytics.Worker (BT1), em cũng không phải sửa dòng nào của Grading.Worker.

```mermaid
flowchart LR
    C[RealtimeClient] -- "1. POST, nhận 202, mã 69701" --> A[Submission.Api]
    A -- "2. job 69701" --> Q1[(edusubmit.grading.jobs)]
    Q1 --> W[Grading.Worker]
    W -- "3. submission.graded, 69701, score 8" --> X{{edusubmit.submission.events}}
    X --> Q2[(edusubmit.notifications.submission-graded)]
    Q2 --> N[Notification.Api]
    N -- "4. SignalR, nhóm submission:69701" --> C
    A -. "submission.received (BT1)" .-> X
    X -.-> Q3[(edusubmit.analytics.submission-events)]
    Q3 -.-> S[Analytics.Worker]
```

### 2. Vì sao mỗi subscriber có một hàng đợi riêng?

Trong một hàng đợi, mỗi tin chỉ giao cho một consumer. Bài 6 cần như vậy: hai worker chung một hàng đợi để chia nhau job. Bài 7 thì mọi bên quan tâm đều phải nhận đủ, nên exchange chép tin vào hàng đợi của từng bên.

Ở B2, EVT-0697-0ff4ad (`order.created`) đến cả cửa sổ `order.*` lẫn `#`. Nếu hai cửa sổ dùng chung hàng đợi thì chỉ một bên nhận được. Hàng đợi riêng còn cho mỗi bên lọc theo ý mình: ở PT1, `order.*` không nhận `order.created.v2` còn `order.#` thì nhận.

### 3. Vì sao worker phát sự kiện trước, ack sau?

Nếu ack trước rồi worker sập trước khi phát, job đã bị xóa mà không ai biết điểm. Phát trước, ack sau thì khi sập ở giữa, job được giao lại và chấm lại; cái giá là sự kiện có thể được phát hai lần.

Đó là at-least-once: tin đến ít nhất một lần, có thể hơn. Vì vậy subscriber phải chịu được tin trùng. Ở PT4a, EVT-0697-2d6ff6 đến lần hai thì bị bỏ qua nhờ `TryAdd`; ở PT4b không có khối này nên EVT-0697-71ee3d bị xử lý hai lần. Trong EduSubmit, Notification.Api lưu theo mã bài nộp nên sự kiện trùng chỉ ghi đè cùng kết quả, dù thông báo SignalR và dòng nhật ký BT3 vẫn có thể lặp.

`processedIds` đang nằm trong bộ nhớ, tắt subscriber là mất. Hệ thống thật cần lưu trong CSDL.

## Bài tập thêm

### BT1 – Analytics.Worker

Submission.Api phát thêm `submission.received`. Analytics.Worker có hàng đợi bền riêng, bind hai routing key và đếm. Grading.Worker và Notification.Api không phải sửa (xem `git status` trong ảnh).

![B7](anh/B7.png)

Số đếm nằm trong bộ nhớ nên bật lại worker thì đếm từ 0.

### BT3 – Nhật ký thông báo

Notification.Api ghi mỗi sự kiện thành một dòng trong `notifications.jsonl` (tệp này không commit). Bài 69701 và 69702 ghi được; với 69703 em trỏ đường dẫn vào thư mục `bin` nên ghi lỗi và tin bị nack với `requeue: false`.

![BT3](anh/BT3.png)

Không dùng `requeue: true` vì tin quay lại hàng đợi, được giao lại ngay và lỗi tiếp, lặp mãi. Đổi lại, với `requeue: false` tin bị bỏ hẳn; muốn giữ để xem lại thì cần dead-letter queue.
