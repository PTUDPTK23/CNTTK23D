# BookGraphql

Ứng dụng gồm máy chủ ASP.NET Core tại `/graphql` và máy khách Console gửi truy vấn bằng HttpClient. Dữ liệu gồm 5 cuốn sách lưu trong bộ nhớ.

## Chạy chương trình

Tại thư mục BookGraphql, mở hai terminal.

Terminal 1:

dotnet run --project src/BookGraphql.Api --no-launch-profile -- --urls http://localhost:5200

Terminal 2:

dotnet run --project src/BookGraphql.Client -- http://localhost:5200

## Kết quả chạy

Client gửi ba truy vấn tới cùng địa chỉ `/graphql`:
1. Chỉ lấy `id`, `title`.
2. Lấy `id`, `title`, `author`, `year`, `genre`.
3. Hỏi trường `price` và nhận lỗi 400.

![Kết quả ba truy vấn](images/bookgraphql-client.png)

## Phá thử

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| Hỏi trường `price` | 400 | 400, trường `price` không hỗ trợ | `price` không nằm trong danh sách trường được phép. |
| Gửi truy vấn rỗng | 400 | 400, truy vấn không được rỗng | API kiểm tra chuỗi rỗng trước khi xử lý. |
| Hỏi trường `Title` | 400 | 400, trường `Title` không hỗ trợ | Tên trường phân biệt chữ hoa và chữ thường. |
| GET `/graphql` | 405 | 405 Method Not Allowed | Đường dẫn này chỉ nhận POST. |
| POST thiếu `Content-Type` | 415 | 415 Unsupported Media Type | API cần Content-Type JSON để đọc yêu cầu. |

Các yêu cầu kiểm tra được lưu trong `requests.http`.
## Kết quả chạy

Truy vấn rút gọn trả về 5 sách, mỗi sách chỉ có `id` và `title`.

![Truy vấn rút gọn](images/rut-gon.png)

Truy vấn đầy đủ trả về 5 sách với `id`, `title`, `author`, `year` và `genre`.

![Truy vấn đầy đủ](images/day-du.png)

Truy vấn trường `price` trả lỗi 400 vì trường này không được hỗ trợ.

![Truy vấn lỗi](images/loi.png)