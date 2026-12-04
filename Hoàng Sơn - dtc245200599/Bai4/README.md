# Bài 4 – REST và GraphQL

**Hoàng Sơn – dtc245200599**

- [BookGraphql](BookGraphql/README.md) có ví dụ sách, Console Client và bảng phá thử.
- [EduSubmit GraphQL](GraphqlSubmissionSystem/README.md) có hướng dẫn chạy, tám bước thực hành, thiết kế, kết quả và bài tập cuối chương.

## Ba câu hỏi đầu giờ

1. **Một API có phục vụ được hai màn hình cần các tập trường khác nhau không?** Có. Cả hai gửi tới `POST /graphql`, mỗi bên liệt kê trường cần lấy trong truy vấn.
2. **Màn hình chi tiết lượt nộp cần bao nhiêu lượt đi–về?** Trong ví dụ của bài giảng, REST dùng bốn điểm cuối cho bài tập, sinh viên, lượt nộp và kết quả. Một truy vấn GraphQL lồng có thể lấy đủ thông tin trong một lượt nếu lược đồ hỗ trợ các quan hệ đó.
3. **Khi nào nên thêm GraphQL?** Khi các màn hình cần những tổ hợp dữ liệu khác nhau hoặc cần đọc nhiều quan hệ. EduSubmit giữ REST cho các thao tác cốt lõi và dùng GraphQL cho các màn hình đọc tổng hợp. SignalR phục vụ thông báo trạng thái.
