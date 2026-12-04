# Bài 4 - BookGraphql

Họ tên: Lê Nguyễn Ngọc Ánh. MSSV: dtc245200405. Lớp: CNTTK23D.

## Chạy chương trình

Mở terminal tại thư mục `BookGraphql`. Cần .NET SDK 10, không cần gói NuGet ngoài.

```powershell
dotnet restore BookGraphql.slnx -p:NuGetAudit=false
dotnet build BookGraphql.slnx --no-restore
dotnet run --project src/BookGraphql.Api --no-restore --urls http://localhost:5200
```

Giữ API chạy. Mở terminal thứ hai tại cùng thư mục:

```powershell
dotnet run --project src/BookGraphql.Client --no-restore -- http://localhost:5200
```

Mở `requests.http` trong VS Code có REST Client, bấm Send Request cho từng khối.

## Thiết kế

1. Trường cần lấy: màn hình gọn lấy `id, title`; màn hình đầy đủ lấy `id, title, author, year, genre`.
2. Kiểu dữ liệu: `Book(int Id, string Title, string Author, int Year, string Genre)`; dữ liệu gồm năm cuốn sách trong bộ nhớ.
3. Điểm vào: `Query.books`, gửi JSON `{ "query": "..." }` tới `POST /graphql`.
4. Resolver: `ShapeBook` ánh xạ từng tên trường sang thuộc tính của sách và chỉ thêm trường được hỏi vào Dictionary.
5. Lỗi: query rỗng, sai dạng hoặc có trường ngoài danh sách hỗ trợ trả `400` và `errors`; hợp lệ trả `200` và `data`.

Lược đồ đối chiếu:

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

## Giải thích

- `Dictionary<string, object?>` cho phép tạo JSON có tập khóa thay đổi theo truy vấn. Trường không được chọn sẽ không xuất hiện, thay vì xuất hiện với giá trị null.
- Client dùng `JsonElement` vì `data` có hình dạng khác nhau tùy truy vấn. Client kiểm tra mã HTTP và `errors` trước khi dùng `data`, bắt lỗi kết nối khi máy chủ tắt.
- REST phù hợp với thao tác rõ ràng như tạo bài tập, nộp bài và đọc trạng thái. GraphQL phù hợp với màn hình cần chọn trường hoặc tổng hợp dữ liệu. EduSubmit có thể dùng cả hai.
- Đây là bộ thực thi học tập bằng Regex như bài giảng, chưa phải GraphQL đầy đủ: chưa hỗ trợ truy vấn lồng, argument, variable, alias hay mutation. Regex có thể bỏ qua trường gốc khác; kết quả đó được ghi trong bảng phá thử EduSubmit.
- `[JsonIgnore]` loại `HasErrors` khỏi JSON; đây là thuộc tính tiện ích nội bộ, phản hồi chỉ có `data` và `errors`.

## Kết quả chạy

Build thành công: 0 cảnh báo, 0 lỗi. Kết quả Console Client chạy thực tế:

```text
Truy van rut gon
HTTP 200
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
      "title": "Learning Web Design"
    }
  ]
}

Truy van day du
HTTP 200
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
      "author": "Andrew Hunt, David Thomas",
      "year": 1999,
      "genre": "Programming"
    },
    {
      "id": 5,
      "title": "Learning Web Design",
      "author": "Jennifer Niederst Robbins",
      "year": 2018,
      "genre": "Web"
    }
  ]
}

Truy van loi - truong khong ho tro
HTTP 400
Loi 400: Truong khong ho tro: price. Cac truong ho tro: id, title, author, year, genre.
```

## Phá thử

Dự đoán được ghi trước khi thực hiện kiểm thử. Kết quả dưới đây được đối chiếu bằng request và Client chạy thực tế.

| Thao tác | Dự đoán trước khi chạy | Kết quả thực tế | Giải thích |
| --- | --- | --- | --- |
| Sai hoa thường: `{"query": "{ books { Title } }"}` | HTTP 400. Tên trường phân biệt hoa thường. | HTTP 400; Truong khong ho tro: Title. Cac truong ho tro: id, title, author, year, genre. | Tên trường phân biệt hoa thường. |
| Argument chưa hỗ trợ: `{"query": "{ book(id: 3) { title } }"}` | HTTP 400. Bản Regex chỉ hỗ trợ books với tập chọn phẳng. | HTTP 400; Truy van can co dang: query { books { id title } }. | Bản Regex chỉ hỗ trợ books với tập chọn phẳng. |
| Truy vấn rỗng: `{"query": ""}` | HTTP 400. Kiểm tra query rỗng trước khi phân tích. | HTTP 400; Truy van GraphQL khong duoc rong. | Kiểm tra query rỗng trước khi phân tích. |
| Sai method: `GET /graphql?query=test` | HTTP 405. Chỉ đăng ký POST /graphql. | HTTP 405 | Chỉ đăng ký POST /graphql. |
| Thiếu Content-Type: `{"query": "{ books { id } }"}` | HTTP 415. Model binding yêu cầu Content-Type: application/json. | HTTP 415 | Model binding yêu cầu Content-Type: application/json. |
| Tắt máy chủ rồi chạy Client | Báo lỗi kết nối, không sập. | Client in `Khong gui duoc yeu cau` cho ba truy vấn, exit code 0. | Bắt `HttpRequestException` ở mỗi lần gửi. |
