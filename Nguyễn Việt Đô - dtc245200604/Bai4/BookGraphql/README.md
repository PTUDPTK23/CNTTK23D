# Bài 4 – BookGraphql

**Nguyễn Việt Đô – dtc245200604**

Demo truy vấn GraphQL phẳng trên danh mục 5 cuốn sách trong bộ nhớ. Máy chủ và máy khách console là hai tiến trình riêng, dùng **.NET 10 SDK**, không thêm gói NuGet.

## Cách chạy

Từ thư mục `BookGraphql`:

```powershell
dotnet build BookGraphql.slnx
```

**Terminal 1:**

```powershell
dotnet run --project src/BookGraphql.Api
```

**Terminal 2:**

```powershell
dotnet run --project src/BookGraphql.Client
```

Địa chỉ mặc định: `http://localhost:5200`. Có thể đổi cổng máy chủ bằng `-- --urls http://localhost:5201` và truyền địa chỉ tương ứng cho máy khách bằng `-- http://localhost:5201`. Nếu dùng cổng khác, sửa biến `@baseUrl` trong [`requests.http`](requests.http).

## Từ truy vấn đến phản hồi

- [`schema.graphql`](src/BookGraphql.Api/schema.graphql) mô tả hợp đồng `books: [Book!]!` và năm trường `id`, `title`, `author`, `year`, `genre`. `Book.cs` khai báo kiểu C# và dữ liệu mẫu. Demo giữ `id` dạng số nguyên trong JSON như ví dụ của bài.
- `GET /` chỉ giới thiệu dịch vụ. Mọi truy vấn đi qua `POST /graphql` với thân JSON `{ "query": "…" }` và `Content-Type: application/json`.
- API kiểm tra độ dài và truy vấn rỗng, phân tích toàn bộ cú pháp, kiểm tra tên trường theo `Ordinal`, rồi gọi resolver của từng trường được chọn. Mỗi cuốn chỉ có các khóa được hỏi. Nếu trường lặp, giữ vị trí xuất hiện đầu tiên.
- Parser chấp nhận `{ books { title } }`, `query { books { title } }` hoặc `query DanhSach { books { title } }` (tối đa 4.096 ký tự, có thể dùng dấu phẩy và chú thích `#`). Demo không hỗ trợ đối số, biến, bí danh, trường lồng, phân mảnh hay mutation.
- Truy vấn hợp lệ trả `200` với `data` và `errors: null`; truy vấn sai trả `400` với `data: null` và `errors` là mảng chuỗi theo bản học tập. Máy khách kiểm tra mã HTTP, đọc `errors` trước khi dùng `data` qua `JsonElement`.

## Kết quả chạy

Ba lần `POST` đến cùng một URL. Ảnh chụp máy khách dưới đây dùng cổng thử `15200` và trình bày mỗi cuốn trên một dòng:

![Kết quả thật của ba truy vấn BookGraphql](images/ket-qua-chay.png)

Trích lần chạy trên cổng mặc định `5200`, giữ lại cuốn đầu tiên trong mỗi khối thành công:

```text
Truy van rut gon - id va title
{"books":[{"id":1,"title":"C# in Depth"}]}

Truy van day du - nam truong
{"books":[{"id":1,"title":"C# in Depth","author":"Jon Skeet","year":2019,"genre":"Programming"}]}

Truy van loi - truong price
Loi 400: Truong khong ho tro: price. Cac truong ho tro: id, title, author, year, genre.
```

Khi chạy đầy đủ, hai khối đầu mỗi khối có đúng 5 cuốn; khối cuối chỉ có thông báo lỗi. Để lưu đầu ra thật, có thể chạy lệnh máy khách trong PowerShell và nối `| Tee-Object -FilePath "$env:TEMP/BookGraphql-client.txt"`.

## Phá thử

Đã gửi lại 12 yêu cầu trong `requests.http` vào API thật trên cổng `5200`; tất cả mã HTTP khớp dự đoán. Các ca kiểm tra lỗi truy vấn còn đối chiếu `errors` và `data: null`.

| Thao tác | Dự đoán trước khi chạy | Kết quả thật | Giải thích |
|---|---|---|---|
| `price` (ca 04) | 400, không hỗ trợ trường | 400, `Truong khong ho tro: price.` | `price` không có resolver. |
| `{ "query": "" }` (ca 05) | 400, báo truy vấn rỗng | 400, `Truy van GraphQL khong duoc rong.` | Từ chối trước khi phân tích. |
| `{ books { Title } }` (ca 06) | 400, sai tên `Title` | 400, `Truong khong ho tro: Title.` | Tên trường phân biệt hoa thường. |
| `{ book(id: 3) { title } }` (ca 07) | 400, báo sai dạng truy vấn | 400, `Truy van can co dang: …` | Demo chỉ hỗ trợ gốc `books` và không nhận đối số. |
| `GET /graphql` (ca 08) | 405 | 405 | Tuyến `/graphql` chỉ nhận `POST`. |
| Bỏ `Content-Type` (ca 09) | 415 | 415 | Bộ đọc thân JSON của ASP.NET Core từ chối kiểu nội dung không phù hợp. |
| `query DanhSach { books { title id title } }` (ca 10) | 200, `title` và `id` | 200, 5 cuốn; mỗi cuốn lần lượt có `title`, `id` | Trường trùng bị loại mà không đổi thứ tự. |
| Thêm `junk` sau hai ngoặc đóng (ca 11) | 400, báo sai dạng | 400, `Truy van can co dang: …` | Parser không chỉ tìm một đoạn hợp lệ trong chuỗi. |
| Bỏ ngoặc đóng ngoài cùng (ca 12) | 400, báo sai dạng | 400, `Truy van can co dang: …` | Parser yêu cầu đủ hai cặp ngoặc. |
| Dừng API rồi chạy máy khách | Báo lỗi kết nối | `Loi ket noi: …`, mã thoát `1` | Không có tiến trình nhận yêu cầu. |

Để thử riêng từng ca, mở `requests.http` trong trình chạy yêu cầu HTTP của IDE và gửi từng khối.

## Luyện tập PI 4.2 – lược đồ mở rộng trên giấy

Các thao tác sau dùng lược đồ mở rộng trong đề, **không** chạy trên demo phẳng ở trên.

**A. Kệ sách Web – chỉ lấy tên sách**

```graphql
query {
  books(genre: "Web") { title }
}
```

**B. Chi tiết sách – lấy `id` từ biến**

```graphql
query ChiTiet($id: ID!) {
  book(id: $id) { title author year }
}
```

Ví dụ đối tượng `variables`: `{ "id": "3" }`.

**C. Thêm sách – chỉ nhận lại `id` và `title`**

```graphql
mutation {
  addBook(title: "Clean Architecture", author: "Robert C. Martin") { id title }
}
```
