# BookGraphql

API cổng 5200, 5 sách mẫu, máy khách console dùng HttpClient. Xem [README chung](../README.md) để biết lệnh chạy và 5 câu hỏi thiết kế.

## Đủ 8 bước

| Bước | Cài đặt |
|---|---|
| 1 | `BookGraphql.slnx` chứa hai project API và Client, .NET 10. |
| 2 | `Models.cs` có record Book và 5 sách; `schema.graphql` mô tả hợp đồng. |
| 3 | GET / trả thông tin dịch vụ; POST /graphql nhận GraphqlRequest. |
| 4 | `ParseBookFields` dùng Regex, chuẩn hóa khoảng trắng và Distinct. |
| 5 | `ExecuteQuery` kiểm tra rỗng, đúng dạng, trường hỗ trợ trước khi thực thi. |
| 6 | `ShapeBook` dùng Dictionary và switch để chỉ trả trường đã hỏi. |
| 7 | Phản hồi `data/errors`, HasErrors có JsonIgnore. |
| 8 | Máy khách chạy 3 truy vấn, có requests.http, kết quả và bảng phá thử. |

## Kết quả chạy

Đã kiểm tra danh sách rút gọn có đúng 2 khóa mỗi cuốn; danh sách đầy đủ có đúng 5 khóa; trường `price` trả HTTP 400. Máy khách trả exit code 0 khi chạy đủ 3 ca dự kiến. Khi tắt API, máy khách in lỗi mạng và trả exit code 1, không có exception chưa xử lý.

Xem [toàn bộ log chạy](../MinhChung/BookGraphql-client.txt), [log khi API tắt](../MinhChung/BookGraphql-offline-client.txt) và [kết quả kiểm thử](../MinhChung/KetQuaKiemThu.md).

## Ảnh chụp terminal

Ảnh chụp cửa sổ gửi HTTP thực tế đến API bằng script `HienThiMinhChung.ps1`; các ca tương ứng cũng đã chạy bằng client C# trong log phía trên.

![BookGraphql - ba truy vấn HTTP thực tế](../MinhChung/AnhChay/BookGraphql-terminal.png)

## Bảng phá thử

Dự đoán được khai báo trong script trước khi gửi yêu cầu. Các kết quả sau đã được chạy thật.

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| `{ books { Title } }` | 400, trường không hỗ trợ | 400, errors nhắc `Title` | Tên trường dùng so sánh Ordinal, phân biệt hoa thường. |
| `{ book(id: 3) { title } }` | 400, sai dạng | 400, yêu cầu dạng `books { ... }` | Bản Regex chưa hỗ trợ argument và trường gốc book. |
| `{"query":""}` | 400, không được rỗng | 400, `Truy van GraphQL khong duoc rong.` | Nấc kiểm tra đầu tiên. |
| GET /graphql | 405 | 405 Method Not Allowed | Chỉ ánh xạ POST. |
| POST có JSON nhưng thiếu Content-Type | 415 | 415 Unsupported Media Type | Model binding cần kiểu nội dung JSON. |
| `{ books { id id title } }` | 200, id chỉ 1 lần | 200; mỗi sách đúng 2 khóa | Distinct loại trường trùng. |
| `{ banana { id } books { id } }` | 200, bỏ qua banana | 200, data chỉ có books | Hạn chế đã biết của Regex tìm một đoạn, không kiểm tra toàn văn bản. |
| Tắt API rồi chạy client | Báo lỗi mạng, không sập | Exit 1, có `Loi mang`, không Unhandled exception | Máy chủ và máy khách là hai tiến trình độc lập. |

## PI 4.2 - A, B, C

Các truy vấn trong [PI4.2-TruyVan.graphql](PI4.2-TruyVan.graphql) dành cho **lược đồ mở rộng**, là bài viết truy vấn; bản Regex cơ bản chưa thực thi argument, variable hay mutation.

```graphql
# A - Chỉ tên sách Web
query { books(genre: "Web") { title } }

# B - variables: { "id": "3" }
query ChiTiet($id: ID!) { book(id: $id) { title author year } }

# C - Thêm sách, chỉ nhận id và title
mutation {
  addBook(title: "Clean Architecture", author: "Robert C. Martin") { id title }
}
```

[PDF hai trang để in và chép tay](../output/pdf/PI4.2-Mau-chep-tay.pdf) có đáp án A/B/C và một phiếu trống có dòng kẻ. In trang 2 rồi tự chép bằng tay, điền họ tên/MSSV. Bản PDF không thay thế thao tác viết tay. Các ví dụ không được tính là đã chạy trên API Regex.
