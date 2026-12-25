# Bài 7 · Event-driven và Pub/Sub với RabbitMQ

Trần Trung Dũng · dtc245200478 · CNTT K23D

## Chuẩn bị

Dùng .NET 10 và Docker Desktop. Từ PowerShell, khởi động RabbitMQ rồi mở [trang quản trị](http://localhost:15672) bằng tài khoản guest / guest.

```powershell
docker run -d --name edusubmit-rabbitmq --hostname rmq-dtc245200478 --rm -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
```

Các hàng đợi bền chỉ giữ được dữ liệu khi còn container này. Chạy `docker stop edusubmit-rabbitmq` sau buổi thực hành sẽ xóa container do tùy chọn `--rm`.

## Dự đoán trước khi phá thử

| Ca | Thao tác | Dự đoán |
|---|---|---|
| PT1 | Phát `order.created.v2` | `order.*` không nhận. `order.#` và `#` nhận cùng mã sự kiện. |
| PT2 | Dừng Notification.Api sau khi đã bind, nộp hai bài rồi bật lại | Worker chấm cả hai. Hàng đợi thông báo có Ready 2, Consumers 0 rồi chuyển về Ready 0 khi dịch vụ đọc lại. |
| PT3 | Worker phát nhầm `submission.grade` | Worker vẫn báo đã phát. Máy khách không nhận được điểm trong 15 giây. |
| PT4 | Phát hai tin có cùng EventId, so sánh khi bật và tắt TryAdd | Khi bật chỉ xử lý một lần và ack cả hai. Khi tắt sẽ xử lý hai lần. |

## Kết quả phá thử

| Ca | Quan sát trên máy | Giải thích | Ảnh |
|---|---|---|---|
| PT1 | Lúc 09:20:39, `EVT-0478-580a8e` xuất hiện ở `order.#` và `#`. Cửa sổ `order.*` chỉ hiện dòng đang nghe. | Sau `order` còn hai từ `created` và `v2`. Dấu `*` khớp đúng một từ, còn `#` khớp từ 0 đến nhiều từ. | ![PT1](anh/PT1.png) |
| PT2 | Worker chấm 47802 lúc 09:23:15 và 47803 lúc 09:23:17. Hàng đợi có Ready 2, Consumers 0. Lúc 09:23:31 dịch vụ nhận đủ hai kết quả 8 điểm. Ready về 0, Consumers lên 1. | Hàng đợi thông báo đã bind trước khi dịch vụ dừng, không độc quyền và không tự xóa. RabbitMQ giữ bản sao khi mất consumer. Nếu chưa bind lần nào, exchange sẽ bỏ sự kiện như ở bước P4. | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | Worker phát `submission.grade` và ack 47801 lúc 09:24:03. Máy khách đợi từ 09:24:01 đến 09:24:16 rồi hết giờ. API thông báo trả 404. | Binding yêu cầu đúng `submission.graded`. Với `mandatory: false`, broker vẫn xác nhận đã nhận bản tin dù không có hàng đợi khớp. Không có thông báo để đẩy qua SignalR. | ![PT3](anh/PT3.png) |
| PT4 | Bật TryAdd, `EVT-0478-0f6a73` được xử lý một lần, lần sau in “Bo qua trung lap”. Tạm comment khối kiểm tra rồi chạy lại, `EVT-0478-601fe5` được xử lý hai lần. | Hai lần chạy dùng hai mã khác nhau. Trong mỗi lần chạy, hai bản phát dùng chung một mã. Thiếu kiểm tra có thể khiến một giao dịch được cộng tiền hai lần. | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

Đã khôi phục `submission.graded` ở worker và khối `TryAdd` ở subscriber sau khi thử.
