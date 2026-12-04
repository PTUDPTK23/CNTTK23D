# Bài 4 – Các kiểu API phía máy khách: REST và GraphQL (`BookGraphql` & `EduSubmit GraphQL`)

- **Họ và tên:** Tạ Tuấn Anh
- **Mã sinh viên:** DTC245200697
- **Lớp:** CNTT K23D
- **Môn học:** Phát triển ứng dụng phân tán
- **Giảng viên hướng dẫn:** TS. Dương Thu Mây
- **Phạm vi hoàn thành:** Đầy đủ cả 3 phần theo lộ trình 5 tiết:
  - **Phần 1 (PI 4.1):** Lý thuyết, 3 hạn chế REST, cơ chế GraphQL, so sánh 7 tiêu chí & Khung 5 câu hỏi thiết kế.
  - **Phần 2 (PI 4.2):** Thực hành đủ **8 bước `BookGraphql`** + Bài tập luyện tập 3 màn hình.
  - **Phần 3 (PI 4.3):** Áp dụng vào EduSubmit đủ **8 bước `GraphqlSubmissionSystem`** + **BT1 (`maxPoints`)**, **BT3 (đo hiệu năng 10 lần gọi)**, **BT4 (SDL bảng điều khiển GV)**.

---

## 1. Cấu trúc thư mục Bài 4

```text
Bai4/
├── README.md                                  # Nhật ký thực hành BookGraphql (B1–B8), EduSubmit GraphQL (B1–B8 + BT1/BT3/BT4), bảng phá thử và trả lời câu hỏi
├── anh/                                       # Thư mục 11 ảnh minh chứng chạy thật từng bước
│   ├── buoc1-build.png                        # BookGraphql B1: Tạo solution & dotnet build 0 lỗi
│   ├── buoc3-endpoint.png                     # BookGraphql B3: Chạy máy chủ BookGraphql.Api & kiểm tra GET /
│   ├── buoc5-kiemtra.png                      # BookGraphql B5: ExecuteQuery kiểm tra 4 nấc lỗi (400 Bad Request)
│   ├── buoc6-shapebook.png                    # BookGraphql B6: ShapeBook trả đúng tập trường được hỏi
│   ├── buoc7-requests.png                     # BookGraphql B7: GraphqlResponse chuẩn { data, errors } ([JsonIgnore]) & requests.http
│   ├── buoc8-client.png                       # BookGraphql B8: Chạy thật 2 tiến trình BookGraphql.Api & BookGraphql.Client (3 truy vấn)
│   ├── buoc8-phathu.png                       # BookGraphql B8: Kết quả chạy đủ 6 ca phá thử BookGraphql (Slide 41)
│   ├── edusubmit-build.png                    # EduSubmit B1: Tạo solution GraphqlSubmissionSystem & dotnet build 0 lỗi
│   ├── edusubmit-client.png                   # EduSubmit B6–B7 + BT1 + BT3: Chạy Submission.GraphqlClient, đo byte REST/GraphQL & 10 lần gọi
│   ├── edusubmit-requests.png                 # EduSubmit B8: Kiểm thử các ca chính trong GraphqlSubmissionSystem/requests.http
│   └── edusubmit-phathu.png                   # EduSubmit B8: Kết quả chạy đủ 8 ca phá thử Slide 60 + tắt máy chủ (máy khách không sập)
├── BookGraphql/                               # Phần 2: Ví dụ thực hành đầy đủ 8 bước BookGraphql (cổng 5100/5200)
│   ├── .gitignore                             # Bỏ qua bin/, obj/ trước khi đưa vào Git
│   ├── BookGraphql.slnx                       # Solution gom 2 project Api và Client
│   ├── schema.graphql                         # Hợp đồng lược đồ SDL (type Book & type Query)
│   ├── requests.http                          # 10 ca kiểm thử REST Client (GET /, 3 truy vấn hợp lệ, 6 ca lỗi/phá thử)
│   └── src/
│       ├── BookGraphql.Api/                   # Máy chủ Minimal API – 1 điểm cuối duy nhất POST /graphql
│       └── BookGraphql.Client/                # Máy khách Console – HttpClient + JsonElement gửi 3 truy vấn
└── GraphqlSubmissionSystem/                   # Phần 3: Hệ thống EduSubmit GraphQL (cổng 5000, đủ 8 bước + BT1/BT3)
    ├── .gitignore                             # Bỏ qua bin/, obj/ trước khi đưa vào Git
    ├── GraphqlSubmissionSystem.slnx           # Solution gom Submission.GraphqlApi và Submission.GraphqlClient
    ├── requests.http                          # 15 ca kiểm thử REST Client (GET /, REST, 3 GraphQL hợp lệ + BT1, 10 ca lỗi/phá thử)
    └── src/
        ├── Submission.GraphqlApi/             # Program.cs + lớp riêng SimpleGraphqlExecutor.cs (có submissionCount & maxPoints)
        └── Submission.GraphqlClient/          # Máy khách Console: 2 màn hình, BT1 maxPoints, lỗi score, đo byte REST/GraphQL & BT3
```

---

## 2. Phần 1 – Lý thuyết nền tảng & Khung thiết kế GraphQL (Slide 1–29)

### 2.1. Ba hạn chế của REST và Thử thách màn hình chi tiết lượt nộp (Slide 9–13)

- **Thử thách (Slide 9–10):** Màn hình chi tiết lượt nộp cần dữ liệu từ 4 khối tài nguyên độc lập (`/api/assignments/2`, `/api/users/SV001`, `/api/submissions/{id}`, `/api/submissions/{id}/result`).
  - **Đáp án đúng:** **C – 4 lần** (với REST thuần, mỗi khối là một tài nguyên, một URI riêng).
  - **Tổng thời gian chờ tuần tự:** nếu mỗi lượt đi–về (*round trip*) mất `100 ms` thì 4 lần gọi tuần tự tốn `4 × 100 ms ≈ 400 ms` (trong khi GraphQL gộp thành **1 truy vấn lồng**, chỉ tốn `1 lượt ≈ 100 ms`).

| # | Hạn chế của REST | Bản chất | Ví dụ cụ thể trên EduSubmit |
|:-:|------------------|----------|------------------------------|
| **1** | **Truy xuất thừa (*Over-fetching*)** | Máy chủ quyết định hình dạng dữ liệu cố định cho từng URL; máy khách nhận nhiều trường hơn màn hình cần, gây tốn băng thông và pin điện thoại. | Màn hình danh sách trên điện thoại chỉ cần 3 trường (`id`, `title`, `isOpen`), nhưng `GET /api/assignments` trả về đủ cả 7 trường gồm `description`, `dueDate` và mảng `submissions` (đo thật: **596 byte** so với **207 byte** của GraphQL – tiết kiệm ~65%). |
| **2** | **Truy xuất thiếu (*Under-fetching*)** | Một màn hình cần dữ liệu từ nhiều tài nguyên liên quan nên phải gọi nhiều điểm cuối khác nhau rồi tự ghép ở máy khách. | Màn hình chi tiết lượt nộp cần 4 tài nguyên (bài tập, sinh viên, lượt nộp, điểm) nên phải gọi **4 lần REST** tuần tự (~400 ms). |
| **3** | **Phình điểm cuối (*Endpoint bloat*)** | Mỗi màn hình mới hoặc tổ hợp dữ liệu mới lại buộc nhóm máy chủ viết thêm một URL riêng, làm tài liệu API dày lên và khó bảo trì. | Từ `/api/assignments` ban đầu phải đẻ thêm `/api/assignments/summary`, `/api/assignments?fields=...`, `/api/assignments/dashboard`, `/api/v2/assignments`, `/api/submission-detail/{id}`. |

---

### 2.2. Cơ chế GraphQL, Kiểm tra SDL và Đường đi 5 bước của một truy vấn (Slide 14–20)

- **Bốn đặc trưng cốt lõi của GraphQL:**
  1. **Một điểm cuối duy nhất:** thường là `POST /graphql` cho mọi truy vấn.
  2. **Máy khách chọn trường:** hình dạng JSON trả về khớp đúng với hình dạng truy vấn.
  3. **Có lược đồ kiểu chặt (*Schema* / SDL):** sai tên trường, sai kiểu bị từ chối ở bước kiểm tra trước khi chạm vào dữ liệu.
  4. **Vẫn chạy trên HTTP:** mô hình yêu cầu–phản hồi (Bài 1), thân JSON `{ "query": "...", "variables": { ... } }`, phản hồi `{ "data": ..., "errors": ... }`.
- **Ba loại thao tác:** `query` (đọc dữ liệu – giống `GET`), `mutation` (thay đổi dữ liệu – giống `POST/PUT/DELETE`), `subscription` (nhận cập nhật đẩy về – giống SignalR ở Bài 3).

- **Kiểm tra SDL (Slide 17) – `[String]!` và `[String!]` khác nhau thế nào?**
  - `[String]!`: **Danh sách không được `null`** (luôn trả về mảng, có thể là `[]`), nhưng **từng phần tử bên trong có thể `null`** (ví dụ `["A", null, "B"]` hợp lệ, còn `null` thì không).
  - `[String!]`: **Danh sách có thể `null`**, nhưng **nếu danh sách tồn tại thì mọi phần tử bên trong không được `null`** (ví dụ `null` hoặc `["A", "B"]` hợp lệ, còn `["A", null]` thì không).
  - `[String!]!`: **Cả danh sách lẫn từng phần tử bên trong đều không được `null`** (có thể là mảng rỗng `[]`).

- **Đường đi 5 bước của một truy vấn (Slide 19):**
  `1. Nhận (POST /graphql)` → `2. Phân tích cú pháp (Văn bản → cây trường)` → `3. Kiểm tra (Đối chiếu lược đồ)` → `4. Thực thi (Gọi resolver cho từng trường)` → `5. Trả về ({ data } hoặc { errors })`.
  - **Kiểm tra (Slide 19):** Trong ví dụ quán ăn tự chọn, **Bước 4 – Thực thi (gọi resolver cho từng trường)** tương ứng với **"đầu bếp phụ trách nấu từng món"**.

---

### 2.3. So sánh REST và GraphQL trên 7 tiêu chí & Thử thách chọn công nghệ (Slide 21–25)

| Tiêu chí | REST | GraphQL |
|----------|------|---------|
| **Điểm cuối** | Nhiều, mỗi điểm cuối gắn một tài nguyên | Một điểm cuối duy nhất (`/graphql`) cho mọi truy vấn |
| **Hình dạng dữ liệu** | Máy chủ quyết định cố định cho từng URL | Máy khách tự chỉ định trường trong truy vấn |
| **Quan hệ tài nguyên** | Gọi nhiều điểm cuối hoặc `?include=` | Lồng trực tiếp trong một truy vấn |
| **Phiên bản API** | `/v2/` hoặc tham số phiên bản | Thêm trường mới, đánh dấu trường cũ `@deprecated` |
| **Bộ nhớ đệm HTTP** | Tận dụng sẵn `ETag`, `Cache-Control`, CDN theo URL `GET` | Hầu hết dùng `POST`, cần đệm phía máy khách (Apollo, Relay) |
| **Công cụ kiểm thử** | `curl`, tệp `.http`, Postman, Swagger | GraphiQL, Nitro, Apollo Studio, tệp `.http` |
| **Đường cong học tập** | Thấp, quen thuộc với chuẩn web | Cao hơn: cần học SDL, truy vấn, resolver, tư duy lược đồ |

- **Kiểm tra (Slide 21) – Chọn 2 tiêu chí REST thắng và 2 tiêu chí GraphQL thắng trên EduSubmit:**
  - **REST thắng:**
    1. *Bộ nhớ đệm HTTP:* Danh sách đề bài ít thay đổi có thể đệm trực tiếp ở trình duyệt/CDN qua `GET /api/assignments` với `ETag`/`Cache-Control`.
    2. *Đường cong học tập & Hợp đồng thao tác cốt lõi:* Các thao tác tạo bài tập, nộp bài (`POST` → `201 Created + Location`) hoặc tải tệp bài nộp `.zip` rõ ràng, đơn giản, không cần định nghĩa lược đồ phức tạp.
  - **GraphQL thắng:**
    1. *Hình dạng dữ liệu:* Cùng endpoint `/graphql`, ứng dụng điện thoại sinh viên chỉ lấy `id, title, isOpen` (207 byte), còn trang giảng viên lấy thêm `dueDate, submissionCount` mà không cần thêm URL mới.
    2. *Quan hệ tài nguyên:* Màn hình chi tiết lượt nộp hoặc bảng điều khiển giảng viên lấy dữ liệu lồng (`assignment` → `submissions`, `student`) chỉ trong **1 lượt đi–về**.

- **Cái giá của sự linh hoạt (Slide 22):**
  - **Vấn đề `N+1`:** Lấy `N` bài tập (1 truy vấn CSDL) rồi resolver gọi thêm `N` truy vấn lấy lượt nộp của từng bài → tổng `N + 1` lần gọi CSDL. Khắc phục bằng **DataLoader** (gom thành 1 câu `WHERE AssignmentId IN (1, 2, 3)` → tổng 2 lần).
  - **Bảo vệ máy chủ:** Cần giới hạn độ sâu (*depth limit*), độ phức tạp (*complexity limit*) và thời gian thực thi (*timeout*) để tránh truy vấn lồng quá sâu làm nghẽn máy chủ.

- **Đáp án Thử thách 4 tình huống (Slide 24–25):**
  - **A – API công khai cho đối tác tra cứu danh sách môn học → Chọn REST:** Bên thứ ba cần hợp đồng đơn giản, dễ viết tài liệu, dữ liệu ít thay đổi nên tận dụng tốt bộ nhớ đệm HTTP/CDN.
  - **B – Ứng dụng di động sinh viên (12 màn hình, mỗi màn hình ghép 3–5 tài nguyên) → Chọn GraphQL:** Nhiều màn hình với nhiều tổ hợp dữ liệu khác nhau trên mạng di động hạn chế băng thông → giảm truy xuất thừa và giảm lượt đi–về.
  - **C – Dịch vụ nhận tệp bài nộp (`zip 20 MB`) → Chọn REST:** Tải tệp là thao tác cố định (`POST multipart/form-data`), không có nhu cầu "chọn trường".
  - **D – Bảng điều khiển giảng viên (lượt nộp, tỉ lệ chấm, sinh viên trễ hạn) → Chọn GraphQL:** Màn hình tổng hợp dữ liệu từ nhiều quan hệ, giao diện thường xuyên thay đổi theo nhu cầu thống kê.
  - **Kết luận cho EduSubmit (Slide 23 & 64):** **Không bỏ REST, mà kết hợp cả hai.** Dùng **REST** cho các thao tác cốt lõi (tạo bài tập, nộp bài, tải tệp, đọc trạng thái một tài nguyên có đệm HTTP), dùng **GraphQL** cho các màn hình đọc tổng hợp nhiều biến thể dữ liệu (danh sách gọn cho di động, bảng điều khiển giảng viên), và dùng **SignalR** (Bài 3) cho đẩy trạng thái tức thời.

---

### 2.4. Khung 5 câu hỏi thiết kế GraphQL (Slide 28 & 52)

| # | Câu hỏi thiết kế | Áp dụng cho `BookGraphql` (Phần 2) | Áp dụng cho `EduSubmit` (Tham khảo Slide 52) |
|:-:|------------------|------------------------------------|---------------------------------------------|
| **①** | **Màn hình cần trường nào?** | Màn hình danh sách gọn: `id, title`. Màn hình chi tiết sách: `id, title, author, year, genre`. | Danh sách SV: `id, title, isOpen`. Bảng điều khiển GV: `id, title, dueDate, submissionCount`. |
| **②** | **Kiểu và quan hệ là gì?** | SDL `type Book { id: ID! title: String! author: String! year: Int genre: String }`. | `Assignment { id, title, description, dueDate, isOpen, submissionCount }`; 1 `Assignment` có nhiều `Submission`. |
| **③** | **Điểm vào ở đâu?** | `type Query { books: [Book!]! }` qua một điểm cuối duy nhất `POST /graphql`. | `Query.assignments` qua điểm cuối `POST /graphql`. |
| **④** | **Resolver lấy dữ liệu từ đâu?** | Hàm `ShapeBook` ánh xạ trực tiếp 5 thuộc tính từ `List<Book>` lưu trong bộ nhớ. | 5 trường đọc từ thuộc tính của `Assignment` (`dueDate` định dạng `yyyy-MM-dd`); `submissionCount` là **trường tính ra** (`Submissions.Count`). |
| **⑤** | **Lỗi và giới hạn?** | Truy vấn rỗng, sai dạng `books { ... }`, hoặc chứa trường ngoài lược đồ → `400 Bad Request` kèm `{ "data": null, "errors": [...] }`; hợp lệ → `200 OK` kèm `{ "data": { "books": [...] }, "errors": null }`. | Truy vấn rỗng, sai dạng, trường không hỗ trợ → `400 + errors`; hợp lệ → `200 + data`. |

---

## 3. Phần 2 – Nhật ký thực hành đầy đủ 8 bước `BookGraphql` (Slide 30–49)

### 3.1. Tổng quan lộ trình 8 bước đã thực hiện (Slide 31)

| Bước | Việc đã làm | Gắn với câu hỏi | Tệp chính | Kết quả kiểm chứng |
|:----:|-------------|:---------------:|-----------|--------------------|
| **1** | Tạo solution `BookGraphql`, 2 project (`Api`, `Client`), `.gitignore` | – | `BookGraphql.slnx`, `.gitignore` | `Build succeeded, 0 Warning(s), 0 Error(s)` |
| **2** | Viết lược đồ SDL `schema.graphql` ↔ `record Book` + 5 cuốn sách mẫu | ② Kiểu | `schema.graphql`, `Api/Program.cs` | 5 cuốn sách trong bộ nhớ khớp lược đồ SDL |
| **3** | Tạo điểm cuối `GET /` và `POST /graphql` + `record GraphqlRequest` | ③ Điểm vào | `Api/Program.cs` | `GET /` → `200 {"service":"BookGraphqlApi","graphqlEndpoint":"/graphql"}` |
| **4** | Viết hàm `ParseBookFields` dùng Regex đọc danh sách trường | ① Trường | `Api/Program.cs` | Chuẩn hóa chuỗi và tách đúng danh sách trường không trùng |
| **5** | Viết hàm `ExecuteQuery` kiểm tra 4 nấc | ⑤ Lỗi | `Api/Program.cs` | Rỗng / sai dạng / trường lạ → `400 + errors` |
| **6** | Viết hàm `ShapeBook` – bộ phân giải mức đối tượng bằng `Dictionary` | ④ Resolver | `Api/Program.cs` | Chỉ trả về đúng các khóa được hỏi, không có khóa thừa |
| **7** | Hoàn thiện `GraphqlResponse` (`[JsonIgnore] HasErrors`) & thử `requests.http` | ⑤ Lỗi | `Api/Program.cs`, `requests.http` | JSON chuẩn `{ "data", "errors" }` không lộ `hasErrors` |
| **8** | Viết `BookGraphql.Client` (3 truy vấn + `JsonElement`), mở rộng `requests.http` (10 ca) & chạy 6 ca phá thử | ① & ⑤ | `Client/Program.cs`, `requests.http`, `README.md` | 3 khối kết quả thật từ 1 URL + bảng phá thử 4 cột đủ 6 dòng |

---

### Bước 1: Tạo solution `BookGraphql`, 2 project (`BookGraphql.Api`, `BookGraphql.Client`) và `.gitignore` (Slide 32)

#### Các lệnh đã thực hiện:
```powershell
mkdir BookGraphql; cd BookGraphql
dotnet new sln -n BookGraphql
dotnet new web -n BookGraphql.Api -o src/BookGraphql.Api
dotnet new console -n BookGraphql.Client -o src/BookGraphql.Client
dotnet sln add src/BookGraphql.Api/BookGraphql.Api.csproj
dotnet sln add src/BookGraphql.Client/BookGraphql.Client.csproj
dotnet new gitignore
dotnet build
```

#### Ảnh kết quả Bước 1:
![Bước 1 - Tạo solution và Build BookGraphql](anh/buoc1-build.png)

- **Thấy:** Thư mục `src/` có đủ 2 project `BookGraphql.Api` và `BookGraphql.Client`; lệnh `dotnet build` báo `Build succeeded. 0 Warning(s), 0 Error(s)`.
- **Giải thích:** Bản học tập tự viết bộ thực thi GraphQL bằng ASP.NET Core Minimal API (`dotnet new web`) và `HttpClient` (`dotnet new console`) có sẵn trong `.NET 10` nên **không cần cài thêm gói NuGet nào**. Tạo `.gitignore` ngay ở Bước 1 giúp chặn `bin/`, `obj/` trước commit đầu tiên.

---

### Bước 2: Viết lược đồ SDL (`schema.graphql`) khớp `record Book` và 5 cuốn sách mẫu (Slide 33)

#### Hợp đồng SDL trong [`BookGraphql/schema.graphql`](BookGraphql/schema.graphql):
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

#### Cài đặt kiểu dữ liệu C# và 5 cuốn sách mẫu trong [`BookGraphql/src/BookGraphql.Api/Program.cs`](BookGraphql/src/BookGraphql.Api/Program.cs):
```csharp
var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(4, "The Pragmatic Programmer", "Andrew Hunt", 1999, "Programming"),
    new(5, "Refactoring", "Martin Fowler", 2018, "Software Engineering")
};

record Book(int Id, string Title, string Author, int Year, string Genre);
```

#### Bảng ánh xạ SDL ↔ C# (Kiểm tra Slide 33):

| Dòng lược đồ SDL (Hợp đồng – `camelCase`) | Cài đặt C# (`PascalCase`) | Ý nghĩa |
|-------------------------------------------|---------------------------|---------|
| `id: ID!` | `int Id` | Định danh duy nhất, không rỗng (`!`) |
| `title: String!` | `string Title` | Tên sách, chuỗi không rỗng (`!`) |
| `author: String!` | `string Author` | Tác giả, chuỗi không rỗng (`!`) |
| `year: Int` | `int Year` | Năm xuất bản (kiểu số nguyên) |
| `genre: String` | `string Genre` | Thể loại sách |
| `books: [Book!]!` | `List<Book> books` | Danh sách sách không null, phần tử không null |

---

### Bước 3: Mở điểm cuối duy nhất `MapPost("/graphql")` và điểm kiểm tra `MapGet("/")` (Slide 34)

#### Mã nguồn định tuyến trong [`BookGraphql/src/BookGraphql.Api/Program.cs`](BookGraphql/src/BookGraphql.Api/Program.cs):
```csharp
app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = ExecuteQuery(request.Query, books);

    return response.HasErrors
        ? Results.BadRequest(response)
        : Results.Ok(response);
});

record GraphqlRequest(string? Query);
```

#### Ảnh kết quả Bước 3:
![Bước 3 - Khởi động BookGraphql.Api và kiểm tra GET /](anh/buoc3-endpoint.png)

- **Thấy:** Máy chủ khởi động thành công; gọi `GET /` trả về `HTTP/1.1 200 OK` cùng JSON `{"service":"BookGraphqlApi","graphqlEndpoint":"/graphql"}`.
- **Giải thích:** Khác với REST ở Bài 2 (nhiều URL `/api/books`, `/api/books/{id}`...), GraphQL chỉ cần **một tuyến `POST /graphql` duy nhất**. ASP.NET Core tự động giải tuần tự thân JSON `{ "query": "..." }` vào `record GraphqlRequest(string? Query)` (không phân biệt hoa thường tên khóa JSON). Nếu `response.HasErrors` đúng thì trả `400 Bad Request`, ngược lại trả `200 OK`.

---

### Bước 4: `ParseBookFields` dùng Regex trích xuất danh sách tên trường (Slide 35)

#### Mã nguồn trong [`BookGraphql/src/BookGraphql.Api/Program.cs`](BookGraphql/src/BookGraphql.Api/Program.cs):
```csharp
static List<string> ParseBookFields(string query)
{
    var normalized = Regex.Replace(query, @"\s+", " ").Trim();

    var match = Regex.Match(
        normalized,
        @"books\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}",
        RegexOptions.IgnoreCase);

    if (!match.Success)
        return [];

    return match.Groups["fields"].Value
        .Split(' ', StringSplitOptions.RemoveEmptyEntries
                   | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.Ordinal)
        .ToList();
}
```

#### Phân tích từng mảnh của biểu thức chính quy (Kiểm tra Slide 35):

| Mảnh Regex | Ý nghĩa |
|------------|---------|
| `books` | Khớp đúng tên trường gốc `books` (với `RegexOptions.IgnoreCase`). |
| `\s*` | Cho phép 0 hoặc nhiều khoảng trắng sau khi đã gộp mọi xuống dòng/tab bằng `Regex.Replace(query, @"\s+", " ")`. |
| `\{` | Khớp ký tự mở ngoặc nhọn `{` (phải thoát bằng `\`). |
| `(?<fields>...)` | Nhóm đặt tên `"fields"` để lấy ra danh sách tên trường bên trong cặp `{ }`. |
| `[A-Za-z\s]+?` | Chuỗi gồm ít nhất 1 chữ cái hoặc khoảng trắng (khớp tối thiểu `+?`). |
| `\}` | Khớp ký tự đóng ngoặc nhọn `}`. |

- **Ví dụ chạy:** `"query {\n  books {\n    id\n    title\n    id\n  }\n}"` → `normalized` = `"query { books { id title id } }"` → `fields` = `"id title id"` → `.Split(...)` + `.Distinct(StringComparer.Ordinal)` → `["id", "title"]`.
- **Giới hạn có chủ ý của bản học tập:** Regex chỉ hiểu mẫu phẳng `books { ... }`, chưa hỗ trợ truy vấn lồng, `argument` hay `alias` (hệ thống thực tế dùng bộ phân tích cú pháp chuẩn như Hot Chocolate).

---

### Bước 5: `ExecuteQuery` kiểm tra theo 4 nấc (Slide 36)

#### Mã nguồn trong [`BookGraphql/src/BookGraphql.Api/Program.cs`](BookGraphql/src/BookGraphql.Api/Program.cs):
```csharp
static GraphqlResponse ExecuteQuery(string? query, List<Book> books)
{
    // Nấc 1: Kiểm tra truy vấn rỗng
    if (string.IsNullOrWhiteSpace(query))
        return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

    // Nấc 2: Phân tích cú pháp đúng dạng books { ... }
    var requestedFields = ParseBookFields(query);
    if (requestedFields.Count == 0)
        return GraphqlResponse.FromError("Truy van can co dang: query { books { id title } }.");

    // Nấc 3: Đối chiếu lược đồ thu nhỏ (phân biệt chữ hoa – chữ thường bằng Ordinal)
    var supportedFields = new HashSet<string>(StringComparer.Ordinal)
        { "id", "title", "author", "year", "genre" };

    var unsupported = requestedFields
        .Where(f => !supportedFields.Contains(f))
        .ToArray();

    if (unsupported.Length > 0)
        return GraphqlResponse.FromError($"Truong khong ho tro: {string.Join(", ", unsupported)}.");

    // Nấc 4: Định hình từng cuốn sách theo đúng danh sách trường hợp lệ
    var shaped = books.Select(book => ShapeBook(book, requestedFields)).ToArray();
    return GraphqlResponse.FromData(new() { ["books"] = shaped });
}
```

#### Ảnh kết quả Bước 5:
![Bước 5 - Kiểm tra 4 nấc của ExecuteQuery](anh/buoc5-kiemtra.png)

#### Nối từng nấc 1–4 với sơ đồ đường đi truy vấn ở Phần 1 (Kiểm tra Slide 36):
- **Nấc 1 (Kiểm tra rỗng) & Nấc 2 (`ParseBookFields`)** ↔ **Bước 2: Phân tích cú pháp** (tách văn bản truy vấn thành danh sách trường).
- **Nấc 3 (Đối chiếu `supportedFields`)** ↔ **Bước 3: Kiểm tra theo lược đồ** (sai tên trường như `price` hoặc sai hoa thường `Title` thì dừng ngay, trả `400`, chưa hề chạm tới danh sách `books`).
- **Nấc 4 (Gọi `ShapeBook` + gói `GraphqlResponse.FromData`)** ↔ **Bước 4: Thực thi (Resolver)** và **Bước 5: Trả về JSON**.

---

### Bước 6: `ShapeBook` – Bộ phân giải mức đối tượng bằng `Dictionary<string, object?>` (Slide 37)

#### Mã nguồn trong [`BookGraphql/src/BookGraphql.Api/Program.cs`](BookGraphql/src/BookGraphql.Api/Program.cs):
```csharp
static Dictionary<string, object?> ShapeBook(Book book, List<string> fields)
{
    var shaped = new Dictionary<string, object?>();

    foreach (var field in fields)
    {
        switch (field)
        {
            case "id":     shaped["id"] = book.Id; break;
            case "title":  shaped["title"] = book.Title; break;
            case "author": shaped["author"] = book.Author; break;
            case "year":   shaped["year"] = book.Year; break;
            case "genre":  shaped["genre"] = book.Genre; break;
        }
    }

    return shaped;
}
```

#### Ảnh kết quả Bước 6:
![Bước 6 - ShapeBook trả đúng trường được hỏi](anh/buoc6-shapebook.png)

- **Thấy:** Khi truy vấn `{ books { title } }`, mỗi phần tử trong mảng JSON chỉ chứa duy nhất khóa `"title"`. Khi truy vấn `{ books { id title } }`, mỗi phần tử chỉ có 2 khóa `"id"` và `"title"`.
- **Giải thích – Vì sao phía máy chủ dùng `Dictionary<string, object?>` thay vì trả thẳng `record Book` (Tiêu chí Giải thích – Slide 37 & 64)?**
  - Nếu trả về một DTO/record cố định (như `Book`), bộ tuần tự hóa JSON sẽ xuất đủ cả 5 thuộc tính (dù gán `null` cho các trường không hỏi thì khóa JSON như `"author": null, "year": null` vẫn bị gửi qua mạng).
  - Dùng `Dictionary<string, object?>` cho phép **chỉ thêm đúng những khóa mà máy khách yêu cầu**. Khi tuần tự hóa sang JSON, các trường không được hỏi sẽ **biến mất hoàn toàn khỏi JSON**, đạt đúng mục tiêu loại bỏ truy xuất thừa (*over-fetching*) của GraphQL.

---

### Bước 7: Chuẩn hóa phản hồi `GraphqlResponse` (`{ data, errors }`) & `[JsonIgnore]` (Slide 38)

#### Mã nguồn trong [`BookGraphql/src/BookGraphql.Api/Program.cs`](BookGraphql/src/BookGraphql.Api/Program.cs):
```csharp
sealed record GraphqlResponse(
    Dictionary<string, object?>? Data,
    string[]? Errors)
{
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data)
        => new(data, null);

    public static GraphqlResponse FromError(string message)
        => new(null, [message]);
}
```

#### Ảnh kết quả Bước 7:
![Bước 7 - Kiểm thử requests.http và GraphqlResponse chuẩn data/errors](anh/buoc7-requests.png)

- **Thấy:** Phản hồi thành công (`200 OK`) có dạng `{"data":{"books":[...]},"errors":null}`; phản hồi lỗi (`400 Bad Request`) có dạng `{"data":null,"errors":["..."]}`. Không còn khóa `"hasErrors"` bị rò rỉ ra JSON.
- **Giải thích:** Vì `HasErrors` là thuộc tính `public` dùng nội bộ ở máy chủ để quyết định trả `Results.BadRequest` hay `Results.Ok`, mặc định `System.Text.Json` sẽ tuần tự hóa nó thành `"hasErrors": false/true` — không đúng chuẩn GraphQL. Gắn `[JsonIgnore]` (từ `System.Text.Json.Serialization`) loại bỏ khóa thừa này khỏi phản hồi HTTP.

---

### Bước 8: Máy khách `BookGraphql.Client` (`HttpClient` + `JsonElement`), `requests.http` (10 ca) và Phá thử (Slide 39–41)

#### 8.1. Mã nguồn [`BookGraphql/src/BookGraphql.Client/Program.cs`](BookGraphql/src/BookGraphql.Client/Program.cs):
```csharp
using System.Net.Http.Json;
using System.Text.Json;

var baseUrl = args.Length > 0
    ? args[0].TrimEnd('/')
    : "http://localhost:5100";

using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };
var jsonOptions = new JsonSerializerOptions { WriteIndented = true };

var compactQuery = """
query {
  books {
    id
    title
  }
}
""";

var fullQuery = """
query {
  books {
    id
    title
    author
    year
    genre
  }
}
""";

var invalidQuery = """
query {
  books {
    id
    price
  }
}
""";

try
{
    await SendQueryAsync(http, "Truy van rut gon - chi can id va title", compactQuery, jsonOptions);
    await SendQueryAsync(http, "Truy van day du - tat ca cac truong", fullQuery, jsonOptions);
    await SendQueryAsync(http, "Truy van loi - yeu cau truong khong ho tro", invalidQuery, jsonOptions);
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"HttpRequestException: {ex.Message}");
}

static async Task SendQueryAsync(
    HttpClient http, string title, string query, JsonSerializerOptions jsonOptions)
{
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));

    var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();

    if (!response.IsSuccessStatusCode)
    {
        var errors = body?.Errors is { Length: > 0 }
            ? string.Join("; ", body.Errors)
            : response.ReasonPhrase;
        Console.WriteLine($"Loi {(int)response.StatusCode}: {errors}\n");
        return;
    }

    Console.WriteLine(JsonSerializer.Serialize(body?.Data, jsonOptions));
    Console.WriteLine();
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);
```

- **Giải thích – Vì sao phía máy khách dùng `JsonElement? Data` thay vì một DTO cố định (Tiêu chí Giải thích – Slide 39 & 64)?**
  - Trong GraphQL, hình dạng của `data` **không cố định** mà thay đổi tùy theo từng truy vấn: `compactQuery` chỉ trả 2 khóa (`id`, `title`), `fullQuery` trả 5 khóa, còn truy vấn khác có thể trả 1 khóa hoặc dữ liệu lồng.
  - Dùng `JsonElement?` của `System.Text.Json` cho phép máy khách giữ nguyên cấu trúc JSON động mà máy chủ trả về, không phải khai báo hàng loạt lớp DTO rời rạc cho từng truy vấn và cũng tránh gán giá trị mặc định giả (`0`, `null`) cho các trường không hỏi.
  - Ngoài ra, máy khách kiểm tra `response.IsSuccessStatusCode` và `body?.Errors` **trước khi đọc `Data`**, và bọc lời gọi mạng trong `try/catch (HttpRequestException)` nên chương trình không bị sập đột ngột khi máy chủ tắt.

---

#### 8.2. Kết quả chạy thật hai tiến trình (`BookGraphql.Api` và `BookGraphql.Client` – Slide 40)

```powershell
# Terminal 1 – máy chủ
dotnet run --project src/BookGraphql.Api --urls http://localhost:5200

# Terminal 2 – máy khách
dotnet run --project src/BookGraphql.Client -- http://localhost:5200
```

#### Ảnh kết quả chạy Bước 8:
![Bước 8 - Kết quả chạy BookGraphql.Client với 3 truy vấn](anh/buoc8-client.png)

- **Thấy:**
  - **Khối 1 (`compactQuery`):** Trả `200 OK`, mảng `books` có 5 cuốn, mỗi cuốn đúng **2 khóa** (`id`, `title`).
  - **Khối 2 (`fullQuery`):** Trả `200 OK`, mảng `books` có 5 cuốn, mỗi cuốn đủ **5 khóa** (`id`, `title`, `author`, `year`, `genre`).
  - **Khối 3 (`invalidQuery`):** Không có JSON dữ liệu, chỉ in dòng `Loi 400: Truong khong ho tro: price.` và thoát bình thường.
- **Giải thích:** Cùng một URL duy nhất `POST /graphql`, ba văn bản truy vấn khác nhau cho ba hình dạng kết quả hoàn toàn khác nhau — chứng minh quyền chọn trường đã chuyển từ máy chủ sang máy khách trong phạm vi hợp đồng lược đồ.

---

#### 8.3. Bảng tổng hợp 10 ca kiểm thử trong [`BookGraphql/requests.http`](BookGraphql/requests.http) (yêu cầu ≥ 6 ca – Slide 49)

| Ca | Yêu cầu | Mã mong đợi | Kết quả thực tế đã chạy |
|:--:|---------|:-----------:|-------------------------|
| **1** | `GET /` | `200` | `200 OK` – `{"service":"BookGraphqlApi","graphqlEndpoint":"/graphql"}` |
| **2** | `POST /graphql` – `{ books { title } }` | `200` | `200 OK` – 5 sách, mỗi phần tử chỉ có `"title"` |
| **3** | `POST /graphql` – `{ books { id title } }` | `200` | `200 OK` – 5 sách, mỗi phần tử có `"id"`, `"title"` |
| **4** | `POST /graphql` – `{ books { id title author year genre } }` | `200` | `200 OK` – 5 sách đầy đủ 5 trường |
| **5** | `POST /graphql` – `{ books { id price } }` | `400` | `400 Bad Request` – `{"data":null,"errors":["Truong khong ho tro: price."]}` |
| **6** | `POST /graphql` – `{"query": ""}` | `400` | `400 Bad Request` – `{"data":null,"errors":["Truy van GraphQL khong duoc rong."]}` |
| **7** | `POST /graphql` – `{ books { Title } }` | `400` | `400 Bad Request` – `{"data":null,"errors":["Truong khong ho tro: Title."]}` |
| **8** | `POST /graphql` – `{ book(id: 3) { title } }` | `400` | `400 Bad Request` – `{"data":null,"errors":["Truy van can co dang: query { books { id title } }."]}` |
| **9** | `GET /graphql` | `405` | `405 Method Not Allowed` |
| **10** | `POST /graphql` thiếu header `Content-Type` | `415` | `415 Unsupported Media Type` |

---

#### 8.4. Bảng phá thử `BookGraphql` – 4 cột, đủ 6 ca đã chạy thật (Slide 41)

![Bước 8 - Kết quả chạy 6 ca phá thử BookGraphql](anh/buoc8-phathu.png)

| # | Thao tác | Dự đoán trước khi chạy | Kết quả thật (đã chạy) | Giải thích |
|:-:|----------|------------------------|------------------------|------------|
| **1** | Truy vấn `{ books { Title } }` | Máy chủ trả lỗi `400` vì viết hoa chữ `T` không khớp tên trường `title`. | `400 Bad Request` – `{"data":null,"errors":["Truong khong ho tro: Title."]}` | Tập `supportedFields` dùng `StringComparer.Ordinal` nên phân biệt chính xác chữ hoa và chữ thường. |
| **2** | Truy vấn `{ book(id: 3) { title } }` | Máy chủ trả lỗi `400` sai định dạng vì bản tối giản chưa hỗ trợ tham số `(id: 3)`. | `400 Bad Request` – `{"data":null,"errors":["Truy van can co dang: query { books { id title } }."]}` | Regex của `ParseBookFields` chỉ khớp mẫu `books { ... }`, chưa có parser cho trường `book` và `argument`. |
| **3** | Gửi thân `{ "query": "" }` | Máy chủ từ chối ngay với mã `400` báo truy vấn không được rỗng. | `400 Bad Request` – `{"data":null,"errors":["Truy van GraphQL khong duoc rong."]}` | Chặn ngay tại nấc 1 của `ExecuteQuery` (`string.IsNullOrWhiteSpace(query)`). |
| **4** | Gọi `GET /graphql` | Máy chủ trả `405 Method Not Allowed`. | `405 Method Not Allowed` | Tuyến `/graphql` chỉ ánh xạ `app.MapPost("/graphql", ...)`, không cho phép phương thức `GET`. |
| **5** | Gửi `POST /graphql` bỏ header `Content-Type` | Máy chủ trả `415 Unsupported Media Type`. | `415 Unsupported Media Type` | Model binding của ASP.NET Core Minimal API cho `(GraphqlRequest request)` bắt buộc `Content-Type: application/json` (tương tự Bài 2). |
| **6** | Tắt máy chủ `BookGraphql.Api` rồi chạy `BookGraphql.Client` | Máy khách không kết nối được và ném `HttpRequestException` (từ chối kết nối). | `HttpRequestException: No connection could be made because the target machine actively refused it. (localhost:5200)` | Máy chủ và máy khách là hai tiến trình độc lập (Bài 1); khi máy chủ tắt, kết nối TCP tới cổng bị hệ điều hành từ chối ngay. |

---

## 4. Kỹ thuật nâng cao & Bài tập luyện tập PI 4.2 (Slide 42–48)

### 4.1. Tổng hợp kỹ thuật GraphQL nâng cao (Slide 42–46)

- **`Argument` vs `Variable` (Slide 42):**
  - *Argument viết thẳng:* phù hợp giá trị cố định, thử nhanh (`book(id: 3)`).
  - *Variable (`$id: ID!` + `"variables": { "id": "3" }`):* giữ nguyên văn bản truy vấn cố định và gửi giá trị đầu vào tách riêng; **tuyệt đối không nối chuỗi** truy vấn từ dữ liệu người dùng nhập để tránh phá hỏng cú pháp hoặc tiêm truy vấn (*GraphQL injection*).
- **`Mutation` (Slide 43):** Khai báo trong `type Mutation`, dùng cho thao tác ghi (ví dụ `addBook`, `submitAssignment`) và cho phép máy khách tự chọn các trường muốn nhận lại của đối tượng vừa tạo.
- **`Alias` (Slide 44):** Đặt bí danh cho các trường trùng tên trong cùng một truy vấn (ví dụ `dangMo: assignments(isOpen: true)` và `daDong: assignments(isOpen: false)`) để tránh đè khóa JSON và lấy nhiều danh sách trong 1 lượt đi–về.
- **Thứ tự xử lý lỗi phía máy khách (Slide 45):** `1. Bắt lỗi mạng (HttpRequestException)` → `2. Kiểm tra mã trạng thái (400/405/415 vs 200)` → `3. Kiểm tra errors (lỗi cú pháp, lỗi kiểm tra lược đồ, lỗi nghiệp vụ)` → `4. Đọc data` (lưu ý: truy vấn đối tượng theo `id` không tồn tại trả `200` với `data.book = null`, đây không phải lỗi HTTP).
- **So với thư viện thật (`Hot Chocolate`, Slide 46):** Bản tự viết dùng Regex + `switch` giúp thấy rõ 5 bước bên trong máy chủ GraphQL; trong dự án thực tế dùng Hot Chocolate (`AddGraphQLServer()`, `MapGraphQL()`) để có sẵn parser đệ quy, DataLoader chống `N+1`, lỗi chuẩn `{ message, locations, path }`, tự sinh SDL (`/graphql?sdl`) và giao diện thử Nitro.

---

### 4.2. Lời giải Bài tập luyện tập PI 4.2 – 3 màn hình `BookGraphql` mở rộng (Slide 47–48)

- **Màn hình A – "Kệ sách Web" trên điện thoại (chỉ lấy tên sách thuộc thể loại Web – dùng argument viết thẳng):**
```graphql
query {
  books(genre: "Web") {
    title
  }
}
```

- **Màn hình B – Chi tiết sách theo `id` người dùng nhập (tên, tác giả, năm – dùng variable):**
```graphql
query ChiTiet($id: ID!) {
  book(id: $id) {
    title
    author
    year
  }
}
```
Thân `variables` gửi kèm:
```json
{
  "variables": { "id": "3" }
}
```

- **Màn hình C – Nút "Thêm sách" (`"Clean Architecture"` của `"Robert C. Martin"`, nhận lại `id` và `title` – dùng mutation):**
```graphql
mutation {
  addBook(
    title: "Clean Architecture",
    author: "Robert C. Martin"
  ) {
    id
    title
  }
}
```

---

## 5. Phần 3 – Áp dụng vào EduSubmit (`GraphqlSubmissionSystem`, Bước 1 → Bước 8 & BT1, BT3, BT4 – Slide 50–64)

### 5.1. Cầu nối từ `BookGraphql` sang `EduSubmit GraphQL` (Slide 51)

| Khía cạnh | `BookGraphql` (Phần 2) | `EduSubmit GraphQL` (Phần 3) |
|-----------|------------------------|------------------------------|
| **Kiểu dữ liệu** | `record Book` (5 thuộc tính) | `record Assignment` (6 thuộc tính + `MaxPoints` của BT1) + `List<Submission>` |
| **Trường gốc** | `books` | `assignments` |
| **Trường được hỏi** | `id, title, author, year, genre` | `id, title, description, dueDate, isOpen, maxPoints, submissionCount` |
| **Nơi đặt bộ thực thi** | Hàm `static` trong `Program.cs` | **Lớp riêng `SimpleGraphqlExecutor.cs`** (tách biệt rõ ràng với định tuyến) |
| **Trường tính ra** | Không có | **`submissionCount = assignment.Submissions.Count`** (đếm trên máy chủ) |
| **Cổng** | `5100` / `5200` | **`5000`** (đồng bộ EduSubmit Bài 2, Bài 3) |
| **Endpoint so sánh** | – | **`GET /api/assignments`** kiểu REST (trả đủ mọi trường để đo byte) |

- **Hai điểm khác biệt nổi bật so với `BookGraphql` (Kiểm tra Slide 51):**
  1. Tách bộ thực thi GraphQL ra **lớp riêng [`SimpleGraphqlExecutor.cs`](GraphqlSubmissionSystem/src/Submission.GraphqlApi/SimpleGraphqlExecutor.cs)** và khởi tạo một lần (`var executor = new SimpleGraphqlExecutor(assignments);`) dùng lại cho mọi yêu cầu.
  2. Có **trường tính ra (`submissionCount`)** và **trường định dạng (`dueDate` → `"yyyy-MM-dd"`)**: resolver tính số lượt nộp ngay tại máy chủ mà máy khách không phải tải toàn bộ mảng `submissions` về tự đếm.

---

### 5.2. Lộ trình 8 bước `GraphqlSubmissionSystem` đã triển khai (Slide 53–60)

#### Bước 1: Tạo solution `GraphqlSubmissionSystem`, 2 project (`Submission.GraphqlApi`, `Submission.GraphqlClient`) và `.gitignore` (Slide 54)
```powershell
mkdir GraphqlSubmissionSystem; cd GraphqlSubmissionSystem
dotnet new sln -n GraphqlSubmissionSystem
dotnet new web -n Submission.GraphqlApi -o src/Submission.GraphqlApi
dotnet new console -n Submission.GraphqlClient -o src/Submission.GraphqlClient
dotnet sln add src/Submission.GraphqlApi/Submission.GraphqlApi.csproj
dotnet sln add src/Submission.GraphqlClient/Submission.GraphqlClient.csproj
dotnet new gitignore
dotnet build
```

![EduSubmit Bước 1 - Build solution GraphqlSubmissionSystem](anh/edusubmit-build.png)

- **Thấy:** `dotnet build` biên dịch thành công cả hai project (`Submission.GraphqlApi` và `Submission.GraphqlClient`) với **`0 Warning(s), 0 Error(s)`**, cấu hình cổng mặc định `http://localhost:5000` trong `launchSettings.json`.

---

#### Bước 2–5 & BT1 (`maxPoints`): Dữ liệu mẫu, `MapPost("/graphql")`, `GET /api/assignments` và `SimpleGraphqlExecutor.cs` (Slide 55–57, 61)

- Trong [`GraphqlSubmissionSystem/src/Submission.GraphqlApi/Program.cs`](GraphqlSubmissionSystem/src/Submission.GraphqlApi/Program.cs):
  - Khởi tạo 3 bài tập mẫu (`Bai tap REST API` có 2 lượt nộp, `Bai tap SignalR` có 1 lượt nộp, `Bai tap GraphQL` đã đóng `IsOpen: false` có 0 lượt nộp), bổ sung thuộc tính **`int MaxPoints`** (`100`) theo **BT1 (Slide 61 & Tiêu chí 1 Slide 64)**.
  - Tạo `var executor = new SimpleGraphqlExecutor(assignments);` một lần và mở 3 tuyến: `GET /`, `GET /api/assignments` (REST để so sánh byte), và `POST /graphql` (GraphQL duy nhất).
  - Gắn `[JsonIgnore]` cho `GraphqlResponse.HasErrors` để phản hồi chỉ chứa đúng `{ "data", "errors" }`.
- Trong [`GraphqlSubmissionSystem/src/Submission.GraphqlApi/SimpleGraphqlExecutor.cs`](GraphqlSubmissionSystem/src/Submission.GraphqlApi/SimpleGraphqlExecutor.cs):
  - Danh sách trường hỗ trợ (`SupportedAssignmentFields`): `["id", "title", "description", "dueDate", "isOpen", "maxPoints", "submissionCount"]`.
  - `Execute(string? query)` kiểm tra 3 nấc bằng `.Except(SupportedAssignmentFields, StringComparer.Ordinal)`: truy vấn rỗng → `400`, sai dạng `assignments { ... }` → `400`, trường không hỗ trợ (`score`, `Title`...) → `400 "Truong khong ho tro: ..."`.
  - `ShapeAssignment` dùng `Dictionary<string, object?>` để chỉ giữ các khóa được hỏi: đọc thẳng (`id`, `title`, `description`, `isOpen`, `maxPoints`), định dạng chuỗi (`dueDate` → `yyyy-MM-dd`) và tính ra (`submissionCount` → `assignment.Submissions.Count`).

---

#### Bước 6–7 & BT3: Máy khách `Submission.GraphqlClient` – 2 màn hình, BT1, lỗi `score`, đo byte REST/GraphQL và hiệu năng 10 lần gọi (Slide 58–59, 61, 63)

```powershell
# Terminal 1 – máy chủ EduSubmit (cổng 5000)
dotnet run --project src/Submission.GraphqlApi --urls http://localhost:5000

# Terminal 2 – máy khách EduSubmit
dotnet run --project src/Submission.GraphqlClient -- http://localhost:5000
```

![EduSubmit Bước 6–7 + BT1 + BT3 - Kết quả chạy Submission.GraphqlClient](anh/edusubmit-client.png)

- **Kết quả chạy thật [`GraphqlSubmissionSystem/src/Submission.GraphqlClient/Program.cs`](GraphqlSubmissionSystem/src/Submission.GraphqlClient/Program.cs):**
  1. **Màn hình danh sách gọn cho sinh viên (`id, title, isOpen`):** Trả `200 OK`, mỗi bài tập đúng 3 khóa (`189 byte`).
  2. **Màn hình bảng điều khiển giảng viên (`id, title, dueDate, submissionCount`):** Trả `200 OK`, `dueDate` định dạng `"2026-03-15"`, `submissionCount` tự tính là `2`, `1`, `0`.
  3. **BT1 (`id, title, maxPoints`):** Trả `200 OK`, mỗi bài tập trả về đúng `"maxPoints": 100`.
  4. **Truy vấn lỗi (`id, score`):** Máy khách kiểm tra `IsSuccessStatusCode`, in `Loi 400: Truong khong ho tro: score.` và tiếp tục chạy bình thường (không sập).
  5. **Bước 7 – So sánh kích thước phản hồi màn hình danh sách (Slide 59):**
     - `REST GET /api/assignments`: **643 byte** (gửi đủ tất cả trường, kể cả `description`, `maxPoints` và mảng `submissions`).
     - `GraphQL POST /graphql` (`id, title, isOpen`): **189 byte**.
     - **Kết luận:** GraphQL **nhẹ hơn REST 70.6%** ngay cả khi mới có 3 bài tập; khi dữ liệu lớn với nhiều lượt nộp, mức tiết kiệm băng thông còn cao hơn rất nhiều.
  6. **BT3 – Đo hiệu năng 10 lần gọi (`id, title`) trên cùng máy (Slide 61 & 63):**

| 10 lần gọi (`id, title`) | Tổng kích thước (byte) | Tổng thời gian (ms) | Nhận xét |
|--------------------------|-----------------------:|--------------------:|----------|
| **REST** `GET /api/assignments` | **6 430 byte** | **3.7 ms** | Gửi thừa toàn bộ `description`, `dueDate`, `maxPoints`, `submissions`. |
| **GraphQL** `POST /graphql` | **1 460 byte** | **4.6 ms** | **Nhỏ hơn ~4.4 lần** về tổng byte. Thời gian trên `localhost` nhỉnh hơn chút (~0.9 ms) vì máy chủ phải chạy Regex phân tích truy vấn và không có độ trễ mạng; trên mạng di động chậm, lượng byte ít hơn ~4.4 lần sẽ rút ngắn đáng kể thời gian tải. |

---

#### Bước 8: Kiểm thử `GraphqlSubmissionSystem/requests.http` (15 ca) và Phá thử EduSubmit GraphQL (đủ 8 ca – Slide 60)

![EduSubmit Bước 8 - Tổng hợp kiểm thử requests.http](anh/edusubmit-requests.png)

##### Bảng tổng hợp 15 ca trong [`GraphqlSubmissionSystem/requests.http`](GraphqlSubmissionSystem/requests.http) (đạt vượt mức ≥ 7 ca của Slide 64):

| Ca | Yêu cầu | Mã mong đợi | Kết quả thực tế đã chạy |
|:--:|---------|:-----------:|-------------------------|
| **1** | `GET /` | `200` | `200 OK` – `{"service":"Submission.GraphqlApi","graphqlEndpoint":"/graphql","restEndpoint":"/api/assignments"}` |
| **2** | `GET /api/assignments` (REST) | `200` | `200 OK` – `643 byte` (đủ mọi trường + mảng `submissions`) |
| **3** | `POST /graphql` – `{ assignments { id title isOpen } }` | `200` | `200 OK` – `189 byte` (3 bài tập, mỗi bài 3 trường) |
| **4** | `POST /graphql` – `{ assignments { id title dueDate submissionCount } }` | `200` | `200 OK` – `submissionCount`: `2`, `1`, `0` |
| **5** | *(BT1)* `POST /graphql` – `{ assignments { id title maxPoints } }` | `200` | `200 OK` – mỗi bài có `"maxPoints": 100` |
| **6** | `POST /graphql` – `{ assignments { id score } }` | `400` | `400 Bad Request` – `{"data":null,"errors":["Truong khong ho tro: score."]}` |
| **7** | `POST /graphql` – `{"query": ""}` | `400` | `400 Bad Request` – `{"data":null,"errors":["Truy van GraphQL khong duoc rong."]}` |
| **8–15** | 8 ca phá thử đối chiếu Slide 60 | Xem bảng dưới | Đều khớp hoàn toàn kết quả phân tích |

##### Bảng phá thử EduSubmit GraphQL – 4 cột, chạy đủ cả 8 ca trên Slide 60 (yêu cầu ≥ 4 dòng):

![EduSubmit Bước 8 - Kết quả chạy đủ 8 ca phá thử Slide 60](anh/edusubmit-phathu.png)

| # | Thao tác (`requests.http`) | Dự đoán trước khi chạy | Kết quả thật (đã chạy) | Giải thích |
|:-:|----------------------------|------------------------|------------------------|------------|
| **1** | `{ assignments { Title } }` | Lỗi `400` vì viết hoa `Title` không khớp `title`. | `400 Bad Request` – `"Truong khong ho tro: Title."` | `.Except(SupportedAssignmentFields, StringComparer.Ordinal)` phân biệt chữ hoa – chữ thường. |
| **2** | `{ assignments { title submissions { status } } }` | Lỗi `400` sai định dạng truy vấn vì bản cơ bản chưa phân tích `{ }` lồng nhau. | `400 Bad Request` – `"Truy van can co dang: query { assignments { id title } }."` | Regex chỉ khớp chữ cái và khoảng trắng bên trong một cặp `{ ... }`, chưa hỗ trợ truy vấn lồng (BT2 cần parser đệ quy `ParseSelectionSet`). |
| **3** | `{ assignment(id: 1) { title } }` | Lỗi `400` sai định dạng vì chưa hỗ trợ `argument`. | `400 Bad Request` – `"Truy van can co dang: query { assignments { id title } }."` | Regex chỉ tìm trường gốc `assignments` không có tham số `(id: 1)`. |
| **4** | `{ assignments { id id title } }` | Thành công `200`, nhưng trường `id` không bị lặp hai lần trong JSON. | `200 OK` – mỗi bài chỉ có 1 khóa `"id"` và 1 khóa `"title"` | `ParseAssignmentFields` gọi `.Distinct(StringComparer.Ordinal)` nên tự loại bỏ tên trường bị lặp. |
| **5** | `query { banana { id } assignments { id } }` | Regex tìm thấy đoạn `assignments { id }` bên trong nên vẫn trả `200` và bỏ qua `banana`. | `200 OK` – trả về `assignments` có `"id"`, bỏ qua `banana` | `Regex.Match` chỉ quét tìm cụm `assignments { ... }` trong chuỗi mà không phân tích cả cây cú pháp — đây chính là **lý do thực tế phải dùng thư viện GraphQL chuẩn** (như Hot Chocolate). |
| **6** | `POST /graphql` thiếu header `Content-Type` | Máy chủ từ chối với mã `415`. | `415 Unsupported Media Type` | Model binding của ASP.NET Core Minimal API yêu cầu `Content-Type: application/json` (như Bài 2). |
| **7** | `GET /graphql?query={assignments{id}}` | Máy chủ từ chối với mã `405`. | `405 Method Not Allowed` | Chỉ ánh xạ `app.MapPost("/graphql", ...)`, không mở phương thức `GET`. |
| **8** | Thân `{"q": "query { assignments { id title } }"}` | Lỗi `400` báo truy vấn rỗng vì sai tên khóa JSON. | `400 Bad Request` – `"Truy van GraphQL khong duoc rong."` | Tên khóa `"q"` không khớp thuộc tính `Query` của `GraphqlRequest`, nên `request.Query` bị gán `null` và bị chặn ngay ở nấc 1. |

---

### 5.3. Bài tập cuối chương – BT4 (Thiết kế SDL bảng điều khiển giảng viên) & Ghi chú BT2 (Slide 61–63)

- **BT4 – Lược đồ SDL cho bảng điều khiển giảng viên** (bài tập + số lượt nộp, tỉ lệ đã chấm, danh sách sinh viên trễ hạn):
```graphql
type Assignment {
  id: ID!
  title: String!
  dueDate: String!
  submissionCount: Int!
  gradedRate: Float!         # Tỉ lệ lượt nộp đã chấm (0.0 .. 1.0)
  lateStudents: [Student!]!  # Danh sách sinh viên nộp trễ hạn
}

type Student {
  code: String!
  fullName: String!
}

type Query {
  dashboard(courseId: ID!): [Assignment!]!
}
```
Một truy vấn duy nhất phục vụ toàn bộ màn hình bảng điều khiển giảng viên:
```graphql
query {
  dashboard(courseId: "PTUDPT") {
    title
    submissionCount
    gradedRate
    lateStudents {
      code
      fullName
    }
  }
}
```

- **Ghi chú về BT2 (Truy vấn lồng – Slide 62):** Để mở rộng từ bản Regex phẳng sang truy vấn lồng (`assignments { title submissions { studentCode status } }`), cần thay Regex bằng **bộ phân tích cú pháp đệ quy** (`ParseSelectionSet()` gọi `ParseField()`, khi gặp `{` lại đệ quy gọi `ParseSelectionSet()`) để tạo cây trường và gọi resolver con cho trường `submissions`.

---

## 6. Trả lời 3 câu hỏi đầu giờ (Slide 3 & Slide 66)

1. **Cùng một danh sách bài tập, điện thoại cần 2 trường, trang giảng viên cần 5 trường. Một API có phục vụ được cả hai mà không thừa, không thiếu?**
   - **Được**, nếu sử dụng **GraphQL** để máy khách tự mô tả danh sách trường cần lấy trong truy vấn. Thực tế trên `BookGraphql`, cùng một điểm cuối `POST /graphql` đã phục vụ cả `compactQuery` (2 trường `id, title`) và `fullQuery` (5 trường) mà không dư trường nào và không phải thêm URL mới.

2. **Màn hình chi tiết lượt nộp cần dữ liệu từ 4 tài nguyên. Phải gọi máy chủ mấy lần?**
   - Với **REST thuần:** phải gọi **4 lần** (mỗi tài nguyên một URI, mất ~400 ms nếu mỗi lần 100 ms gọi tuần tự).
   - Với **GraphQL:** chỉ cần **1 lần** (`POST /graphql`) bằng một truy vấn lồng; máy chủ tự chạy các resolver con và ghép thành một phản hồi JSON duy nhất.

3. **Đã có REST rồi, khi nào mới đáng thêm GraphQL? Có nên bỏ REST không?**
   - **Khi nào đáng thêm GraphQL:** Khi ứng dụng có nhiều màn hình/nhiều loại thiết bị (web, iOS, Android) với các tổ hợp dữ liệu khác nhau, dữ liệu nhiều quan hệ lồng nhau hoặc băng thông di động hạn chế.
   - **Có nên bỏ REST không:** **Không.** Nên giữ REST cho các thao tác cốt lõi (tạo/sửa/xóa tài nguyên, tải tệp, API công khai cho bên thứ ba, hoặc các tài nguyên cần tận dụng bộ nhớ đệm HTTP/CDN), còn GraphQL phụ trách các màn hình đọc tổng hợp linh hoạt.

---

## 7. Trả lời 7 câu hỏi ôn tập và thảo luận cuối chương 4 (Slide 67)

1. **Cho ví dụ over-fetching và under-fetching trong API quản lý bài tập; nêu rõ cần gì, nhận gì.**
   - *Over-fetching (truy xuất thừa):* Màn hình danh sách sinh viên trên điện thoại chỉ **cần** 3 trường (`id`, `title`, `isOpen`), nhưng gọi `GET /api/assignments` **nhận** đủ 7 trường gồm cả `description`, `dueDate` và toàn bộ mảng `submissions` (596 byte thay vì 207 byte).
   - *Under-fetching (truy xuất thiếu):* Màn hình chi tiết lượt nộp **cần** thông tin bài tập, thông tin sinh viên, trạng thái lượt nộp và điểm số; gọi `GET /api/submissions/{id}` chỉ **nhận** thông tin lượt nộp nên máy khách phải gọi thêm 3 endpoint nữa (`/api/assignments/2`, `/api/users/SV001`, `/api/submissions/{id}/result`).

2. **Vẽ sơ đồ và giải thích vai trò lược đồ, truy vấn, bộ phân giải trong một yêu cầu.**
   ```text
   Máy khách ──[Truy vấn (Query)]──► POST /graphql
                                          │
                                          ▼
                            [Phân tích & Kiểm tra theo Lược đồ (Schema)]
                                    ├── Sai trường/kiểu ──► 400 { "errors": [...] }
                                    └── Hợp lệ
                                          ▼
                            [Chạy Bộ phân giải (Resolver) cho từng trường]
                                          │
                                          ▼
   Máy khách ◄── 200 { "data": ... } ─────┘
   ```
   - **Lược đồ (*Schema*):** bản hợp đồng định nghĩa các kiểu dữ liệu, trường và điểm vào hợp lệ mà máy chủ cung cấp.
   - **Truy vấn (*Query*):** văn bản máy khách gửi lên mô tả chính xác những trường (và quan hệ lồng) cần lấy.
   - **Bộ phân giải (*Resolver*):** hàm phía máy chủ lấy hoặc tính giá trị cho từng trường được hỏi để lắp ráp thành JSON phản hồi.

3. **Giải thích `!` và `[Type!]!` trong SDL, cho ví dụ.**
   - Dấu `!` biểu thị **không được phép `null`** (*non-nullable*).
   - `[Type!]!` biểu thị **danh sách không `null` và mọi phần tử bên trong danh sách cũng không `null`** (vẫn có thể là mảng rỗng `[]`).
   - *Ví dụ:* Trong `schema.graphql`, `books: [Book!]!` bảo đảm máy chủ luôn trả về một mảng sách hợp lệ (ít nhất là `[]`), không bao giờ trả `null` cho danh sách hay chứa phần tử `null` bên trong.

4. **Trình bày vấn đề `N+1`; khi nào xảy ra; giải quyết bằng gì.**
   - *Bản chất & khi nào xảy ra:* Xảy ra khi truy vấn có quan hệ lồng danh sách (ví dụ `{ assignments { title submissions { status } } }`): máy chủ chạy **1** câu truy vấn lấy `N` bài tập, sau đó resolver của trường `submissions` lại chạy thêm **N** câu truy vấn riêng lẻ cho từng bài tập → tổng cộng `N + 1` lần gọi CSDL.
   - *Cách giải quyết:* Dùng **DataLoader** để gom (*batch*) và đệm (*cache*) các khóa cần tải trong cùng một lượt thực thi thành **1 câu truy vấn gộp** (`WHERE AssignmentId IN (1, 2, 3)`), giảm từ `N + 1` xuống còn **2 lần** gọi CSDL.

5. **Truy vấn có trường không hỗ trợ thì API trả gì? Vì sao không trả hết để máy khách tự lọc?**
   - *API trả gì:* Bị từ chối ngay ở bước kiểm tra lược đồ với mã `400 Bad Request` và thân `{ "data": null, "errors": ["Truong khong ho tro: ..."] }`, không chạy resolver và không chạm dữ liệu.
   - *Vì sao không trả hết để máy khách tự lọc:* (1) Lãng phí băng thông mạng và CPU/bộ nhớ vì gửi dữ liệu thừa; (2) Gây lỗi âm thầm khi lập trình viên gõ sai tên trường (`price`, `Title`) thay vì phát hiện ngay theo hợp đồng lược đồ; (3) Nguy cơ lộ thông tin nhạy cảm nếu máy chủ trả tùy tiện mọi thuộc tính nội bộ.

6. **Ứng dụng di động 12 màn hình, mỗi màn hình 3–5 tài nguyên, băng thông hạn chế: chọn gì, vì sao?**
   - **Chọn GraphQL.** Vì ứng dụng có nhiều màn hình với các tổ hợp dữ liệu khác nhau từ 3–5 tài nguyên trên mạng di động hạn chế băng thông: GraphQL giúp mỗi màn hình chỉ lấy đúng trường cần thiết (chống *over-fetching*), gộp 3–5 tài nguyên lồng nhau vào 1 lượt đi–về (chống *under-fetching* và giảm độ trễ mạng di động), đồng thời không làm phình danh sách URL phía máy chủ.

7. **Đề xuất 3 chiến lược bảo vệ máy chủ GraphQL khỏi truy vấn quá sâu, quá nặng.**
   1. **Giới hạn độ sâu truy vấn (*Query Depth Limiting*):** chặn các truy vấn lồng đệ quy vượt quá ngưỡng cho phép (ví dụ tối đa 5 cấp).
   2. **Giới hạn độ phức tạp / chi phí truy vấn (*Query Complexity / Cost Analysis*):** gán trọng số cho từng trường (đặc biệt trường trả danh sách) và từ chối trước khi thực thi nếu tổng điểm vượt ngưỡng.
   3. **Giới hạn thời gian thực thi (*Execution Timeout*) kết hợp phân trang (*Pagination*) & danh sách truy vấn cố định (*Persisted Queries*):** bắt buộc phân trang (`first`/`limit`) cho danh sách lớn, đặt timeout cho mỗi yêu cầu và chỉ cho phép chạy các truy vấn đã đăng ký trước ở môi trường production.
