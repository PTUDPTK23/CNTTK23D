# Bài 4 – BookGraphql

Máy chủ GraphQL tối giản tự viết (không dùng thư viện): một điểm cuối `POST /graphql`, máy khách tự chọn trường của `books`. Hai tiến trình độc lập nói chuyện qua HTTP.

```
BookGraphql/
├─ BookGraphql.slnx
├─ requests.http            11 ca kiểm thử (VS Code REST Client)
└─ src/
   ├─ BookGraphql.Api/      máy chủ, cổng 5200 (Program.cs)
   └─ BookGraphql.Client/   máy khách console, HttpClient (Program.cs)
```

## Lược đồ (SDL)

```graphql
type Book {
  id: ID!
  title: String!
  author: String!
  year: Int
  genre: String
}
type Query {
  books: [Book!]!
}
```

C#: `record Book(int Id, string Title, string Author, int Year, string Genre)` – trường camelCase trong truy vấn khớp thuộc tính PascalCase.

## Cách chạy

```powershell
dotnet build
# Terminal 1 – máy chủ
dotnet run --project src/BookGraphql.Api --urls http://localhost:5200
# Terminal 2 – máy khách (base URL là args[0])
dotnet run --project src/BookGraphql.Client -- http://localhost:5200
```

## Đường đi của một truy vấn trong máy chủ

| Bước | Hàm | Việc |
|---|---|---|
| Nhận | `MapPost("/graphql")` | Model binding thân `{ "query": "..." }` thành `GraphqlRequest` |
| Phân tích | `ParseBookFields` | Regex tìm `books { ... }`, tách tên trường, bỏ trùng (`Distinct`) |
| Kiểm tra | `ExecuteQuery` nấc 1–3 | Rỗng → 400; sai dạng → 400; trường ngoài lược đồ → 400 |
| Thực thi | `ShapeBook` (resolver) | `switch` lấy giá trị từng trường, chỉ giữ khóa được hỏi |
| Trả về | `GraphqlResponse` | `{ data }` + 200 hoặc `{ errors }` + 400; `HasErrors` có `[JsonIgnore]` nên không lọt vào JSON |

Máy khách: `PostAsJsonAsync` gửi truy vấn, kiểm tra **mã trạng thái** trước, rồi **errors**, sau cùng mới in **data**. `Data` là `JsonElement` vì hình dạng do truy vấn quyết định. Lỗi mạng (`HttpRequestException`) được bắt, máy khách không sập.

## Kết quả chạy (04/12/2026)

**Terminal 1 – máy chủ** (`--urls http://localhost:5200`):

![May chu](img/b7-may-chu.png)

**Terminal 2 – máy khách**, phần đầu (truy vấn rút gọn: mỗi cuốn 2 khóa):

![May khach phan dau](img/b7-may-khach-1.png)

**Terminal 2 – máy khách**, phần cuối (truy vấn đầy đủ 5 khóa và truy vấn lỗi `price` → 400):

![May khach phan cuoi](img/b7-may-khach-2.png)

Output dạng chữ:

```
Truy van rut gon - chi can id va title
--------------------------------------
{
  "books": [
    { "id": 1, "title": "C# in Depth" },
    { "id": 2, "title": "Designing Data-Intensive Applications" },
    { "id": 3, "title": "Clean Code" },
    { "id": 4, "title": "Building Microservices" },
    { "id": 5, "title": "Learning GraphQL" }
  ]
}

Truy van day du - tat ca cac truong
-----------------------------------
{
  "books": [
    { "id": 1, "title": "C# in Depth", "author": "Jon Skeet", "year": 2019, "genre": "Programming" },
    ... (5 cuon, moi cuon du 5 khoa)
  ]
}

Truy van loi - yeu cau truong khong ho tro
------------------------------------------
Loi 400: Truong khong ho tro: price. Cac truong ho tro: id, title, author, year, genre
```

Cùng một URL `/graphql`, ba truy vấn cho ba kết quả: 2 khóa/cuốn, 5 khóa/cuốn, và lỗi 400 không có `data`.

## Bảng phá thử

| # | Thao tác | Dự đoán | Kết quả thật | Khớp? | Giải thích |
|---|---|---|---|---|---|
| 1 | `{ books { Title } }` | 200, trả title | 400 `Truong khong ho tro: Title` | Không | So sánh `StringComparer.Ordinal`: phân biệt hoa thường |
| 2 | `{ book(id: 3) { title } }` | 400 | 400 `Truy van can co dang…` | Có | Regex chỉ tìm `books { }`, bản tối giản chưa có argument |
| 3 | Thân `{ "query": "" }` | 400 | 400 `Truy van GraphQL khong duoc rong.` | Có | Nấc 1 của `ExecuteQuery` |
| 4 | `GET /graphql` | 404 | 405 Method Not Allowed, `Allow: POST` | Không | Đường dẫn có tồn tại nhưng chỉ ánh xạ `MapPost` |
| 5 | Bỏ header `Content-Type` | 415 | 415 Unsupported Media Type | Có | Model binding cần `application/json` (như Bài 2) |
| 6 | Thân `{ "q": "…" }` | 400 | 400 `…khong duoc rong.` | Có | Sai tên khóa nên `Query = null` |
| 7 | `{ books { id id title } }` | 200, có 2 lần id | 200, `id` chỉ một lần | Không | `Distinct` bỏ trường trùng; khóa từ điển là duy nhất |
| 8 | Tắt máy chủ rồi chạy máy khách | Máy khách sập | In `Khong ket noi duoc may chu… actively refused it` | Không | Hai tiến trình độc lập; máy khách bắt `HttpRequestException` |

## PI 4.2 – Truy vấn cho BookGraphql mở rộng

Lược đồ mở rộng: `books(genre: String): [Book!]!`, `book(id: ID!): Book`, `addBook(title: String!, author: String!): Book!`.

**A – Kệ sách Web (argument viết thẳng):**
```graphql
query {
  books(genre: "Web") {
    title
  }
}
```

**B – Chi tiết theo id người dùng nhập (variable):**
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

**C – Thêm sách (mutation):**
```graphql
mutation {
  addBook(title: "Clean Architecture", author: "Robert C. Martin") {
    id
    title
  }
}
```

Lưu ý: chuỗi phải có ngoặc kép (`"Web"`); biến phải khai báo sau tên thao tác (`$id: ID!`); `addBook` trả về đối tượng `Book` nên bắt buộc chọn trường con `{ id title }`.
