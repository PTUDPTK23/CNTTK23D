# BookGraphql – máy chủ GraphQL tối giản tự viết

Bài 4, Phần 2 (PI 4.2). Sinh viên: **Dương Ngô Hùng – dtc245200279**.

Máy chủ ASP.NET Core Minimal API có **một điểm cuối `POST /graphql`**, tự cài đặt 5 bước của một máy chủ GraphQL:
nhận truy vấn → đọc danh sách trường (`ParseBookFields`) → kiểm tra theo "lược đồ" (`ExecuteQuery`) →
phân giải từng trường (`ShapeBook`) → trả `{ data }` hoặc `{ errors }`. Không dùng gói NuGet GraphQL nào.

## Cấu trúc

```
BookGraphql/
├─ BookGraphql.slnx
├─ requests.http              9 ca thử (200, 400, 405, 415)
├─ docs/                      ảnh chụp từng bước
└─ src/
   ├─ BookGraphql.Api/        máy chủ, cổng 5200
   └─ BookGraphql.Client/     máy khách console (HttpClient)
```

## Cách chạy

```powershell
# Terminal 1 – máy chủ (launchSettings đã đặt cổng 5200)
dotnet run --project src/BookGraphql.Api --urls http://localhost:5200

# Terminal 2 – máy khách
dotnet run --project src/BookGraphql.Client -- http://localhost:5200
```

## Lược đồ (SDL) và cài đặt C#

| SDL | C# (`record Book`) |
|---|---|
| `id: ID!` | `int Id` |
| `title: String!` | `string Title` |
| `author: String!` | `string Author` |
| `year: Int` | `int Year` |
| `genre: String` | `string Genre` |
| `type Query { books: [Book!]! }` | `List<Book> books` (5 cuốn trong bộ nhớ) |

Tên trường trong truy vấn viết camelCase (`title`), thuộc tính C# viết PascalCase (`Title`).

## Tám bước (mỗi bước một commit `Bai4 - B<n>`)

| Bước | Việc | Kết quả thấy được | Ảnh |
|---|---|---|---|
| B1 | Tạo solution, 2 project | Build succeeded | [b1-build.png](docs/b1-build.png) |
| B2 | SDL, `record Book`, 5 cuốn mẫu | Có dữ liệu trong bộ nhớ | – |
| B3 | `GET /` và `POST /graphql` | `{"service":"BookGraphqlApi","graphqlEndpoint":"/graphql"}` | [b3-get-root.png](docs/b3-get-root.png) |
| B4 | `ParseBookFields` bằng Regex | `books { id title }` → `["id","title"]`, trường trùng bị bỏ | [b4-parse-fields.png](docs/b4-parse-fields.png) |
| B5 | `ExecuteQuery` 4 nấc | rỗng / sai dạng / trường lạ → 400 + errors | [b5-execute-4-nac.png](docs/b5-execute-4-nac.png) |
| B6 | `ShapeBook` (resolver) | chỉ có khóa được hỏi | [b6-shapebook.png](docs/b6-shapebook.png) |
| B7 | Phản hồi chỉ có `data` hoặc `errors`; `requests.http` | bỏ `hasErrors`, bỏ khóa null | [b7-data-errors.png](docs/b7-data-errors.png) |
| B8 | Máy khách 3 truy vấn | 3 kết quả khác nhau từ một URL | [b8-client-3-truy-van.png](docs/b8-client-3-truy-van.png) |

## Kết quả chạy

Máy khách gửi 3 truy vấn tới cùng `POST /graphql` (toàn văn: [docs/ket-qua-may-khach.txt](docs/ket-qua-may-khach.txt)):

```
Truy van rut gon - chi can id va title
--------------------------------------
{ "books": [ { "id": 1, "title": "C# in Depth" }, { "id": 2, "title": "Designing Data-Intensive Applications" }, ... (5 cuon) ] }

Truy van day du - tat ca cac truong
-----------------------------------
{ "books": [ { "id": 1, "title": "C# in Depth", "author": "Jon Skeet", "year": 2019, "genre": "Programming" }, ... ] }

Truy van loi - yeu cau truong khong ho tro
------------------------------------------
Loi 400: Truong khong ho tro: price. Cac truong ho tro: id, title, author, year, genre
```

![Máy khách chạy 3 truy vấn](docs/b8-client-3-truy-van.png)

Phản hồi của máy chủ (chạy thật, `requests.http`):

| Ca | Yêu cầu | Kết quả thật |
|---|---|---|
| 1 | `GET /` | 200 `{"service":"BookGraphqlApi","graphqlEndpoint":"/graphql"}` |
| 2 | `{ books { id title } }` | 200 `{"data":{"books":[{"id":1,"title":"C# in Depth"},…]}}` |
| 3 | `{ books { id title author year genre } }` | 200, mỗi cuốn 5 khóa |
| 4 | `{ books { id title price } }` | 400 `{"errors":["Truong khong ho tro: price. …"]}` |
| 5 | `{ "query": "" }` | 400 `{"errors":["Truy van GraphQL khong duoc rong."]}` |
| 6 | `{ books { Title } }` | 400 `Truong khong ho tro: Title` |
| 7 | `{ book(id: 3) { title } }` | 400 `Truy van can co dang: query { books { id title } }.` |
| 8 | `GET /graphql` | 405 Method Not Allowed |
| 9 | POST không có `Content-Type` | 415 Unsupported Media Type |

## Phá thử: dự đoán trước, chạy sau

| Thao tác | Dự đoán của em (ghi trước khi chạy) | Kết quả thật (đã chạy) | Giải thích |
|---|---|---|---|
| `{ books { Title } }` | 200, trả title vì chỉ khác chữ hoa | **400** "Truong khong ho tro: Title" | `HashSet` dùng `StringComparer.Ordinal`: tên trường GraphQL phân biệt hoa thường |
| `{ book(id: 3) { title } }` | 400 | **400** "Truy van can co dang…" | Regex chỉ tìm `books { … }`; bản tối giản chưa có argument nên nấc 2 trả lỗi |
| Thân `{ "query": "" }` | 400 "khong duoc rong" | **400** "Truy van GraphQL khong duoc rong." | Nấc 1 của `ExecuteQuery` |
| `GET /graphql` | 404 vì không có MapGet | **405** Method Not Allowed | Đường dẫn có tồn tại nhưng chỉ ánh xạ `MapPost`, nên là sai phương thức chứ không phải không tìm thấy |
| Bỏ header `Content-Type` | 400 | **415** Unsupported Media Type | Model binding chỉ đọc thân `application/json` (như Bài 2), bị chặn trước khi vào handler |
| Thân `{ "q": "…" }` (sai tên khóa) | 400 lỗi JSON | **400** "Truy van GraphQL khong duoc rong." | Khóa lạ bị bỏ qua, `Query = null` → rơi vào nấc 1 |
| `{ books { id id title } }` | 200, `id` hai lần | **200**, `id` chỉ một lần | `Distinct` bỏ trường trùng; từ điển không thể có hai khóa trùng |
| Tắt máy chủ rồi chạy máy khách | Máy khách văng lỗi | **"Loi mang: No connection could be made… (localhost:5200)"**, máy khách không sập | Hai tiến trình độc lập; máy khách bắt `HttpRequestException` |

![Máy chủ tắt](docs/pha-thu-may-chu-tat.png)

## Luyện tập PI 4.2: ba màn hình của BookGraphql mở rộng

Lược đồ cho trước: `books(genre: String): [Book!]!`, `book(id: ID!): Book`, `addBook(title: String!, author: String!): Book!`.

**A. Kệ sách Web trên điện thoại** – argument viết thẳng, chỉ lấy tên sách:

```graphql
query {
  books(genre: "Web") {
    title
  }
}
```

**B. Màn hình chi tiết, id do người dùng nhập** – dùng variable, không nối chuỗi:

```graphql
query ChiTiet($id: ID!) {
  book(id: $id) {
    title
    author
    year
  }
}
```
```json
{ "variables": { "id": "3" } }
```

**C. Nút "Thêm sách"** – mutation trả về `Book` nên bắt buộc chọn trường con:

```graphql
mutation {
  addBook(title: "Clean Architecture", author: "Robert C. Martin") {
    id
    title
  }
}
```

Lỗi hay gặp đã tránh: chuỗi phải có ngoặc kép (`"Web"`); biến phải khai báo `($id: ID!)` sau tên thao tác; `addBook` trả đối tượng nên phải có `{ id title }`.

## Vì sao dùng `Dictionary` và `JsonElement`

- **Máy chủ – `Dictionary<string, object?>`**: hình dạng JSON phụ thuộc truy vấn, không biết trước lúc biên dịch.
  Khóa nào được đưa vào từ điển mới xuất hiện trong JSON; trường không được hỏi thì **không có khóa** (không phải `null`).
  Một `record` cố định sẽ luôn xuất đủ 5 thuộc tính, tức là quay lại truy xuất thừa như REST.
- **Máy khách – `JsonElement? Data`**: cùng lý do, mỗi truy vấn cho một hình dạng khác nhau nên không có DTO cố định;
  đọc `data` dạng cây JSON rồi in ra. Máy khách kiểm tra mã trạng thái và `errors` trước, chỉ dùng `data` khi không lỗi.

## Giới hạn của bản học tập

Regex chỉ hiểu `books { … }` một cấp: không có truy vấn lồng, argument, variable, alias, mutation;
`errors` là mảng chuỗi thay vì đối tượng `{ message, locations, path }` của chuẩn GraphQL.
Hệ thống thật dùng thư viện (ví dụ Hot Chocolate) có parser và kiểm tra lược đồ đúng chuẩn.
