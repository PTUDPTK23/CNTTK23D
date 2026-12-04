# Bài 4 – Các kiểu API phía máy khách: REST và GraphQL

Sinh viên: **Đỗ Trọng Dũng – dtc245200730**

Thư mục `Bai4` gồm hai solution, không dùng gói NuGet GraphQL nào (tự viết 5 bước của máy chủ GraphQL để thấy cơ chế):

| Solution | Project | Cổng | Vai trò |
|---|---|---|---|
| `BookGraphql` | `BookGraphql.Api`, `BookGraphql.Client` | 5200 | Ví dụ cơ bản: `POST /graphql`, truy vấn `books { ... }` chọn trường |
| `GraphqlSubmissionSystem` | `Submission.GraphqlApi`, `Submission.GraphqlClient` | 5000 | EduSubmit: `POST /graphql` cho danh sách bài tập + `GET /api/assignments` kiểu REST để so sánh |

```text
Bai4/
├── README.md                     (nhật ký – file này)
├── docs/bai4.md                  (tóm tắt tiến trình theo commit + bảng thí nghiệm)
├── anh/                          (ảnh chụp kết quả từng bước)
├── BookGraphql/
│   ├── BookGraphql.slnx
│   ├── requests.http             (11 ca: 200, 400, 405, 415)
│   ├── kiem-tra-requests.ps1     (chạy lại các ca của requests.http bằng curl, in mã thật)
│   └── src/BookGraphql.Api, src/BookGraphql.Client
└── GraphqlSubmissionSystem/
    ├── GraphqlSubmissionSystem.slnx
    ├── requests.http             (15 ca: 200, 400, 405, 415, có BT1 maxPoints)
    ├── kiem-tra-requests.ps1     (chạy lại 15 ca bằng curl, in mã thật)
    └── src/Submission.GraphqlApi (Program.cs + SimpleGraphqlExecutor.cs), src/Submission.GraphqlClient
```

### Cách chạy

```powershell
# BookGraphql – Terminal 1 máy chủ, Terminal 2 máy khách
cd BookGraphql
dotnet run --project src/BookGraphql.Api --urls http://localhost:5200
dotnet run --project src/BookGraphql.Client -- http://localhost:5200
.\kiem-tra-requests.ps1                       # chạy các ca requests.http

# EduSubmit GraphQL – cổng 5000 (tắt máy chủ Bài 3 nếu còn chạy)
cd ..\GraphqlSubmissionSystem
dotnet run --project src/Submission.GraphqlApi
dotnet run --project src/Submission.GraphqlClient -- http://localhost:5000   # 3 truy vấn + đo byte + BT3
.\kiem-tra-requests.ps1                       # 15 ca requests.http
```

Máy chủ nhận cổng qua `--urls` (mặc định trong `launchSettings.json`: BookGraphql 5200, EduSubmit 5000); máy khách nhận URL máy chủ qua tham số dòng lệnh đầu tiên.

---

## Phần 1 – BookGraphql

### Bước 1: tạo solution hai project, không cần gói NuGet nào

![book-buoc1-build](anh/book-buoc1-build.png)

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

```text
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

Thấy: build 2 project không lỗi. Giải thích: `dotnet new web` là mẫu ASP.NET Core rỗng, có sẵn `WebApplication`, `MapGet`, `MapPost` nên không cần thêm gói GraphQL; `dotnet new console` là máy khách dòng lệnh dùng `HttpClient` có sẵn trong .NET. Hai project là hai tiến trình chạy ở hai terminal, nói chuyện qua HTTP (phân tán – Bài 1). `dotnet new gitignore` chặn `bin/`, `obj/`, `.vs/` trước commit đầu tiên. Cổng máy chủ đặt 5200 trong `Properties/launchSettings.json`.

### Bước 2: lược đồ SDL mô tả hợp đồng, `record Book` là cài đặt, 5 cuốn sách trong bộ nhớ

![book-buoc2-dulieu](anh/book-buoc2-dulieu.png)

Lược đồ (SDL) – hợp đồng, ghi ở đầu `Program.cs`:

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

Cài đặt C#:

```csharp
var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(4, "RESTful Web APIs", "Leonard Richardson", 2013, "Web"),
    new(5, "Learning GraphQL", "Eve Porcello", 2018, "Web")
};

record Book(int Id, string Title, string Author, int Year, string Genre);
```

| SDL | C# |
|---|---|
| `id: ID!` | `int Id` |
| `title: String!` | `string Title` |
| `author: String!` | `string Author` |
| `year: Int` | `int Year` |
| `genre: String` | `string Genre` |
| `books: [Book!]!` | `List<Book> books` |

```text
info: BookGraphql.Api[0]
      Da nap 5 cuon sach vao bo nho.
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5200
```

Thấy: máy chủ chạy cổng 5200, log báo đã nạp 5 cuốn sách. Giải thích: SDL là hợp đồng độc lập ngôn ngữ (`!` = không rỗng, `[Book!]!` = danh sách không null, phần tử cũng không null, có thể rỗng); `record Book` là cài đặt phía máy chủ. Tên trường trong truy vấn viết camelCase (`title`), thuộc tính C# viết PascalCase (`Title`) – bước 6 sẽ nối hai bên bằng `switch`. `List<Book>` trong bộ nhớ thay cho CSDL. `type Query` là cửa vào duy nhất cho thao tác đọc: máy khách chỉ hỏi được `books`.

### Bước 3: một điểm cuối duy nhất `MapPost("/graphql")` nhận mọi truy vấn

![book-buoc3-diemcuoi](anh/book-buoc3-diemcuoi.png)

```csharp
app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

// Tam thoi tra lai chinh yeu cau de kiem tra model binding; buoc 5 thay bang ExecuteQuery.
app.MapPost("/graphql", (GraphqlRequest request) => Results.Ok(request));

record GraphqlRequest(string Query);
```

```text
> curl.exe http://localhost:5200/
{"service":"BookGraphqlApi","graphqlEndpoint":"/graphql"}

> curl.exe --% -i -X POST http://localhost:5200/graphql -H "Content-Type: application/json" -d "{\"query\":\"query { books { id title } }\"}"
HTTP/1.1 200 OK
{"query":"query { books { id title } }"}

> curl.exe -i http://localhost:5200/graphql
HTTP/1.1 405 Method Not Allowed
Allow: POST
```

Thấy: `GET /` → 200 thông tin dịch vụ; `POST /graphql` → 200 trả lại đúng văn bản truy vấn; `GET /graphql` → 405. Giải thích: GraphQL chỉ có MỘT URL (so với Bài 2: không có `/api/books`, `/api/books/{id}`…). ASP.NET Core tự đọc thân JSON `{ "query": "…" }` thành `record GraphqlRequest` (model binding, khóa `query` khớp thuộc tính `Query` không phân biệt hoa thường). Chưa có `ExecuteQuery` nên tạm trả `Results.Ok(request)` như slide gợi ý. Chỉ ánh xạ `MapPost` nên GET bị 405 kèm header `Allow: POST`.

> Ghi chú máy em: trong PATH có `curl.exe` của msys2 (devkitPro) đứng trước curl của Windows, bản đó làm mất thân `-d`. Em gọi curl của Windows (`C:\Windows\System32\curl.exe`) và thêm `--%` để PowerShell 5.1 truyền nguyên chuỗi JSON có dấu cách.

### Bước 4: `ParseBookFields` dùng Regex tìm `books { … }` rồi tách thành danh sách tên trường

![book-buoc4-parse](anh/book-buoc4-parse.png)

```csharp
static List<string> ParseBookFields(string query)
{
    var normalized = Regex.Replace(query, @"\s+", " ");
    var match = Regex.Match(normalized,
        @"books\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}",
        RegexOptions.IgnoreCase);

    if (!match.Success)
        return [];

    return match.Groups["fields"].Value
        .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.Ordinal)
        .ToList();
}
```

Đọc biểu thức chính quy từng mảnh:

| Mảnh | Nghĩa |
|---|---|
| `books` | chữ "books" (có `IgnoreCase` nên `BOOKS` cũng khớp) |
| `\s*` | có thể có khoảng trắng |
| `\{` | dấu `{` (phải thoát vì `{` là ký tự đặc biệt của Regex) |
| `(?<fields> … )` | nhóm đặt tên "fields" |
| `[A-Za-z\s]+?` | chữ cái và khoảng trắng, ít nhất 1, khớp ngắn nhất (lazy) |
| `\}` | dấu `}` đóng |

Tạm cho `POST /graphql` trả `{ fields = ParseBookFields(...) }` để nhìn thấy kết quả đọc trường:

| Truy vấn gửi lên | `fields` thật | Giải thích |
|---|---|---|
| `query { books { id title } }` | `["id","title"]` | Trường hợp chuẩn |
| truy vấn nhiều dòng `\n`, nhiều dấu cách | `["id","title","author"]` | `\s+` → 1 dấu cách nên xuống dòng không ảnh hưởng |
| `{ BOOKS { id id title } }` | `["id","title"]` | `IgnoreCase` cho tên gốc; `Distinct` bỏ `id` trùng |
| `{ book(id: 3) { title } }` | `[]` | Không có chữ `books {` → bản tối giản chưa hiểu argument |

Giải thích: đây là bước "Phân tích cú pháp" (văn bản → danh sách trường cần lấy) trong đường đi 5 bước của một truy vấn. `Distinct(StringComparer.Ordinal)` so sánh phân biệt hoa thường nên `Title` và `title` là 2 tên khác nhau – bước 5 sẽ dùng để từ chối `Title`. Bản học tập không hiểu truy vấn lồng, argument, alias; hệ thống thật dùng parser đúng chuẩn của thư viện (Hot Chocolate, GraphQL.NET).

### Bước 5: `ExecuteQuery` kiểm tra theo 4 nấc, sai ở nấc nào trả lỗi ngay ở nấc đó

![book-buoc5-kiemtra](anh/book-buoc5-kiemtra.png)

```csharp
app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = ExecuteQuery(request.Query, books);
    return response.HasErrors
        ? Results.BadRequest(response)
        : Results.Ok(response);
});

static GraphqlResponse ExecuteQuery(string? query, List<Book> books)
{
    if (string.IsNullOrWhiteSpace(query))                                   // nấc 1
        return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

    var requestedFields = ParseBookFields(query);                           // nấc 2
    if (requestedFields.Count == 0)
        return GraphqlResponse.FromError("Truy van can co dang: query { books { id title } }.");

    var supportedFields = new HashSet<string>(StringComparer.Ordinal)
        { "id", "title", "author", "year", "genre" };                       // "lược đồ" thu nhỏ
    var unsupported = requestedFields
        .Where(f => !supportedFields.Contains(f)).ToArray();
    if (unsupported.Length > 0)                                             // nấc 3
        return GraphqlResponse.FromError($"Truong khong ho tro: ...");

    return GraphqlResponse.FromData(new() { ["books"] = books });           // nấc 4 (tạm, chưa định hình)
}

sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };
    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);
    public static GraphqlResponse FromError(string message) => new(null, [message]);
}
```

| Nấc | Truy vấn | Kết quả thật | Bước trong đường đi của truy vấn |
|---|---|---|---|
| 1 Rỗng? | `""` | 400 `Truy van GraphQL khong duoc rong.` | Nhận |
| 2 Đúng dạng `books { }`? | `{ book(id: 3) { title } }` | 400 `Truy van can co dang: query { books { id title } }.` | Phân tích cú pháp |
| 3 Trường có trong lược đồ? | `{ books { id title price } }` | 400 `Truong khong ho tro: price. Cac truong ho tro: id, title, author, year, genre` | Kiểm tra |
| 4 Thực thi | `{ books { title } }` | 200 `{"data":{"books":[{"id":1,"title":"C# in Depth","author":"Jon Skeet",...}]},"errors":null}` | Thực thi + Trả về |

Giải thích: ba nấc đầu dừng trước khi chạm dữ liệu – sai tên trường bị từ chối ở bước Kiểm tra, đúng như "món không có trên thực đơn → từ chối". Phản hồi luôn có dạng `{ data, errors }`: lỗi thì `data = null` + mảng `errors` + mã 400, hợp lệ thì có `data` + mã 200. `HasErrors` chỉ để máy chủ chọn 200/400; khi chạy thử không có `[JsonIgnore]` thì JSON có thêm khóa `"hasErrors"` (thuộc tính public bị tuần tự hóa) – không thuộc chuẩn GraphQL nên em gắn `[JsonIgnore]`.

Nấc 4 ở bước này vẫn trả **đủ 5 trường** dù chỉ hỏi `title` – chính là truy xuất thừa của REST. Bước 6 thêm bộ phân giải để sửa.

### Bước 6: `ShapeBook` là bộ phân giải mức đối tượng, chỉ giữ lại khóa được hỏi

![book-buoc6-shape](anh/book-buoc6-shape.png)

```csharp
// Nấc 4 của ExecuteQuery
var shaped = books.Select(b => ShapeBook(b, requestedFields)).ToArray();
return GraphqlResponse.FromData(new() { ["books"] = shaped });

static Dictionary<string, object?> ShapeBook(Book book, List<string> fields)
{
    var shaped = new Dictionary<string, object?>();
    foreach (var field in fields)
    {
        shaped[field] = field switch
        {
            "id" => book.Id,
            "title" => book.Title,
            "author" => book.Author,
            "year" => book.Year,
            "genre" => book.Genre,
            _ => null
        };
    }
    return shaped;
}
```

```text
{ books { title } }             → 200 {"data":{"books":[{"title":"C# in Depth"},{"title":"Designing Data-Intensive Applications"},...]},"errors":null}
{ books { id title } }          → 200 {"data":{"books":[{"id":1,"title":"C# in Depth"},{"id":2,...},...]},"errors":null}
{ books { genre title year } }  → 200 {"data":{"books":[{"genre":"Programming","title":"C# in Depth","year":2019},...]},"errors":null}
```

Thấy: so với bước 5, `{ books { title } }` giờ chỉ còn khóa `title`; thứ tự khóa trong JSON đúng thứ tự trường trong truy vấn (`genre`, `title`, `year`). Giải thích: mỗi nhánh `switch` là resolver của một trường – nơi nối tên camelCase của lược đồ (`title`) với thuộc tính PascalCase của C# (`book.Title`). `Dictionary<string, object?>` cho phép tạo đối tượng có số khóa thay đổi theo truy vấn (không thể dùng record cố định vì mỗi truy vấn một hình dạng); khóa nào có trong từ điển thì xuất hiện trong JSON, `author` không được hỏi thì **không có khóa** chứ không phải `null`. Nhánh `_ => null` không bao giờ chạy vì nấc 3 đã chặn trường lạ.

### Bước 7: máy khách gửi 3 truy vấn bằng `HttpClient`, đọc `data` bằng `JsonElement`

![book-buoc7-client](anh/book-buoc7-client.png)

```csharp
var compactQuery = """
query {
  books {
    id
    title
  }
}
""";
// fullQuery: id title author year genre; invalidQuery: id price

await SendQueryAsync(http, "Truy van rut gon - chi can id va title", compactQuery);
await SendQueryAsync(http, "Truy van day du - tat ca cac truong", fullQuery);
await SendQueryAsync(http, "Truy van loi - yeu cau truong khong ho tro", invalidQuery);

static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    // 1. Gửi được không?   try { PostAsJsonAsync } catch (HttpRequestException)
    // 2. Mã trạng thái?    !IsSuccessStatusCode → in "Loi 400: <errors>" và dừng
    // 3. Có errors?        200 kèm errors → in cảnh báo
    // 4. Dùng data         JsonElement → in từng phần tử
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);
```

Kết quả chạy thật (Terminal 1: `dotnet run --project src/BookGraphql.Api --urls http://localhost:5200`, Terminal 2: `dotnet run --project src/BookGraphql.Client -- http://localhost:5200`):

```text
Truy van rut gon - chi can id va title
--------------------------------------
{
  "books": [
    {"id":1,"title":"C# in Depth"},
    {"id":2,"title":"Designing Data-Intensive Applications"},
    ... (5 cuon)
  ]
}

Truy van day du - tat ca cac truong
-----------------------------------
{
  "books": [
    {"id":1,"title":"C# in Depth","author":"Jon Skeet","year":2019,"genre":"Programming"},
    ...
  ]
}

Truy van loi - yeu cau truong khong ho tro
------------------------------------------
Loi 400: Truong khong ho tro: price. Cac truong ho tro: id, title, author, year, genre
```

Thấy: cùng `POST /graphql`, truy vấn 1 mỗi cuốn 2 khóa, truy vấn 2 mỗi cuốn 5 khóa, truy vấn 3 không có JSON chỉ có dòng `Loi 400`. Terminal 1 không in gì thêm vì máy chủ không ghi log từng yêu cầu. Giải thích: raw string `"""…"""` (C# 11) viết truy vấn nhiều dòng y như trên GraphiQL, không cần `\n` hay dấu `+`. `PostAsJsonAsync` giống Bài 2: tự tuần tự hóa `{ "query": "…" }` và đặt `Content-Type: application/json`. Máy khách kiểm tra theo thứ tự **gửi được → mã trạng thái → errors → data**: 400 thì in `errors` rồi dừng, không đọc `data`. `JsonElement? Data` vì không có DTO cố định – hình dạng dữ liệu do truy vấn quyết định (đối xứng với `Dictionary` ở máy chủ). Thân được đọc thành chuỗi trước để 405/415 (thân rỗng, không phải JSON) không làm máy khách sập.

### Bước 8: `requests.http` + phá thử, dự đoán trước, chạy sau

![book-buoc8-requests](anh/book-buoc8-requests.png)

`requests.http` có 11 ca (mở bằng REST Client trong VS Code, bấm *Send Request*); `kiem-tra-requests.ps1` gửi lại đúng 11 ca đó bằng curl và so mã trạng thái thật với mã mong đợi:

| # | Ca | Mong đợi | Thật |
|---|---|---|---|
| 1 | `GET /` | 200 | 200 `{"service":"BookGraphqlApi","graphqlEndpoint":"/graphql"}` |
| 2 | `books { id title }` | 200 | 200, mỗi cuốn 2 khóa |
| 3 | `books { id title author year genre }` nhiều dòng | 200 | 200, mỗi cuốn 5 khóa |
| 4 | `books { id price }` | 400 | 400 `Truong khong ho tro: price...` |
| 5 | `"query": ""` | 400 | 400 `Truy van GraphQL khong duoc rong.` |
| 6 | `books { Title }` | 400 | 400 `Truong khong ho tro: Title...` |
| 7 | `book(id: 3) { title }` | 400 | 400 `Truy van can co dang...` |
| 8 | `books { id id title }` | 200 | 200, `id` chỉ một lần |
| 9 | `GET /graphql` | 405 | 405 |
| 10 | POST thiếu `Content-Type` | 415 | 415 |
| 11 | Thân `{ "q": "..." }` | 400 | 400 `Truy van GraphQL khong duoc rong.` |

```text
Ket qua: dat 11/11 ca
```

Phá thử – tắt máy chủ rồi chạy máy khách:

![book-buoc8-maychutat](anh/book-buoc8-maychutat.png)

```text
Truy van rut gon - chi can id va title
--------------------------------------
Khong goi duoc may chu: No connection could be made because the target machine actively refused it. (localhost:5200)
```

#### Bảng phá thử BookGraphql

| Thao tác | Dự đoán của em | Kết quả thật (đã chạy) | Giải thích |
|---|---|---|---|
| Truy vấn `{ books { Title } }` | 400, báo trường không hỗ trợ | 400 `Truong khong ho tro: Title. Cac truong ho tro: id, title, author, year, genre` | Tên trường phân biệt hoa thường (`StringComparer.Ordinal`), `Title` ≠ `title` |
| `{ book(id: 3) { title } }` | 400 | 400 `Truy van can co dang: query { books { id title } }.` | Regex chỉ tìm `books {`, bản tối giản chưa có argument → rơi ở nấc 2 |
| Thân `{ "query": "" }` | 400 rỗng | 400 `Truy van GraphQL khong duoc rong.` | Nấc 1 của `ExecuteQuery` |
| `GET /graphql` | 404 | **405** Method Not Allowed, `Allow: POST` | Đường dẫn có tồn tại nhưng chỉ ánh xạ `MapPost`; sai phương thức là 405 chứ không phải 404 |
| Bỏ header `Content-Type` | 400 | **415** Unsupported Media Type | Model binding thân JSON cần `application/json` (như Bài 2), bị chặn trước khi vào hàm xử lý |
| `{ books { id id title } }` | 200, có 2 khóa `id` | 200, `id` chỉ một lần | `Distinct` bỏ trường trùng; khóa `Dictionary` cũng không thể trùng |
| Thân `{ "q": "…" }` (sai tên khóa) | 400 | 400 `Truy van GraphQL khong duoc rong.` | Không có khóa `query` → `Query = null` → nấc 1 |
| Tắt máy chủ rồi chạy máy khách | Máy khách sập | Không sập, in `Khong goi duoc may chu: ... actively refused it. (localhost:5200)` cho cả 3 truy vấn | Hai tiến trình độc lập (Bài 1); máy khách bắt `HttpRequestException` ở bước 1 "gửi được không?" |

Hai dự đoán sai (GET → 405, thiếu Content-Type → 415) cho thấy lỗi có thể xảy ra **trước** bộ thực thi GraphQL: tầng định tuyến và model binding của ASP.NET Core trả mã HTTP riêng, không có thân `{ data, errors }`. Vì vậy máy khách phải đọc mã trạng thái trước, không giả định thân luôn là JSON.

---

## Phần 2 – EduSubmit GraphQL (`GraphqlSubmissionSystem`)

### Thiết kế: trả lời 5 câu hỏi trước khi gõ dòng code đầu tiên

| # | Câu hỏi | Trả lời cho EduSubmit |
|---|---|---|
| ① | Trường nào? | Danh sách cho sinh viên (điện thoại): `id, title, isOpen`. Bảng điều khiển giảng viên: `id, title, dueDate, submissionCount`. |
| ② | Kiểu, quan hệ? | `Assignment { id, title, description, dueDate, isOpen, submissionCount }` (BT1 thêm `maxPoints`); một `Assignment` có nhiều `Submission { studentCode, status }` (quan hệ 1–n). |
| ③ | Điểm vào? | `Query.assignments`, không tham số (bản giáo trình); mọi truy vấn đi qua một URL `POST /graphql`. |
| ④ | Resolver? | `id, title, description, isOpen` (và `maxPoints`) đọc thẳng thuộc tính; `dueDate` định dạng `DateOnly` → chuỗi `yyyy-MM-dd`; `submissionCount` tính ra bằng cách đếm `Submissions.Count`. |
| ⑤ | Lỗi? | Truy vấn rỗng, sai dạng, trường không hỗ trợ → 400 + `errors`; hợp lệ → 200 + `data`. Sai phương thức, thiếu `Content-Type` bị ASP.NET Core chặn trước bộ thực thi: 405, 415. |

Viết thành lược đồ SDL (hợp đồng mà bước 4 thu nhỏ thành mảng `SupportedAssignmentFields`):

```graphql
type Assignment {
  id: ID!
  title: String!
  description: String!
  dueDate: String!        # yyyy-MM-dd
  isOpen: Boolean!
  submissionCount: Int!   # resolver tính ra, không có sẵn trong record
  maxPoints: Int!         # BT1
}

type Query {
  assignments: [Assignment!]!
}
```

Các bước dưới đây làm theo đúng 5 câu trả lời này: bước 2 hiện thực ②, bước 3 là ③, bước 4 là ⑤, bước 5 là ④, bước 6 dùng ① làm hai truy vấn của máy khách.

### Bước 1: tạo solution `GraphqlSubmissionSystem`, hai project

![edu-buoc1-build](anh/edu-buoc1-build.png)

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

```text
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

Thấy: build 2 project không lỗi. Giải thích: giữ đúng tên theo giáo trình (`GraphqlSubmissionSystem`, `Submission.GraphqlApi`, `Submission.GraphqlClient`) để đối chiếu Mã nguồn 4.3–4.5. Khác BookGraphql: bộ thực thi sẽ nằm trong lớp riêng `SimpleGraphqlExecutor.cs` cạnh `Program.cs` (các tệp `.cs` cùng project tự được biên dịch chung). Cổng 5000 như EduSubmit Bài 2, 3 (đặt trong `launchSettings.json`), nên phải tắt máy chủ Bài 3 nếu còn chạy.

### Bước 2: `record Assignment`, `Submission` + 3 bài tập mẫu trong bộ nhớ

![edu-buoc2-dulieu](anh/edu-buoc2-dulieu.png)

```csharp
var assignments = new List<Assignment>
{
    new(Id: 1, Title: "Bai tap REST API",
        Description: "Xay dung API quan ly bai tap va luot nop.",
        DueDate: new DateOnly(2026, 3, 15), IsOpen: true,
        Submissions: [new Submission("SV001", "received"),
                      new Submission("SV002", "graded")]),
    new(Id: 2, Title: "Bai tap SignalR", ..., IsOpen: true,
        Submissions: [new Submission("SV001", "processing")]),
    new(Id: 3, Title: "Bai tap GraphQL", ..., IsOpen: false,
        Submissions: [])
};

// REST kiểu Bài 2 để so sánh: máy chủ quyết định hình dạng, trả đủ mọi trường
app.MapGet("/api/assignments", () => Results.Ok(assignments));

record Assignment(int Id, string Title, string Description, DateOnly DueDate,
    bool IsOpen, List<Submission> Submissions);
record Submission(string StudentCode, string Status);
```

```text
info: Submission.GraphqlApi[0]
      Da nap 3 bai tap, 3 luot nop vao bo nho.

> curl.exe --% -s -w "\n=> HTTP %{http_code}, %{size_download} byte\n" http://localhost:5000/api/assignments
[{"id":1,"title":"Bai tap REST API","description":"Xay dung API quan ly bai tap va luot nop.","dueDate":"2026-03-15",
  "isOpen":true,"submissions":[{"studentCode":"SV001","status":"received"},{"studentCode":"SV002","status":"graded"}]},...]
=> HTTP 200, 576 byte
```

Thấy: 3 bài tập, 3 lượt nộp nằm trong bộ nhớ; REST trả **đủ 6 thuộc tính + cả mảng `submissions`** = 576 byte. Giải thích: `Assignment` có nhiều `Submission` (quan hệ 1–n, trả lời câu hỏi thiết kế ②). Đối số có tên (`Id: 1, Title: ...`) giúp đọc record nhiều tham số, nhưng thứ tự vẫn phải đúng. `Status` là chuỗi `received / processing / graded` như Bài 3. `GET /api/assignments` kiểu REST giữ lại để bước 7 đo byte so với GraphQL: màn hình danh sách chỉ cần `id, title, isOpen` nhưng REST vẫn gửi `description`, `dueDate`, `submissions` – truy xuất thừa.

### Bước 3: `MapPost("/graphql")` + executor tạo một lần, `GET /` trả thông tin dịch vụ

![edu-buoc3-diemvao](anh/edu-buoc3-diemvao.png)

`Program.cs`:

```csharp
var executor = new SimpleGraphqlExecutor(assignments);   // tạo MỘT lần

app.MapGet("/", () => Results.Ok(new
{
    service = "EduSubmitGraphqlApi",
    graphqlEndpoint = "/graphql",
    restEndpoint = "/api/assignments"
}));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = executor.Execute(request.Query);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});
```

`SimpleGraphqlExecutor.cs` (tạm: `Execute` luôn trả lỗi để build được):

```csharp
sealed class SimpleGraphqlExecutor
{
    private readonly IReadOnlyList<Assignment> _assignments;
    public SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments) => _assignments = assignments;

    public GraphqlResponse Execute(string? query)
        => GraphqlResponse.FromError("Bo thuc thi GraphQL chua duoc cai dat.");
}

record GraphqlRequest(string? Query);
sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors) { ... }
```

```text
GET  /         => 200 {"service":"EduSubmitGraphqlApi","graphqlEndpoint":"/graphql","restEndpoint":"/api/assignments"}
POST /graphql  => 400 {"data":null,"errors":["Bo thuc thi GraphQL chua duoc cai dat."]}
GET  /graphql  => 405
```

Thấy: `GET /` → 200; `POST /graphql` đã đi tới executor (trả 400 với `errors` – đúng hình dạng `{ data, errors }`); `GET /graphql` → 405. Giải thích: executor được tạo một lần ngoài lambda và dùng lại cho mọi yêu cầu, dữ liệu nằm trong executor (`_assignments`). `Program.cs` chỉ còn lo HTTP (nhận, chọn 200/400), còn việc GraphQL chuyển sang lớp riêng – khác BookGraphql (hàm `static` trong `Program.cs`). `GraphqlRequest`, `GraphqlResponse` đặt chung tệp với executor vì đó là hợp đồng vào/ra của nó; `HasErrors` có `[JsonIgnore]` như BookGraphql.

### Bước 4: `Execute` kiểm tra 3 nấc; danh sách trường hỗ trợ đóng vai lược đồ thu nhỏ

![edu-buoc4-kiemtra](anh/edu-buoc4-kiemtra.png)

```csharp
private static readonly string[] SupportedAssignmentFields =
[
    "id", "title", "description", "dueDate",
    "isOpen", "submissionCount"
];

public GraphqlResponse Execute(string? query)
{
    if (string.IsNullOrWhiteSpace(query))                                    // nấc 1
        return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

    var requestedFields = ParseAssignmentFields(query);                      // nấc 2
    if (requestedFields.Count == 0)
        return GraphqlResponse.FromError("Truy van can co dang: query { assignments { id title } }.");

    var unsupportedFields = requestedFields
        .Except(SupportedAssignmentFields, StringComparer.Ordinal)
        .ToArray();
    if (unsupportedFields.Length > 0)                                        // nấc 3
        return GraphqlResponse.FromError($"Truong khong ho tro: {string.Join(", ", unsupportedFields)}.");

    return GraphqlResponse.FromData(new() { ["assignments"] = _assignments }); // tạm, bước 5 định hình
}
```

| Nấc | Truy vấn | Kết quả thật |
|---|---|---|
| 1 | `"  "` (chỉ dấu cách) | 400 `Truy van GraphQL khong duoc rong.` |
| 2 | `{ assignment(id: 1) { title } }` | 400 `Truy van can co dang: query { assignments { id title } }.` |
| 3 | `{ assignments { id score } }` | 400 `Truong khong ho tro: score.` |
| qua 3 nấc | `{ assignments { id title } }` | 200 nhưng vẫn đủ mọi thuộc tính + `submissions` (chưa định hình) |

Giải thích: máy chủ vẫn giữ quyền kiểm soát hợp đồng – máy khách được chọn trường nhưng chỉ trong 6 tên của `SupportedAssignmentFields`, không thể đọc tùy ý bộ nhớ của API. `.Except(..., StringComparer.Ordinal)` là phép trừ tập hợp (trường được hỏi trừ trường hỗ trợ), gọn hơn `.Where(!Contains)` của BookGraphql. `IsNullOrWhiteSpace` nên chuỗi chỉ có dấu cách cũng bị chặn ở nấc 1. `ParseAssignmentFields` giống hệt `ParseBookFields`, chỉ đổi `books` thành `assignments` trong Regex. Truy vấn hợp lệ hiện vẫn trả đủ dữ liệu – bước 5 thêm bộ phân giải.

### Bước 5: `ShapeAssignment`, trường `submissionCount` không có sẵn mà resolver tính ra

![edu-buoc5-shape](anh/edu-buoc5-shape.png)

```csharp
private static Dictionary<string, object?> ShapeAssignment(
    Assignment assignment, IReadOnlyList<string> requestedFields)
{
    var shaped = new Dictionary<string, object?>();
    foreach (var field in requestedFields)
    {
        shaped[field] = field switch
        {
            "id" => assignment.Id,
            "title" => assignment.Title,
            "description" => assignment.Description,
            "dueDate" => assignment.DueDate.ToString("yyyy-MM-dd"),
            "isOpen" => assignment.IsOpen,
            "submissionCount" => assignment.Submissions.Count,
            _ => null
        };
    }
    return shaped;
}
```

```text
POST /graphql { "query": "query { assignments { id title isOpen } }" }
→ 200 {"data":{"assignments":[{"id":1,"title":"Bai tap REST API","isOpen":true},
                              {"id":2,"title":"Bai tap SignalR","isOpen":true},
                              {"id":3,"title":"Bai tap GraphQL","isOpen":false}]},"errors":null}

POST /graphql { "query": "query { assignments { id title dueDate submissionCount } }" }
→ 200 {"data":{"assignments":[{"id":1,"title":"Bai tap REST API","dueDate":"2026-03-15","submissionCount":2},
                              {"id":2,...,"dueDate":"2026-04-05","submissionCount":1},
                              {"id":3,...,"dueDate":"2026-04-26","submissionCount":0}]},"errors":null}
```

Thấy: cùng URL, hai truy vấn cho hai hình dạng JSON – màn hình danh sách sinh viên và bảng điều khiển giảng viên. Giải thích – ba loại resolver:

- **Đọc thẳng**: `id`, `title`, `description`, `isOpen` trả thuộc tính có sẵn.
- **Định dạng**: `dueDate` đổi `DateOnly` → chuỗi `"2026-03-15"` cho khớp kiểu `String` của lược đồ.
- **Tính ra**: `submissionCount` đếm `Submissions.Count` – trường không có trong record. Máy khách không cần nhận cả mảng `submissions` rồi tự đếm, nên bảng điều khiển nhận ít byte hơn hẳn REST.

### Bước 6: máy khách gửi hai truy vấn cho hai màn hình, cộng một truy vấn lỗi

![edu-buoc6-client](anh/edu-buoc6-client.png)

```csharp
var compactQuery = """
query {
  assignments {
    id
    title
    isOpen
  }
}
""";                                     // danh sách cho sinh viên

var dashboardQuery = """
query {
  assignments {
    id
    title
    dueDate
    submissionCount
  }
}
""";                                     // bảng điều khiển giảng viên

var invalidQuery = """
query {
  assignments {
    id
    score
  }
}
""";                                     // thử xử lý lỗi

await SendGraphqlQueryAsync(http, "Truy van gon cho danh sach bai tap", compactQuery);
await SendGraphqlQueryAsync(http, "Truy van cho bang dieu khien giang vien", dashboardQuery);
await SendGraphqlQueryAsync(http, "Truy van loi - truong khong ho tro", invalidQuery);
```

```text
Truy van gon cho danh sach bai tap
{
  "assignments": [
    {"id":1,"title":"Bai tap REST API","isOpen":true},
    {"id":2,"title":"Bai tap SignalR","isOpen":true},
    {"id":3,"title":"Bai tap GraphQL","isOpen":false}
  ]
}

Truy van cho bang dieu khien giang vien
{
  "assignments": [
    {"id":1,"title":"Bai tap REST API","dueDate":"2026-03-15","submissionCount":2},
    {"id":2,"title":"Bai tap SignalR","dueDate":"2026-04-05","submissionCount":1},
    {"id":3,"title":"Bai tap GraphQL","dueDate":"2026-04-26","submissionCount":0}
  ]
}

Truy van loi - truong khong ho tro
Loi 400: Truong khong ho tro: score.
```

Thấy: ba khối kết quả từ cùng một URL. Giải thích: `SendGraphqlQueryAsync` giống hệt `SendQueryAsync` của BookGraphql – máy khách GraphQL nào cũng chỉ là "gửi văn bản truy vấn, đọc `data`/`errors`". Muốn màn hình mới chỉ cần viết truy vấn mới ở máy khách, máy chủ không phải thêm URL nào (tránh phình điểm cuối như `/api/assignments/summary`, `/api/assignments/dashboard`).

### Bước 7: đo byte REST và GraphQL cho cùng màn hình danh sách (+ BT3 gọi 10 lần)

![edu-buoc7-dobyte](anh/edu-buoc7-dobyte.png)

Máy khách gọi thêm `GET /api/assignments` (REST kiểu Bài 2, máy chủ quyết định hình dạng) và `POST /graphql` với đúng `compactQuery` của màn hình danh sách, rồi đếm byte thân phản hồi:

```csharp
var restBytes = (await http.GetByteArrayAsync("/api/assignments")).Length;
var graphqlResponse = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(compactQuery));
var graphqlBytes = (await graphqlResponse.Content.ReadAsByteArrayAsync()).Length;
```

Bài tập 3 làm luôn ở đây: gọi mỗi kiểu 10 lần cho màn hình chỉ cần `id`, `title`, cộng tổng byte và bấm giờ bằng `Stopwatch` (gọi làm nóng 1 lần trước để không tính thời gian JIT và mở kết nối).

```text
So sanh kich thuoc phan hoi cho man hinh danh sach
REST    GET  /api/assignments : 576 byte (du moi truong)
GraphQL POST /graphql         : 189 byte (id, title, isOpen)
=> GraphQL nhe hon REST 67%

Bai tap 3 - goi 10 lan cho man hinh (id, title)
REST    GET  /api/assignments : tong  5760 byte,    1.5 ms
GraphQL POST /graphql         : tong  1460 byte,    2.3 ms
=> Byte REST / GraphQL = 3.9 lan
```

| | Slide | Máy em | Vì sao khác |
| --- | --- | --- | --- |
| REST `GET /api/assignments` | 596 byte | 576 byte | Câu mô tả bài tập mẫu của em khác slide vài ký tự; cấu trúc giống nhau (đủ `description`, `dueDate`, mảng `submissions`). |
| GraphQL `id title isOpen` | 207 byte | 189 byte | Slide còn khóa `,"hasErrors":false` (18 byte). Em đã gắn `[JsonIgnore]` cho `HasErrors` ở Bước 4 vì khóa này không thuộc chuẩn GraphQL, nên 189 + 18 = 207, khớp đúng slide. |

Thấy: cùng một màn hình, GraphQL chỉ tốn khoảng 1/3 số byte của REST; gọi 10 lần thì REST tải 5760 byte, GraphQL 1460 byte (gấp 3,9 lần). Giải thích:

- REST trả **mọi trường** kể cả `description` dài và cả mảng `submissions` mà màn hình danh sách không dùng: đây là *over-fetching*. GraphQL để máy khách chọn trường nên phần thừa không đi qua mạng.
- 189 byte vẫn còn `"errors":null` (14 byte) do `record GraphqlResponse` luôn ghi cả hai khóa; chuẩn GraphQL cho phép bỏ hẳn `errors` khi không có lỗi, có thể thêm `JsonIgnoreCondition.WhenWritingNull` nếu muốn gọn hơn nữa.
- Thời gian: trên `localhost` cả hai chỉ vài phần mười ms mỗi lần và **chạy mỗi lần ra một số khác** (lần chạy thử trước được 2,9 ms và 2,2 ms). GraphQL không nhanh hơn trên máy em vì máy chủ còn phải đọc thân POST và chạy Regex. Lợi ích thật của GraphQL là **ít byte hơn**, thấy rõ khi mạng chậm như điện thoại 3G/4G, chứ không phải CPU máy chủ.

### Bước 8: BT1 `maxPoints`, `requests.http` 15 ca, phá thử, giải thích thiết kế

#### BT1 – thêm trường `maxPoints`

![edu-buoc8-bt1](anh/edu-buoc8-bt1.png)

Thêm một trường chỉ sửa 4 chỗ, tất cả ở máy chủ:

```csharp
// Program.cs – record và dữ liệu mẫu (bài tập 3 chỉ 5 điểm)
record Assignment(int Id, string Title, string Description, DateOnly DueDate,
    bool IsOpen, int MaxPoints, List<Submission> Submissions);
new(Id: 1, ..., IsOpen: true, MaxPoints: 10, ...)      // bài 2: 10, bài 3: 5

// SimpleGraphqlExecutor.cs – lược đồ thu nhỏ và resolver
"isOpen", "submissionCount", "maxPoints"
"maxPoints" => assignment.MaxPoints,
```

```text
{"data":{"assignments":[{"id":1,"title":"Bai tap REST API","maxPoints":10},{"id":2,"title":"Bai tap SignalR","maxPoints":10},{"id":3,"title":"Bai tap GraphQL","maxPoints":5}]},"errors":null}
=> HTTP 200
GET /api/assignments: 620 byte (truoc BT1: 576)

REST    GET  /api/assignments : 620 byte (du moi truong)
GraphQL POST /graphql         : 189 byte (id, title, isOpen)
=> GraphQL nhe hon REST 70%
REST    GET  /api/assignments : tong  6200 byte,    2.0 ms
GraphQL POST /graphql         : tong  1460 byte,    2.5 ms
=> Byte REST / GraphQL = 4.2 lan
```

Thấy: `{ assignments { id title maxPoints } }` trả 200 với 10 / 10 / 5. Máy khách không sửa dòng nào vẫn chạy y như bước 7. Nhưng REST tăng từ 576 lên **620 byte** (mỗi bài thêm `"maxPoints":10,` khoảng 15 byte), còn GraphQL cho màn hình danh sách vẫn **189 byte**. Giải thích: với REST, trường mới đi tới **mọi** máy khách kể cả màn hình không cần nó; với GraphQL, trường mới chỉ được gửi khi có truy vấn hỏi tới. API càng thêm trường thì khoảng cách càng lớn: tỉ lệ BT3 tăng từ 3,9 lên 4,2 lần (slide đo được 4,7 lần vì dữ liệu mẫu giáo trình dài hơn, REST 6 840 byte).

#### `requests.http` – 15 ca, chạy lại bằng `kiem-tra-requests.ps1`

![edu-buoc8-requests](anh/edu-buoc8-requests.png)

| # | Ca | Mong đợi | Thật |
|---|---|---|---|
| 1 | `GET /` | 200 | 200 `{"service":"EduSubmitGraphqlApi","graphqlEndpoint":"/graphql","restEndpoint":"/api/assignments"}` |
| 2 | `assignments { id title isOpen }` | 200 | 200, mỗi bài 3 khóa |
| 3 | `assignments { id title dueDate submissionCount }` nhiều dòng | 200 | 200, `submissionCount` 2 / 1 / 0 |
| 4 | BT1 `assignments { id title maxPoints }` | 200 | 200, `maxPoints` 10 / 10 / 5 |
| 5 | `assignments { id score }` | 400 | 400 `Truong khong ho tro: score.` |
| 6 | `"query": ""` | 400 | 400 `Truy van GraphQL khong duoc rong.` |
| 7 | `assignments { Title }` | 400 | 400 `Truong khong ho tro: Title.` |
| 8 | POST thiếu `Content-Type` | 415 | 415 |
| 9 | `assignments { title submissions { status } }` | 400 | 400 `Truy van can co dang...` |
| 10 | `assignment(id: 1) { title }` | 400 | 400 `Truy van can co dang...` |
| 11 | `assignments { id id title }` | 200 | 200, `id` chỉ một lần |
| 12 | `query { banana { id } assignments { id } }` | 200 | 200 `{"assignments":[{"id":1},{"id":2},{"id":3}]}` |
| 13 | `GET /graphql?query=...` | 405 | 405 |
| 14 | Thân `{ "q": "..." }` | 400 | 400 `Truy van GraphQL khong duoc rong.` |
| 15 | REST `GET /api/assignments` | 200 | 200, đủ mọi trường + mảng `submissions` |

```text
Ket qua: dat 15/15 ca
```

7 ca theo tiêu chí chấm (GET /, 2 truy vấn hợp lệ, trường lạ, rỗng, sai hoa thường, thiếu Content-Type) là ca 1, 2, 3, 5, 6, 7, 8; ca 4 là BT1; ca 9–14 là các thao tác phá thử của slide; ca 15 là REST để so sánh.

#### Phá thử – tắt máy chủ rồi chạy máy khách

![edu-buoc8-maychutat](anh/edu-buoc8-maychutat.png)

```text
Truy van gon cho danh sach bai tap
----------------------------------
Khong goi duoc may chu: No connection could be made because the target machine actively refused it. (localhost:5000)
...
Bai tap 3 - goi 10 lan cho man hinh (id, title)
-----------------------------------------------
Khong goi duoc may chu: No connection could be made because the target machine actively refused it. (localhost:5000)
```

#### Bảng phá thử EduSubmit GraphQL

| Thao tác | Dự đoán của em | Kết quả thật (đã chạy) | Giải thích |
|---|---|---|---|
| `{ assignments { Title } }` | 400, báo trường không hỗ trợ | 400 `Truong khong ho tro: Title.` | So sánh `StringComparer.Ordinal`: tên trường phân biệt hoa thường |
| `{ assignments { title submissions { status } } }` | 400 `Truong khong ho tro: submissions` | 400 **`Truy van can co dang...`** | Rơi ở nấc 2 chứ không tới nấc 3: Regex `[A-Za-z\s]+?` gặp `{` lồng bên trong nên không khớp `assignments { … }`. Truy vấn lồng là BT2, cần bộ phân tích đệ quy |
| `{ assignment(id: 1) { title } }` | 400 | 400 `Truy van can co dang...` | Chưa hỗ trợ argument; `assignment` thiếu `s` nên Regex không tìm thấy |
| `{ assignments { id id title } }` | 200, `id` một lần (đã gặp ở BookGraphql) | 200, `id` chỉ một lần | `Distinct` bỏ trường trùng |
| `query { banana { id } assignments { id } }` | 400 vì `banana` không có trong lược đồ | **200**, `banana` bị bỏ qua im lặng | Regex chỉ tìm đoạn `assignments { … }` ở bất kỳ đâu trong chuỗi, không phân tích cả câu truy vấn, nên trường gốc lạ lọt qua. Thư viện thật kiểm tra toàn bộ cây theo lược đồ và báo lỗi `banana`: lý do nên dùng thư viện thật |
| POST thiếu `Content-Type` | 415 (đã gặp ở BookGraphql) | 415 | Model binding thân JSON cần `application/json`, bị chặn trước hàm xử lý |
| `GET /graphql?query=...` | 405 | 405 | Chỉ ánh xạ `MapPost`. Chuẩn GraphQL qua HTTP cho phép GET cho truy vấn đọc, nhưng bản tự viết không làm |
| Thân `{ "q": "…" }` | 400 | 400 `Truy van GraphQL khong duoc rong.` | Sai tên khóa → `Query = null` → nấc 1 |
| Tắt máy chủ rồi chạy máy khách | Không sập (BookGraphql đã thử) | Không sập, cả 5 khối in `Khong goi duoc may chu` (mất khoảng 20 giây vì mỗi lần thử kết nối bị từ chối) | Cả `SendGraphqlQueryAsync` lẫn hai hàm đo byte đều bắt `HttpRequestException` |

Hai dự đoán sai (truy vấn lồng, `banana`) cùng một nguyên nhân: bộ thực thi tự viết **không phân tích cú pháp** mà chỉ dùng Regex tìm một mẫu, nên lỗi báo sai nấc (nested) hoặc không báo lỗi (`banana`). Đây là giới hạn của bản học tập, không nên đưa lên sản phẩm.

#### Vì sao `Dictionary<string, object?>` ở máy chủ và `JsonElement` ở máy khách?

- **Máy chủ – `Dictionary<string, object?>`:** hình dạng mỗi bài tập do truy vấn quyết định lúc chạy (2, 3, 4… khóa). Record `Assignment` có thuộc tính cố định, nếu trả thẳng thì luôn ghi đủ trường (hoặc ghi `null`), sai tinh thần "chỉ trả cái được hỏi". Từ điển chỉ chứa khóa của trường được hỏi; System.Text.Json ghi từ điển thành đối tượng JSON với đúng các khóa đó, đúng thứ tự trường trong truy vấn. Giá trị là `object?` vì mỗi trường một kiểu (`int`, `string`, `bool`).
- **Máy khách – `JsonElement`:** cũng không có DTO cố định: cùng `POST /graphql`, `compactQuery` và `dashboardQuery` trả hai hình dạng khác nhau. `JsonElement` giữ nguyên cây JSON, cần khóa nào thì đọc khóa đó (`EnumerateObject`, `GetProperty`). Kiểu `JsonElement?` vì khi lỗi thì `data` là `null`.
- **Đối xứng:** `Dictionary` ghi JSON động ↔ `JsonElement` đọc JSON động. Cái giá là mất kiểm tra kiểu lúc biên dịch: gõ sai tên khóa chỉ phát hiện khi chạy. Ứng dụng thật thường viết mỗi màn hình một DTO, hoặc dùng công cụ sinh mã kiểu mạnh từ lược đồ.

#### REST hay GraphQL cho EduSubmit?

Em chọn **giữ REST làm lõi và thêm GraphQL cho các màn hình đọc tổng hợp**, không bỏ REST:

- **REST cho thao tác cốt lõi:** nộp bài, tạo/sửa bài tập, đổi trạng thái chấm. Các thao tác ghi này có URL và mã HTTP rõ ràng (201, 404, 409 như Bài 2), dễ phân quyền theo đường dẫn, dễ cache `GET`. Trạng thái lượt nộp theo thời gian thực vẫn do SignalR (Bài 3) đẩy.
- **GraphQL cho màn hình nhiều hình dạng:** danh sách trên điện thoại chỉ cần 3 trường; bảng điều khiển giảng viên cần `submissionCount`, tỉ lệ đã chấm, sinh viên trễ hạn (BT4). Một truy vấn thay cho nhiều lần `GET` (chống truy xuất thiếu), không tải `description`, `submissions` thừa (chống truy xuất thừa: 620 so với 189 byte đo ở trên).
- **Cái giá của GraphQL:** chỉ một URL nên khó cache theo HTTP; phải tự chặn truy vấn quá sâu, quá nặng; và phải dùng thư viện thật thay cho Regex (ca `banana` ở trên).

#### BT4 – lược đồ SDL cho bảng điều khiển giảng viên (chỉ thiết kế, không cài đặt)

```graphql
type Student {
  code: String!
  fullName: String!
}

type AssignmentStats {
  id: ID!
  title: String!
  dueDate: String!
  submissionCount: Int!
  gradedRate: Float!          # tỉ lệ đã chấm 0..1 = số lượt graded / submissionCount
  lateStudents: [Student!]!   # sinh viên nộp sau dueDate hoặc chưa nộp khi đã quá hạn
}

type Query {
  dashboard(courseId: ID!): [AssignmentStats!]!
}

# Màn hình gửi MỘT truy vấn:
# query { dashboard(courseId: "PTUDPT") { title submissionCount gradedRate lateStudents { code fullName } } }
```

`gradedRate`, `lateStudents` đều là trường **tính ra** như `submissionCount`: resolver đếm/lọc danh sách `Submissions`, máy khách không phải tải cả danh sách về rồi tự tính.

BT2 (truy vấn lồng `assignments { submissions { studentCode status } }`) em chưa làm: bản hiện tại vẫn trả 400 như ca 9; muốn làm cần thay Regex bằng bộ phân tích đệ quy, mỗi cặp `{ }` là một tập chọn.
