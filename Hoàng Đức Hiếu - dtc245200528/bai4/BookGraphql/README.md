# BookGraphql – máy chủ GraphQL tối giản (Bài 4, Phần 2)

Một điểm cuối `POST /graphql`, máy khách tự chọn trường của `books`. Không dùng gói NuGet GraphQL nào: tự viết 5 bước nhận → đọc trường (Regex) → kiểm tra → phân giải (`ShapeBook`) → trả `{ data, errors }`.

## Cấu trúc

```
BookGraphql/
├─ BookGraphql.slnx
├─ requests.http              9 ca kiểm thử
└─ src/
   ├─ BookGraphql.Api/        máy chủ, cổng 5200
   └─ BookGraphql.Client/     máy khách console
```

## Lược đồ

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

## Chạy

Terminal 1 – máy chủ:

```powershell
dotnet run --project src/BookGraphql.Api --urls http://localhost:5200
```

Terminal 2 – máy khách:

```powershell
dotnet run --project src/BookGraphql.Client -- http://localhost:5200
```

## Kết quả chạy

Cùng `POST /graphql`, ba truy vấn cho ba kết quả:

- Truy vấn gọn `{ books { id title } }` → mỗi cuốn 2 khóa.
- Truy vấn đầy đủ → mỗi cuốn 5 khóa.
- Truy vấn lỗi `{ books { id price } }` → `Loi 400: Truong khong ho tro: price. Cac truong ho tro: id, title, author, year, genre`.

## Phá thử

| Thao tác | Dự đoán của em | Kết quả thật | Giải thích |
|---|---|---|---|
| `{ books { Title } }` | | 400 `Truong khong ho tro: Title...` | Tên trường phân biệt hoa thường (`StringComparer.Ordinal`) |
| `{ book(id: 3) { title } }` | | 400 `Truy van can co dang...` | Bản tối giản chưa hỗ trợ argument, Regex chỉ tìm `books { }` |
| Thân `{ "query": "" }` | | 400 `Truy van GraphQL khong duoc rong.` | Nấc 1 của `ExecuteQuery` |
| `GET /graphql` | | 405 Method Not Allowed | Chỉ ánh xạ `MapPost` |
| Bỏ header `Content-Type` | | 415 Unsupported Media Type | Model binding cần `application/json` (như Bài 2) |
| Tắt máy chủ rồi chạy máy khách | | `Khong ket noi duoc may chu ... actively refused it` | Hai tiến trình độc lập (Bài 1); máy khách bắt `HttpRequestException` nên không sập |
