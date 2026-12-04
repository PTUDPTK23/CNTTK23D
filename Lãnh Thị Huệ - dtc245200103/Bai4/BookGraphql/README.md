# BookGraphql - Bài 4, Phần 2

## Mục tiêu

Thực hành máy chủ GraphQL tối giản và máy khách .NET 10. Máy chủ chỉ có một điểm cuối `POST /graphql`; máy khách chọn trường cần lấy.

## Bản đồ 8 bước

1. **Solution và project:** `BookGraphql.slnx` chứa `BookGraphql.Api` (ASP.NET Core) và `BookGraphql.Client` (console). `.gitignore` bỏ qua `bin/` và `obj/`.
2. **Kiểu và dữ liệu:** `record Book` tương ứng SDL bên dưới; API khởi tạo 5 sách mẫu trong bộ nhớ.
3. **Điểm vào:** `GET /` giới thiệu dịch vụ; `POST /graphql` nhận `{ "query": "..." }`.
4. **Phân tích trường:** `ParseBookFields` chuẩn hóa khoảng trắng, Regex tìm phần `books { ... }`, rồi tách tên trường.
5. **Kiểm tra:** `ExecuteQuery` từ chối query rỗng, cấu trúc không nhận diện và trường ngoài danh sách hỗ trợ.
6. **Resolver:** `ShapeBook` lấy giá trị từng trường và chỉ tạo các khóa mà client hỏi.
7. **Phản hồi:** thành công trả `data`; lỗi trả `errors` và HTTP 400. `HasErrors` chỉ dùng nội bộ, không xuất hiện trong JSON.
8. **Client và phá thử:** client gửi truy vấn gọn, đầy đủ, và truy vấn trường lạ. `requests.http` có các ca hợp lệ và lỗi để thử bằng REST Client.

## Lược đồ SDL minh họa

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

SDL là hợp đồng GraphQL minh họa; trong bài tối giản, record C# và danh sách trường hỗ trợ là phần cài đặt hợp đồng đó.

## Chạy

Từ thư mục solution, build:

```powershell
dotnet build
```

Terminal 1 - API:

```powershell
dotnet run --project .\src\BookGraphql.Api --urls http://localhost:5200
```

Terminal 2 - client:

```powershell
dotnet run --project .\src\BookGraphql.Client -- http://localhost:5200
```

Kết quả mong đợi: truy vấn gọn chỉ trả `id`, `title`; truy vấn đầy đủ trả năm trường; truy vấn `price` in lỗi HTTP 400.

## Kết quả chạy

Ảnh dưới đây được chụp từ cửa sổ console khi smoke check gửi yêu cầu trực tiếp tới API đang chạy:

![Ảnh console kiểm tra BookGraphql](docs/BookGraphql-run.png)

Có thể chạy lại kiểm tra bằng cách khởi động API ở Terminal 1, sau đó chạy `powershell -ExecutionPolicy Bypass -File .\docs\smoke-check.ps1` ở Terminal 2.

## Phá thử

Mở `requests.http` trong VS Code và gửi từng request. Dự đoán/kết quả chính:

| Ca | Kết quả mong đợi | Giải thích |
|---|---|---|
| `GET /` | 200 | Điểm giới thiệu dịch vụ |
| `POST /graphql` với `id title` | 200 | Hai trường được hỗ trợ |
| `price` | 400 | Trường không có trong danh sách hỗ trợ |
| query rỗng | 400 | Nấc kiểm tra đầu tiên |
| `Title` | 400 | Tên trường phân biệt hoa thường |
| `book(id: 3)` | 400 | Bản parser này chỉ nhận `books { ... }` |
| `GET /graphql` | 405 | Chỉ ánh xạ POST |
| POST không có Content-Type JSON | 415 | ASP.NET Core không bind body JSON |

## Giới hạn của bản học tập

Regex chỉ hiểu truy vấn đơn giản `books { field ... }`. Argument, variable, mutation, alias, truy vấn lồng và cú pháp GraphQL tổng quát chưa được thực thi; tài liệu giới thiệu các phần đó như kỹ thuật/luyện tập mở rộng. Trong ứng dụng thật nên dùng thư viện GraphQL có parser và kiểm tra SDL chuẩn.


### Ghi nhận B2

Dữ liệu mẫu: record Book ánh xạ id, title, author, year, genre; API khởi tạo năm sách trong bộ nhớ. SDL mô tả hợp đồng dữ liệu.

### Ghi nhận B3

Điểm cuối: GET / giới thiệu BookGraphqlApi; POST /graphql nhận GraphqlRequest có khóa query. API chạy cổng 5200.

### Ghi nhận B4

Phân tích truy vấn: ParseBookFields chuẩn hóa khoảng trắng, Regex lấy phần books { ... }, rồi tách tên trường.

### Ghi nhận B5

Kiểm tra: query rỗng, sai mẫu và trường ngoài danh sách hỗ trợ bị từ chối. Trường price trả HTTP 400.

### Ghi nhận B6

Resolver: ShapeBook ánh xạ tên trường sang thuộc tính Book và chỉ thêm các trường được yêu cầu vào Dictionary.

### Ghi nhận B7

Phản hồi: truy vấn hợp lệ trả data; truy vấn lỗi trả errors và HTTP 400. HasErrors không xuất hiện trong JSON.

### Ghi nhận B8

Máy khách và minh chứng: client chạy ba truy vấn; requests.http có 8 ca. Ảnh smoke check nằm ở mục Kết quả chạy.
