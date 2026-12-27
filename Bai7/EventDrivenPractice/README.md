# BÁO CÁO THỰC HÀNH 7.2 – RABBITMQ EVENT-DRIVEN PUB/SUB (.NET 10)

- **Họ và tên:** Lãnh Thị Huệ
- **Mã sinh viên:** DTC245200103

---

## 1. Sơ đồ kiến trúc & đường đi dữ liệu

EventPublisher
   │  (BasicPublishAsync + routingKey, JSON, BasicProperties)
   ▼
Topic Exchange: demo.events (durable=true, autoDelete=false)
   │  (nhân bản message tới MỌI queue có binding khớp pattern)
   ├── Binding: order.*       ──► Queue: sub.order_star      ──► EventSubscriber (order.*)
   ├── Binding: user.*        ──► Queue: sub.user_star       ──► EventSubscriber (user.*)
   └── Binding: #             ──► Queue: sub.hash            ──► EventSubscriber (#)

- **Khác biệt so với bài 6.2 (Point-to-Point):** Producer không gửi thẳng tới một queue cố định mà gửi vào **topic exchange (`demo.events`)** kèm **routing key** (ví dụ `order.created`, `user.registered`). Exchange chịu trách nhiệm phân phối/nhân bản sự kiện theo binding pattern tới từng queue riêng.
- **Vai trò cổng:**
  - `5672`: giao thức AMQP dùng cho ứng dụng .NET kết nối gửi/nhận message.
  - `15672`: giao diện web RabbitMQ Management UI.

---

## 2. Bảng định tuyến & kiểm thử (TN1 – TN4)

| STT | Sự kiện / Routing key | `order.*` (`sub.order_star`) | `user.*` (`sub.user_star`) | `#` (`sub.hash`) | Số bản sao tạo ra |
|-----|------------------------|------------------------------|----------------------------|------------------|-------------------|
| 1 | `order.created` (`EVT-0003`) | Nhận | Không | Nhận | 2 |
| 2 | `order.paid` (`EVT-0004`) | Nhận | Không | Nhận | 2 |
| 3 | `order.paid` (`EVT-0005`) | Nhận | Không | Nhận | 2 |
| 4 | `order.shipped` (`EVT-0006`) | Nhận | Không | Nhận | 2 |
| 5 | `user.registered` (`EVT-0007`) | Không | Nhận | Nhận | 2 |
| 6 | `user.updated` (`EVT-0008`) | Không | Nhận | Nhận | 2 |

- **TN1 (Định tuyến order):** Khi phát `order.created`, chỉ `sub.order_star` và `sub.hash` nhận được; `sub.user_star` không khớp nên không nhận.
- **TN2 (Định tuyến user):** Khi phát `user.registered` / `user.updated`, chỉ `sub.user_star` và `sub.hash` nhận được; `sub.order_star` không nhận.
- **TN3 (Wildcard `*` và `#`):**
  - `*` khớp **đúng 1 từ** phân tách bởi dấu chấm (`.`). Ví dụ `order.*` khớp `order.created`, `order.paid`, không khớp `order.item.added`.
  - `order.#` khớp **0 hoặc nhiều từ** sau `order`.
  - `#` khớp **tất cả** mọi routing key (bắt được cả 5 sự kiện).
- **TN4 (Khởi động muộn & Idempotency `EventId`):**
  - Khi tắt subscriber `user.*`, queue `sub.user_star` (`durable=false, exclusive=true, autoDelete=true`) tự động bị xóa. Phát `user.registered` lúc này rồi bật lại subscriber thì sự kiện đó **không xuất hiện**.
  - Khi gửi 2 lần cùng `EventId=EVT-DUP-01` tới `order.created`, subscriber xử lý & ACK lần 1 (`[OK]`), và bỏ qua lần 2 (`[SKIP] Bo qua su kien trung lap EventId=EVT-DUP-01`) nhờ `ConcurrentDictionary<string, byte> processedIds`.
- **Kiểm thử phiên bản (`Version=2.0`):**
  - Gửi `EVT-V2-01` với `Version="2.0"` và trường dư `Priority="High"`: `System.Text.Json` tự bỏ qua trường dư và deserialize thành công các trường cũ. Việc thêm trường mới tương thích ngược an toàn hơn đổi tên hoặc xóa trường bắt buộc.

---

## 3. Hai chỉnh sửa nhỏ (Phần A – Phần 3)

1. **Sửa nội dung payload:**
   - File: `src/EventPublisher/Program.cs` (dòng 25)
   - Thay `"Don hang moi duoc tao"` → `"Don hang moi #1001 - Khach hang VIP"`.
   - Kết quả: Subscriber nhận đúng `[->] Nhan [order.created] EventId=EVT-0001 | v1.0 | Don hang moi #1001 - Khach hang VIP` (minh chứng: `08a_1_phan3_publisher_sua_payload.png`, `08a_2_phan3_subscriber_nhan_payload_moi.png`).
2. **Đổi pattern subscriber:**
   - Dừng subscriber `order.*` và chạy lại với lệnh: `dotnet run --project src/EventSubscriber -- "*.registered"`.
   - Kết quả: Khi phát `1` (`order.created`) và `4` (`user.registered`), subscriber chỉ nhận `user.registered` (minh chứng: `08b_phan3_doi_pattern_registered.png`).

---

## 4. Trả lời câu hỏi lý thuyết (Phần A – Phần 4 & Phần B – Bước 14)

### 4.1. Vì sao một event có thể tới nhiều subscriber? Vì sao mỗi subscriber cần queue riêng?
- Publisher gửi sự kiện vào **topic exchange** (`demo.events`), exchange duyệt tất cả binding hiện có và **nhân bản** message vào **mọi queue** khớp pattern.
- Mỗi subscriber cần **một queue riêng** để nhận bản sao độc lập (mô hình Pub/Sub). Nếu nhiều subscriber dùng chung 1 queue, chúng sẽ chia nhau message theo cơ chế cạnh tranh (Work Queue) chứ không phải subscriber nào cũng nhận đủ.

### 4.2. Điều gì xảy ra khi phát sự kiện lúc chưa có queue nào được bind?
- Với `mandatory: false`, exchange không có queue đích nên sẽ **âm thầm hủy (drop)** message đó; message không được lưu lại để chờ subscriber bật sau.

### 4.3. Phạm vi và giới hạn của cơ chế khử trùng lặp `EventId` (`ConcurrentDictionary`)
- **Phạm vi:** Chỉ có tác dụng **trong bộ nhớ RAM của 1 tiến trình subscriber duy nhất** khi nó đang chạy.
- **Giới hạn:**
  1. Khi khởi động lại subscriber, dictionary bị xóa sạch → nhận lại `EventId` cũ sẽ xử lý lại từ đầu.
  2. Không chia sẻ được giữa nhiều instance subscriber chạy song song.
  3. Chạy lâu ngày không dọn dẹp sẽ làm tăng dung lượng RAM.
- **Hướng khắc phục thực tế:** Lưu `EventId` vào cơ sở dữ liệu (SQL/NoSQL có unique constraint) hoặc **Redis** kèm TTL.

### 4.4. Chuyển từ subscriber thử nghiệm sang subscriber tin cậy (queue durable)
Cần đảm bảo đồng thời cả 3 yếu tố:
1. **Queue bền vững:** `durable: true`, `exclusive: false`, `autoDelete: false` (queue vẫn tồn tại trên broker khi subscriber tắt).
2. **Thông điệp bền vững:** `Persistent = true` (ghi message xuống đĩa).
3. **Binding đã tồn tại trước khi publisher phát sự kiện.**

---

## 5. Phân tích cầu nối từ RabbitMQ Subscriber tới SignalR (Phần B – Bước 13)

EventPublisher ──► RabbitMQ (demo.events) ──► Subscriber / Bridge (IHubContext<NotificationHub>) ──► SignalR Hub ──► Browser

**Các bước xử lý (giả mã) trong Bridge:**
Khi nhận message từ RabbitMQ:
  1. Deserialize JSON thành DemoEvent (lỗi JSON -> BasicNackAsync(requeue: false)).
  2. Kiểm tra Idempotency theo EventId (trùng -> log SKIP, BasicAckAsync và thoát).
  3. Xác định tên SignalR group theo ngữ cảnh (ví dụ: "orders" hoặc "user-{userId}").
  4. Gửi thông báo realtime qua Hub:
       await hubContext.Clients.Group(groupName).SendAsync("ReceiveEvent", evt);
  5. Nếu gửi thành công -> BasicAckAsync(deliveryTag, multiple: false).
     Nếu lỗi mạng/tạm thời -> log lỗi, BasicNackAsync(requeue: true) hoặc đẩy vào Dead Letter Queue.

---

## 6. Danh mục minh chứng đính kèm (`images/`)

- **01 – Kiểm tra .NET 10 và plugin RabbitMQ:**
  ![dotnet10 và plugin RabbitMQ](images/01_dotnet10_rabbitmq_plugin.png.png)
- **02 – Giao diện quản trị RabbitMQ Management UI:**
  ![RabbitMQ Management UI](images/02_rabbitmq_management_ui.png.png)
- **03a – Publisher phát JSON đủ 5 trường:**
  ![Publisher JSON 5 trường](images/03a_publisher_json_5_truong.png.png)
- **03b – Exchange `demo.events` (type `topic`):**
  ![Exchange demo.events](images/03b_exchange_demo_events_topic.png.png)
- **04a – Publisher phát đủ 5 sự kiện (1–5):**
  ![Publisher 5 sự kiện](images/04a_publisher_5_sukien.png.png)
- **04b – Subscriber `order.*` nhận 3 sự kiện:**
  ![Subscriber order.*](images/04b_subscriber_order_star.png.png)
- **04c – Subscriber `user.*` nhận 2 sự kiện:**
  ![Subscriber user.*](images/04c_subscriber_user_star.png.png)
- **04d – Subscriber `#` nhận cả 5 sự kiện:**
  ![Subscriber #](images/04d_subscriber_hash.png.png)
- **05 – Bindings của 3 subscriber trên Management UI:**
  ![Bindings Management UI](images/05_bindings_management_ui.png.png)
- **06 – Kiểm thử khử trùng lặp `EVT-DUP-01`:**
  ![TN4 Idempotency](images/06_tn4_idempotency_trung_eventid.png.png)
- **07a – Kiểm thử phiên bản `Version=2.0` (`EVT-V2-01`):**
  ![Phiên bản v2](images/07a_phien_ban_v2.png.png)
- **07b – Vòng đời queue `sub.user_star` tự xóa:**
  ![Vòng đời queue](images/07b_queue_lifecycle_sub_user_star_da_xoa.png.png)
- **08a (1) – Phần 3 – Sửa payload `order.created` (Publisher):**
  ![Publisher sửa payload](images/08a_1_phan3_publisher_sua_payload.png.png)
- **08a (2) – Phần 3 – Nhận payload mới `order.created` (Subscriber):**
  ![Subscriber nhận payload mới](images/08a_2_phan3_subscriber_nhan_payload_moi.png.png)
- **08b – Phần 3 – Đổi pattern subscriber sang `*.registered`:**
  ![Đổi pattern registered](i08b_phan3_doi_pattern_registered.png.png)

