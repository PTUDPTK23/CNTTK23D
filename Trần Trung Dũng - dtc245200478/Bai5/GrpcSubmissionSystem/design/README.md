# BT4 - NotificationService

`notification.proto` mô tả hợp đồng thông báo nội bộ, chưa cài dịch vụ trong solution.

- `SendNotification` là unary: bên gửi cần một xác nhận có `notification_id` và biết yêu cầu đã được nhận hay chưa.
- `WatchNotifications` là server streaming: mỗi máy khách mở một luồng theo dõi một lần rồi nhận nhiều thông báo mới.
- `NotificationKind` có giá trị 0 `UNSPECIFIED` để tương thích với client proto3 cũ chưa gửi trường `kind`.

Số thứ tự trường là định danh nhị phân của Protobuf; khi hợp đồng đã được dùng thì chỉ thêm trường với số mới, không tái sử dụng số cũ.
