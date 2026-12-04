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
| `{ books { Title } }` | 400, vì so sánh tên trường phân biệt hoa thường | 400 `Truong khong ho tro: Title...` | Tên trường phân biệt hoa thường (`StringComparer.Ordinal`) |
| `{ book(id: 3) { title } }` | 400 `Truong khong ho tro` | 400 `Truy van can co dang...` | Đoán sai nấc: Regex chỉ tìm `books { }` nên không khớp ngay ở nấc 2, chưa tới nấc kiểm tra trường. Bản tối giản chưa hỗ trợ argument |
| Thân `{ "query": "" }` | 400 `khong duoc rong` | 400 `Truy van GraphQL khong duoc rong.` | Nấc 1 của `ExecuteQuery` |
| `GET /graphql` | 404 Not Found | 405 Method Not Allowed | Đoán sai: đường dẫn `/graphql` có tồn tại nhưng chỉ ánh xạ `MapPost`, nên sai phương thức là 405 chứ không phải 404 |
| Bỏ header `Content-Type` | 415 Unsupported Media Type | 415 Unsupported Media Type | Model binding cần `application/json` (như Bài 2) |
| Tắt máy chủ rồi chạy máy khách | Máy khách báo lỗi kết nối bị từ chối | `Khong ket noi duoc may chu ... actively refused it` | Hai tiến trình độc lập (Bài 1); máy khách bắt `HttpRequestException` nên không sập |
