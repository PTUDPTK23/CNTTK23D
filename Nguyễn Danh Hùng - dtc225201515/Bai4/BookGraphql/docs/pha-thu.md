# Bảng phá thử BookGraphql

Các dự đoán ở cột thứ hai được ghi trước khi chạy. Sau đó từng trường hợp được chạy và đối chiếu với kết quả thực tế.

| # | Tình huống phá thử | Dự đoán trước khi chạy | Kết quả sau khi chạy | Kết luận |
| --- | --- | --- | --- | --- |
| 1 | Hỏi field `isbn` không có trong schema | HTTP phản hồi lỗi và JSON có `errors`, không có dữ liệu sách | HTTP 400; GraphQL báo field `isbn` không tồn tại trên kiểu `Book` | Đúng |
| 2 | Gọi `bookById(id: 999)` | Trả `data.bookById = null`, máy chủ không sập | Kết quả là `{"data":{"bookById":null}}` | Đúng |
| 3 | Truyền chuỗi `"abc"` cho đối số `id: Int!` | GraphQL từ chối trước khi chạy resolver và trả `errors` | HTTP 400; GraphQL báo giá trị đối số không khớp kiểu `Int!` | Đúng |
| 4 | Tắt máy chủ rồi chạy `BookGraphql.Client` | Client báo lỗi kết nối, không thể có ba kết quả | Client bắt `HttpRequestException`, in `Không gọi được máy chủ GraphQL` và đặt exit code 1 | Đúng |
| 5 | Chỉ hỏi `title` thay vì mọi field của `Book` | Phản hồi chỉ chứa `title`, không tự gửi các field còn lại | JSON chỉ có các thuộc tính `title` đã được chọn | Đúng |

## Ý nghĩa

- GraphQL kiểm tra truy vấn theo schema trước khi gọi resolver.
- Không tìm thấy một bản ghi là dữ liệu `null`, khác với truy vấn sai schema.
- Client và server là hai tiến trình độc lập, giao tiếp bằng HTTP tại `/graphql`.
- Client quyết định chính xác các field cần nhận nên tránh dữ liệu dư thừa.

