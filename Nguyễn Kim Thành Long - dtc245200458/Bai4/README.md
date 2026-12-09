# Bài thực hành số 4: REST và GraphQL (.NET 10)

- **Sinh viên:** Nguyễn Kim Thành Long
- **Mã sinh viên:** `dtc245200458`
- **Lớp:** CNTT K23D

---

## 1. Cấu trúc thư mục

- `BookGraphql/` — Dự án 1: `BookGraphqlApi` (cổng `5200`) và `BookGraphql.Client`, kèm tệp `requests.http`.
- `EduSubmit/` — Dự án 2: `GraphqlSubmissionSystem` (`Submission.GraphqlApi` cổng `5000` và `Submission.GraphqlClient`), kèm `SimpleGraphqlExecutor`, bài tập mở rộng `maxPoints` (BT1), đo kích thước byte REST vs GraphQL và tệp `requests.http`.
- `anh/` — Thư mục chứa ảnh minh chứng thực nghiệm.

---

## 2. Minh chứng triển khai & kiểm thử (BookGraphql & EduSubmit)

### 2.1. Dự án `BookGraphql` (Cổng 5200)

- **Khởi tạo và build solution `BookGraphql`:**

  ![Build BookGraphql](anh/book-b1-build.png)

- **Kiểm tra điểm cuối `GET /` tại cổng 5200:**

  ![GET / cổng 5200](anh/book-b3-get-root.png)

- **Kiểm thử `requests.http` (trả về 200 OK và 400 Bad Request):**

  ![requests.http trả 200 và 400](anh/book-b7-requests.png)

- **Chạy thực nghiệm 2 terminal (`BookGraphql.Api` và `BookGraphql.Client`):**

  ![Chạy 2 terminal BookGraphql.Api và Client](anh/book-b8-client.png)

- **Chạy phá thử `BookGraphql`:**

  ![Chạy phá thử BookGraphql](anh/book-phathu.png)

### 2.2. Dự án `EduSubmit` (Cổng 5000)

- **Khởi tạo và build solution `GraphqlSubmissionSystem`:**

  ![Build GraphqlSubmissionSystem](anh/edu-b1-build.png)

- **Kiểm thử trường tính toán `submissionCount` và Bài tập 1 mở rộng `maxPoints`:**

  ![Truy vấn submissionCount và BT1 maxPoints](anh/edu-b5-resolver-bt1.png)

- **Chạy `Submission.GraphqlClient` và kết quả đo byte REST vs GraphQL:**

  ![Chạy Client EduSubmit và kết quả đo byte REST vs GraphQL](anh/edu-b7-client-byte.png)

- **Chạy phá thử `EduSubmit` (8 ca kiểm thử):**

  ![Chạy phá thử EduSubmit](anh/edu-b8-phathu.png)

- **Lịch sử commit và Pull Request:**

  ![Lịch sử commit và PR](anh/git-log-pr.png)

---

## 3. Thiết kế & Giải thích

### 3.1. Trả lời 5 câu hỏi thiết kế GraphQL cho `EduSubmit`

1. **Tại sao `EduSubmit` cần GraphQL khi đã có REST (`GET /api/assignments`)?**
   - Endpoint REST `GET /api/assignments` luôn trả về toàn bộ cấu trúc của từng bài tập (bao gồm `description`, `maxPoints`, và cả mảng `submissions` chi tiết). Khi màn hình danh sách của sinh viên chỉ cần `id`, `title`, `isOpen`, REST gây **over-fetching** (dư thừa dữ liệu). Ngược lại, khi màn hình giảng viên cần số lượng bài đã nộp (`submissionCount`), REST buộc client phải tải toàn bộ mảng `submissions` về tự đếm hoặc gọi thêm endpoint phụ (**under-fetching**). GraphQL giải quyết cả hai bằng một truy vấn duy nhất lấy đúng trường cần thiết.

2. **Vì sao tách `SimpleGraphqlExecutor` thành lớp riêng thay vì viết thẳng trong `Program.cs`?**
   - Tách `SimpleGraphqlExecutor` ra tệp riêng giúp tuân thủ nguyên lý đơn trách nhiệm (SRP): `Program.cs` chỉ làm nhiệm vụ cấu hình HTTP routing và khởi tạo dữ liệu, còn logic phân tích truy vấn, kiểm tra hợp lệ 4 nấc và định hình dữ liệu (`ShapeAssignment`) nằm gọn trong một lớp độc lập, dễ bảo trì và dễ viết unit test.

3. **Vì sao dùng `StringComparer.Ordinal` cho `HashSet<string>` và `Distinct(...)`?**
   - Tên trường trong GraphQL phân biệt chữ hoa và chữ thường (`title` khác `Title`). Dùng `StringComparer.Ordinal` đảm bảo so sánh chính xác từng ký tự theo mã Unicode, không bị ảnh hưởng bởi thiết lập ngôn ngữ/vùng miền (Culture) của hệ điều hành và đạt hiệu năng cao nhất.

4. **Vì sao `submissionCount` được tính động trong `ShapeAssignment` thay vì lưu cứng một thuộc tính trong `Assignment`?**
   - Tính động `assignment.Submissions.Count` đảm bảo **Single Source of Truth**: khi danh sách `Submissions` có thêm lượt nộp mới, `submissionCount` luôn khớp tuyệt đối mà không lo lỗi đồng bộ dữ liệu dư thừa.

5. **Mở rộng `maxPoints` (Bài tập 1) cần sửa những chỗ nào và cho thấy tính chất gì của GraphQL?**
   - Chỉ cần: (1) thêm `int MaxPoints` vào `record Assignment`, (2) thêm `"maxPoints"` vào `SupportedFields` và (3) thêm nhánh `"maxPoints" => assignment.MaxPoints` trong `ShapeAssignment`. Các client cũ không yêu cầu `maxPoints` vẫn hoạt động bình thường mà không bị thay đổi payload — thể hiện khả năng **tiến hóa lược đồ tương thích ngược (backward-compatible schema evolution)** của GraphQL.

### 3.2. Lý do dùng `Dictionary<string, object?>` ở máy chủ và `JsonElement` ở máy khách

- **Ở máy chủ (`Dictionary<string, object?>`):** Kết quả trả về của GraphQL có hình dạng (shape) thay đổi linh hoạt theo danh sách trường mà client yêu cầu tại thời điểm chạy, nên không thể dùng một `record` hay DTO cố định. `Dictionary<string, object?>` cho phép `System.Text.Json` serialize ra một JSON object chỉ chứa đúng các khóa được chọn.
- **Ở máy khách (`JsonElement`):** Vì mỗi câu truy vấn trả về cấu trúc JSON khác nhau, client dùng `JsonElement? Data` để đọc/serialize linh hoạt dữ liệu nhận được mà không phải khai báo nhiều lớp model cho từng truy vấn, đồng thời luôn kiểm tra mã trạng thái HTTP (`IsSuccessStatusCode`) trước khi xử lý `Data`.

### 3.3. Khi nào `EduSubmit` nên dùng REST và khi nào nên dùng GraphQL?

| Tiêu chí | Dùng REST | Dùng GraphQL |
|---|---|---|
| **Tình huống phù hợp trong `EduSubmit`** | Nộp bài (`POST /api/submissions` kèm upload tệp), cập nhật trạng thái chấm bài (`PUT/PATCH`), tải tệp bài nộp, kiểm tra sức khỏe dịch vụ (`GET /`). | Màn hình danh sách bài tập cho sinh viên (chỉ cần `id, title, isOpen`), bảng điều khiển giảng viên (cần `id, title, dueDate, submissionCount`), ứng dụng di động cần tiết kiệm băng thông. |
| **Ưu điểm nổi bật** | Tận dụng tốt HTTP caching theo URL, mã trạng thái chuẩn, dễ xử lý multipart/binary upload. | Tránh over-fetching và under-fetching, giảm kích thước payload, client chủ động chọn dữ liệu. |

---

## 4. Lời giải viết tay 3 truy vấn PI 4.2

- **Truy vấn A (Lọc danh sách sách theo thể loại `"Web"`):**
  ```graphql
  query {
    books(genre: "Web") {
      title
    }
  }
  ```

- **Truy vấn B (Truy vấn có tên và biến `$id`):**
  ```graphql
  query ChiTiet($id: ID!) {
    book(id: $id) {
      title
      author
      year
    }
  }
  ```
  Kèm `variables`:
  ```json
  {
    "id": 3
  }
  ```

- **Truy vấn C (Mutation thêm sách mới):**
  ```graphql
  mutation {
    addBook(title: "Clean Architecture", author: "Robert C. Martin") {
      id
      title
    }
  }
  ```

---

## 5. Kết quả chạy thật & Đo lường hiệu năng

### 5.1. Đầu ra thực tế của `BookGraphql.Client` (`http://localhost:5200`)

```text
Ket noi toi BookGraphqlApi tai: http://localhost:5200
============================================================

[1. Truy van rut gon (id, title)]
HTTP Status: 200 OK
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
      "title": "Clean Architecture"
    },
    {
      "id": 4,
      "title": "Distributed Systems"
    },
    {
      "id": 5,
      "title": "ASP.NET Core in Action"
    }
  ]
}

[2. Truy van day du (id, title, author, year, genre)]
HTTP Status: 200 OK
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
      "title": "Clean Architecture",
      "author": "Robert C. Martin",
      "year": 2017,
      "genre": "Architecture"
    },
    {
      "id": 4,
      "title": "Distributed Systems",
      "author": "Maarten van Steen",
      "year": 2023,
      "genre": "Distributed"
    },
    {
      "id": 5,
      "title": "ASP.NET Core in Action",
      "author": "Andrew Lock",
      "year": 2023,
      "genre": "Web"
    }
  ]
}

[3. Truy van loi (id, price)]
HTTP Status: 400 BadRequest
Errors: Truong khong ho tro: price. Cac truong ho tro: id, title, author, year, genre
```

### 5.2. Đầu ra thực tế của `Submission.GraphqlClient` & Đo kích thước byte (`http://localhost:5000`)

```text
Ket noi toi Submission.GraphqlApi tai: http://localhost:5000
=================================================================

[1. Danh sach gon cho sinh vien (id, title, isOpen)]
HTTP Status: 200 OK (189 bytes)
{
  "assignments": [
    {
      "id": 1,
      "title": "Bai tap REST API",
      "isOpen": true
    },
    {
      "id": 2,
      "title": "Bai tap SignalR",
      "isOpen": true
    },
    {
      "id": 3,
      "title": "Bai tap GraphQL",
      "isOpen": false
    }
  ]
}

[2. Bang dieu khien giang vien (id, title, dueDate, submissionCount)]
HTTP Status: 200 OK (275 bytes)
{
  "assignments": [
    {
      "id": 1,
      "title": "Bai tap REST API",
      "dueDate": "2026-03-15",
      "submissionCount": 2
    },
    {
      "id": 2,
      "title": "Bai tap SignalR",
      "dueDate": "2026-03-22",
      "submissionCount": 1
    },
    {
      "id": 3,
      "title": "Bai tap GraphQL",
      "dueDate": "2026-03-29",
      "submissionCount": 0
    }
  ]
}

[3. Kiem thu BT1 (id, title, maxPoints)]
HTTP Status: 200 OK (191 bytes)
{
  "assignments": [
    {
      "id": 1,
      "title": "Bai tap REST API",
      "maxPoints": 10
    },
    {
      "id": 2,
      "title": "Bai tap SignalR",
      "maxPoints": 10
    },
    {
      "id": 3,
      "title": "Bai tap GraphQL",
      "maxPoints": 15
    }
  ]
}

[4. Truy van loi (id, score)]
HTTP Status: 400 BadRequest (141 bytes)
Errors: Truong khong ho tro: score. Cac truong ho tro: id, title, description, dueDate, isOpen, maxPoints, submissionCount

[5. So sanh kich thuoc UTF-8: REST GET /api/assignments vs GraphQL (id, title, isOpen)]
REST (/api/assignments):           618 bytes
GraphQL (id, title, isOpen):       189 bytes
Tiet kiem duoc:                    429 bytes (69.42%)
```

---

## 6. Bảng Phá thử thực nghiệm

### 6.1. Bảng 6 ca phá thử của `BookGraphql`

| Thao tác | Dự đoán | Kết quả thật đã chạy | Giải thích |
|---|---|---|---|
| 1. `POST /graphql` với `query { books { Title } }` (sai hoa thường) | HTTP 400 báo trường `Title` không hỗ trợ | `HTTP 400: {"data":null,"errors":["Truong khong ho tro: Title. Cac truong ho tro: id, title, author, year, genre"]}` | `HashSet` dùng `StringComparer.Ordinal` nên phân biệt hoa thường giữa `Title` và `title`. |
| 2. `POST /graphql` với `query { book(id: 3) { title } }` (chưa hỗ trợ argument) | HTTP 400 báo sai cú pháp truy vấn | `HTTP 400: {"data":null,"errors":["Truy van can co dang: query { books { id title } }."]}` | Regex chỉ khớp mẫu `books { ... }`, không khớp `book(id: 3)`. |
| 3. `POST /graphql` với `{"query": ""}` (truy vấn rỗng) | HTTP 400 báo truy vấn không được rỗng | `HTTP 400: {"data":null,"errors":["Truy van GraphQL khong duoc rong."]}` | Kiểm tra nấc 1 `string.IsNullOrWhiteSpace(query)` chặn ngay từ đầu. |
| 4. `GET http://localhost:5200/graphql` | HTTP 405 Method Not Allowed | `HTTP 405 Method Not Allowed` | Endpoint `/graphql` chỉ ánh xạ `MapPost`, không ánh xạ `MapGet`. |
| 5. `POST /graphql` thiếu header `Content-Type` | HTTP 415 Unsupported Media Type | `HTTP 415 Unsupported Media Type` | Minimal API yêu cầu `application/json` để bind tham số `GraphqlRequest`. |
| 6. Tắt server cổng 5200 rồi chạy `BookGraphql.Client` | Client bắt ngoại lệ `HttpRequestException` | `Loi ket noi (HttpRequestException): No connection could be made because the target machine actively refused it. (localhost:5200)` | Không có tiến trình lắng nghe tại `localhost:5200` nên kết nối TCP bị từ chối. |

### 6.2. Bảng 8 ca phá thử của `EduSubmit`

| Thao tác | Dự đoán | Kết quả thật đã chạy | Giải thích |
|---|---|---|---|
| 1. `POST /graphql` với `query { assignments { Title } }` | HTTP 400 báo trường `Title` không hỗ trợ | `HTTP 400: {"data":null,"errors":["Truong khong ho tro: Title. Cac truong ho tro: id, title, description, dueDate, isOpen, maxPoints, submissionCount"]}` | `SupportedFields` dùng `StringComparer.Ordinal` nên phân biệt hoa thường. |
| 2. `POST /graphql` với truy vấn lồng `query { assignments { id submissions { status } } }` | HTTP 400 báo sai cú pháp | `HTTP 400: {"data":null,"errors":["Truy van can co dang: query { assignments { id title } }."]}` | `SimpleGraphqlExecutor` chỉ hỗ trợ danh sách trường phẳng trong `assignments { ... }`, chưa hỗ trợ object lồng nhau. |
| 3. `POST /graphql` với `query { assignment(id: 1) { title } }` | HTTP 400 báo sai cú pháp | `HTTP 400: {"data":null,"errors":["Truy van can co dang: query { assignments { id title } }."]}` | Regex không khớp `assignment(id: 1)` vì chỉ hỗ trợ trường gốc `assignments`. |
| 4. `POST /graphql` với trùng trường `query { assignments { id id title } }` | HTTP 200 OK và tự loại bỏ trường trùng | `HTTP 200: {"data":{"assignments":[{"id":1,"title":"Bai tap REST API"},{"id":2,"title":"Bai tap SignalR"},{"id":3,"title":"Bai tap GraphQL"}]},"errors":null}` | `Distinct(StringComparer.Ordinal)` tự động khử trùng lặp tên trường trước khi shape dữ liệu. |
| 5. `POST /graphql` với chuỗi vô nghĩa `{"query": "banana"}` | HTTP 400 báo sai cú pháp | `HTTP 400: {"data":null,"errors":["Truy van can co dang: query { assignments { id title } }."]}` | Không khớp mẫu Regex ở nấc 2 nên bị từ chối với lỗi cú pháp. |
| 6. `POST /graphql` thiếu header `Content-Type` | HTTP 415 Unsupported Media Type | `HTTP 415 Unsupported Media Type` | Minimal API từ chối request body không khai báo `Content-Type: application/json`. |
| 7. `GET /graphql?query=...` | HTTP 405 Method Not Allowed | `HTTP 405 Method Not Allowed` | `/graphql` chỉ hỗ trợ phương thức `POST`. |
| 8. `POST /graphql` với thân JSON sai khóa `{"q": "query { assignments { id title } }"}` | HTTP 400 báo truy vấn không được rỗng | `HTTP 400: {"data":null,"errors":["Truy van GraphQL khong duoc rong."]}` | `GraphqlRequest.Query` nhận giá trị `null` do không có khóa `query`, kích hoạt kiểm tra nấc 1. |
