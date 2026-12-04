# BookGraphql – Bài 4 (Phần 2: Kỹ thuật lập trình cơ bản với GraphQL)

- **Họ và tên:** Tạ Tuấn Anh
- **Mã sinh viên:** DTC245200697
- **Lớp:** CNTT K23D
- **Môn học:** Phát triển ứng dụng phân tán
- **Giảng viên hướng dẫn:** TS. Dương Thu Mây

---

## 1. Cấu trúc thư mục

```text
BookGraphql/
├── .gitignore
├── BookGraphql.slnx
├── README.md                        # Hướng dẫn chạy, kết quả chạy Bước 8 và bảng phá thử 4 cột
├── requests.http                    # 10 ca kiểm thử REST Client (GET /, 3 truy vấn hợp lệ, 6 ca lỗi/phá thử)
├── schema.graphql                   # Lược đồ SDL cho kiểu Book và Query.books
└── src/
    ├── BookGraphql.Api/             # Máy chủ Minimal API với 1 điểm cuối POST /graphql
    └── BookGraphql.Client/          # Máy khách Console gửi 3 truy vấn qua HttpClient và đọc JsonElement
```

---

## 2. Cách chạy hai tiến trình (Terminal 1 & Terminal 2)

```powershell
# Terminal 1 – chạy máy chủ (mặc định theo launchSettings.json là cổng 5100, hoặc chỉ định 5200)
dotnet run --project src/BookGraphql.Api --urls http://localhost:5200

# Terminal 2 – chạy máy khách
dotnet run --project src/BookGraphql.Client -- http://localhost:5200
```

> Nếu chạy `dotnet run --project src/BookGraphql.Api` không truyền `--urls`, máy chủ lắng nghe ở `http://localhost:5100` (khớp với `requests.http` và cổng mặc định của `BookGraphql.Client`).

---

## 3. Kết quả chạy (`BookGraphql.Client` – Bước 8)

Ba truy vấn (`compactQuery`, `fullQuery`, `invalidQuery`) gửi tới cùng một điểm cuối `POST /graphql` cho ba kết quả khác nhau:

```text
Truy van rut gon - chi can id va title
--------------------------------------
{
  "books": [
    {
      "id": 1,
      "title": "C# in Depth"
    },
    {
      "id": 2,
      "title": "Designing Data-Intensive Applications"
    },
    {
      "id": 3,
      "title": "Clean Code"
    },
    {
      "id": 4,
      "title": "The Pragmatic Programmer"
    },
    {
      "id": 5,
      "title": "Refactoring"
    }
  ]
}

Truy van day du - tat ca cac truong
-----------------------------------
{
  "books": [
    {
      "id": 1,
      "title": "C# in Depth",
      "author": "Jon Skeet",
      "year": 2019,
      "genre": "Programming"
    },
    {
      "id": 2,
      "title": "Designing Data-Intensive Applications",
      "author": "Martin Kleppmann",
      "year": 2017,
      "genre": "Architecture"
    },
    {
      "id": 3,
      "title": "Clean Code",
      "author": "Robert C. Martin",
      "year": 2008,
      "genre": "Programming"
    },
    {
      "id": 4,
      "title": "The Pragmatic Programmer",
      "author": "Andrew Hunt",
      "year": 1999,
      "genre": "Programming"
    },
    {
      "id": 5,
      "title": "Refactoring",
      "author": "Martin Fowler",
      "year": 2018,
      "genre": "Software Engineering"
    }
  ]
}

Truy van loi - yeu cau truong khong ho tro
------------------------------------------
Loi 400: Truong khong ho tro: price.
```

**Quan sát:**
- **Truy vấn 1 (`compactQuery`):** Trả `200 OK`, mỗi cuốn sách chỉ có đúng **2 khóa** (`id`, `title`), không có khóa thừa hay `null`.
- **Truy vấn 2 (`fullQuery`):** Trả `200 OK`, mỗi cuốn sách có đủ **5 khóa** (`id`, `title`, `author`, `year`, `genre`).
- **Truy vấn 3 (`invalidQuery`):** Trả `400 Bad Request`, máy khách kiểm tra `IsSuccessStatusCode` trước nên chỉ in dòng `Loi 400: Truong khong ho tro: price.` và không đọc `Data`, chương trình không bị sập.

---

## 4. Kiểm thử với `requests.http` (10 ca)

| Ca | Yêu cầu | Kết quả thực tế |
|:--:|---------|-----------------|
| **1** | `GET /` | `200 OK` – `{"service":"BookGraphqlApi","graphqlEndpoint":"/graphql"}` |
| **2** | `POST /graphql` – `{ books { title } }` | `200 OK` – 5 sách, mỗi phần tử chỉ có `"title"` |
| **3** | `POST /graphql` – `{ books { id title } }` | `200 OK` – 5 sách, mỗi phần tử có `"id"`, `"title"` |
| **4** | `POST /graphql` – `{ books { id title author year genre } }` | `200 OK` – 5 sách đầy đủ 5 trường |
| **5** | `POST /graphql` – `{ books { id price } }` | `400 Bad Request` – `{"data":null,"errors":["Truong khong ho tro: price."]}` |
| **6** | `POST /graphql` – `{"query": ""}` | `400 Bad Request` – `{"data":null,"errors":["Truy van GraphQL khong duoc rong."]}` |
| **7** | `POST /graphql` – `{ books { Title } }` | `400 Bad Request` – `{"data":null,"errors":["Truong khong ho tro: Title."]}` |
| **8** | `POST /graphql` – `{ book(id: 3) { title } }` | `400 Bad Request` – `{"data":null,"errors":["Truy van can co dang: query { books { id title } }."]}` |
| **9** | `GET /graphql` | `405 Method Not Allowed` |
| **10** | `POST /graphql` thiếu header `Content-Type` | `415 Unsupported Media Type` |

---

## 5. Phá thử `BookGraphql` (Bảng 4 cột – Slide 41)

| Thao tác | Dự đoán | Kết quả thật (đã chạy) | Giải thích |
|----------|---------|------------------------|------------|
| Truy vấn `{ books { Title } }` | Máy chủ báo lỗi `400` vì tên trường viết hoa không khớp lược đồ `title`. | `400 Bad Request` – `{"data":null,"errors":["Truong khong ho tro: Title."]}` | `supportedFields` dùng `HashSet<string>(StringComparer.Ordinal)` nên tên trường phân biệt chữ hoa – chữ thường. |
| Truy vấn `{ book(id: 3) { title } }` | Máy chủ báo lỗi `400` sai cú pháp truy vấn vì chưa hỗ trợ truy vấn theo `id`. | `400 Bad Request` – `{"data":null,"errors":["Truy van can co dang: query { books { id title } }."]}` | `ParseBookFields` dùng Regex đơn giản chỉ khớp `books { ... }`, bản tối giản chưa hỗ trợ argument `(id: 3)`. |
| Gửi thân `{ "query": "" }` | Máy chủ từ chối ngay với mã `400` báo truy vấn rỗng. | `400 Bad Request` – `{"data":null,"errors":["Truy van GraphQL khong duoc rong."]}` | Bị chặn ngay ở nấc 1 của `ExecuteQuery` (`string.IsNullOrWhiteSpace(query)`). |
| Gọi `GET /graphql` | Máy chủ từ chối với mã `405 Method Not Allowed`. | `405 Method Not Allowed` | Máy chủ chỉ ánh xạ `app.MapPost("/graphql", ...)`, không ánh xạ `MapGet` cho `/graphql`. |
| Gửi `POST /graphql` nhưng bỏ header `Content-Type` | Máy chủ từ chối với mã `415 Unsupported Media Type`. | `415 Unsupported Media Type` | Model binding của ASP.NET Core Minimal API cho `(GraphqlRequest request)` yêu cầu `Content-Type: application/json`. |
| Tắt máy chủ rồi chạy `BookGraphql.Client` | Máy khách không kết nối được và phát sinh `HttpRequestException` (từ chối kết nối). | `HttpRequestException: No connection could be made because the target machine actively refused it. (localhost:5200)` | Máy chủ và máy khách là hai tiến trình độc lập giao tiếp qua mạng (Bài 1); khi máy chủ tắt, kết nối TCP tới cổng bị từ chối. |
