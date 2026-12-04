# Bài 4 – BookGraphql

Ví dụ máy chủ GraphQL tối giản với ASP.NET Core và Console Client. [Lược đồ SDL](src/BookGraphql.Api/schema.graphql) mô tả các trường được phép truy vấn. API lưu năm cuốn sách trong bộ nhớ.

## Chạy API và Client

Từ thư mục này, chạy `dotnet build BookGraphql.slnx`. Mở hai terminal cùng thư mục và chạy lần lượt.

1. API: `dotnet run --project src/BookGraphql.Api --urls http://localhost:5200`
2. Client: `dotnet run --project src/BookGraphql.Client -- http://localhost:5200`

Mở [requests.http](requests.http) trong VS Code để gửi từng yêu cầu với REST Client. Các truy vấn đều dùng `POST /graphql`. `GET /` trả thông tin dịch vụ.

## Kết quả chạy

Build thành công với 0 cảnh báo và 0 lỗi. Cả 9 ca trong `requests.http` trả mã theo thứ tự `200, 200, 200, 400, 400, 400, 400, 405, 415`.

| Truy vấn từ Client | Kết quả quan sát |
| --- | --- |
| `books { id title }` | 200, năm cuốn. Mỗi cuốn chỉ có `id` và `title`. |
| `books { id title author year genre }` | 200, năm cuốn. Mỗi cuốn có đủ năm trường. |
| `books { price }` | Client in `Loi 400: Truong khong ho tro: price.` cùng danh sách trường hợp lệ. |

Phần rút gọn từ lần chạy thử:

```text
Sách đầu tiên (truy vấn rút gọn):
{"id": 1, "title": "C# in Depth"}

Sách đầu tiên (truy vấn đầy đủ):
{"id": 1, "title": "C# in Depth", "author": "Jon Skeet", "year": 2019, "genre": "Programming"}

Loi 400: Truong khong ho tro: price. Cac truong ho tro: id, title, author, year, genre.
```

## Phá thử

| Thao tác | Dự đoán | Kết quả chạy thật | Giải thích |
| --- | --- | --- | --- |
| Hỏi `books { Title }` | 400 | 400, báo không hỗ trợ `Title` | Tên trường phân biệt chữ hoa và chữ thường. |
| Hỏi `book(id: 3) { title }` | 400 | 400, báo cấu trúc truy vấn cần có `books` | Bộ phân tích chỉ hỗ trợ truy vấn danh sách phẳng. |
| Gửi `{"query":""}` | 400 | 400, báo truy vấn không được rỗng | API kiểm tra chuỗi truy vấn trước khi thực thi. |
| Gửi `GET /graphql` | 405 | 405 | Endpoint truy vấn chỉ nhận POST. |
| Gửi POST có thân mà thiếu `Content-Type` | 415 | 415 | ASP.NET Core cần loại nội dung JSON để đọc thân yêu cầu. |
| Dừng API rồi chạy Client | Báo lỗi kết nối | Client báo không kết nối được và thoát bình thường | Hai chương trình chạy độc lập. Client xử lý lỗi mạng. |

`ShapeBook` dùng `Dictionary` để tạo đúng các khóa được hỏi. Client đọc `data` bằng `JsonElement` vì mỗi truy vấn có thể trả một tập trường khác nhau. Phản hồi lỗi của ví dụ dùng `errors` là mảng chuỗi.
