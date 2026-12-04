# Bài 4 – REST và GraphQL

## Phần 2 – BookGraphql

### Bước 1 – Tạo solution và hai project

Tạo solution `BookGraphql` với hai project `BookGraphql.Api` và `BookGraphql.Client`, thêm cả hai project vào solution và tạo `.gitignore`. Lệnh `dotnet build` hoàn tất thành công (`Build succeeded`); hai project API và client đều build được trên .NET 10.

![Kết quả tạo hai project và build solution thành công](docs/graphql-buoc1-build.png)

Lộ trình BookGraphql gồm 8 bước. Mỗi bước sẽ được ghi bổ sung vào nhật ký này khi hoàn thành.

![Lộ trình 8 bước BookGraphql trong tài liệu](docs/graphql-bookgraphql-lo-trinh.png)


### Bước 2 – SDL, record Book và dữ liệu mẫu

Ghi SDL minh họa cho kiểu `Book` với `id`, `title`, `author`, `year`, `genre` và kiểu gốc `Query.books`. Trong `Program.cs`, record C# `Book` cài đặt năm thuộc tính tương ứng; tên trường phía GraphQL viết camelCase, tên thuộc tính C# viết PascalCase. Khởi tạo 5 cuốn sách mẫu trong bộ nhớ. Solution build thành công sau khi thêm mô hình dữ liệu.

Kết quả bước này: SDL và record có cùng cấu trúc, danh sách `books` có 5 phần tử. Chưa có endpoint GraphQL để truy vấn dữ liệu; phần đó sẽ được thêm ở bước sau.

![Build solution thành công sau Bước 2](docs/graphql-buoc2-build.png)

### Bước 3 – Điểm cuối GraphQL

Thêm `GET /` trả JSON giới thiệu dịch vụ với `service: "BookGraphqlApi"` và `graphqlEndpoint: "/graphql"`. Thêm điểm cuối duy nhất `POST /graphql`; ASP.NET Core bind thân JSON `{ "query": "..." }` vào `GraphqlRequest`. Ban đầu endpoint tạm trả lại request; từ Bước 5, request được xử lý qua ExecuteQuery. Solution build thành công.

![BookGraphql API đang chạy tại cổng 5200](docs/graphql-buoc3-server.png)

![GET / trả HTTP 200 và JSON giới thiệu dịch vụ](docs/graphql-buoc3-get-root.png)

### Bước 4 – ParseBookFields đọc tên trường

Thêm `ParseBookFields`: chuẩn hóa khoảng trắng bằng Regex, tìm đoạn `books { ... }` và tách nội dung nhóm `fields` thành danh sách tên trường, loại bỏ mục trùng theo `Ordinal`. Ví dụ `query { books { id title } }` cho danh sách `id`, `title`. Bản parser học tập này chưa xử lý query lồng, argument hoặc alias.


![BookGraphql API chạy sau khi thêm ParseBookFields](docs/graphql-buoc4-server.png)

### Bước 5 – ExecuteQuery kiểm tra bốn nấc

Nối `POST /graphql` tới `ExecuteQuery`. Bộ xử lý từ chối query rỗng, query không có dạng `books { ... }`, và tên trường không thuộc lược đồ thu nhỏ. Query hợp lệ được phân giải thành danh sách sách chỉ có các trường được yêu cầu. API trả HTTP 400 cùng `errors` khi có lỗi, hoặc HTTP 200 cùng `data` khi hợp lệ. Thuộc tính nội bộ `HasErrors` có `[JsonIgnore]` nên không xuất hiện trong JSON.

![POST GraphQL với trường không hỗ trợ trả HTTP 400 và errors](docs/graphql-buoc5-invalid-field.png)


### Bước 6 – ShapeBook chỉ trả các trường được chọn

`ShapeBook` là bộ phân giải cho từng đối tượng `Book`: duyệt các trường client yêu cầu, ánh xạ tên camelCase sang thuộc tính C# tương ứng rồi chỉ thêm các khóa đó vào kết quả. Query `books { title }` trả HTTP 200 và mỗi sách chỉ có khóa `title`; các trường không được yêu cầu không xuất hiện trong JSON.

![Query chỉ chọn title trả HTTP 200 và từng sách chỉ có khóa title](docs/graphql-buoc6-selected-fields.png)

### Bước 7 – Hợp đồng phản hồi data/errors

`GraphqlResponse` giữ `Data` khi thành công hoặc `Errors` khi thất bại. `HasErrors` chỉ dùng nội bộ để chọn HTTP 200/400 và được đánh dấu `[JsonIgnore]`, vì vậy không xuất hiện trong JSON. Đã kiểm tra query chọn `title` trả HTTP 200 với `data` và `errors: null`; query rỗng trả HTTP 400 với `data: null` và mảng `errors`. Đây là mô hình học tập rút gọn; GraphQL chuẩn dùng danh sách lỗi có cấu trúc.

![Query thành công và query rỗng trả BadRequest](docs/graphql-buoc7-response-shapes.png)

### Bước 8 – Máy khách gửi truy vấn và đọc data

Trong `BookGraphql.Client`, dùng `HttpClient.PostAsJsonAsync` để gửi `GraphqlRequest` tới `/graphql`, đọc phản hồi bằng `JsonElement` để giữ hình dạng data do truy vấn quyết định. Máy khách chạy lần lượt ba truy vấn: chỉ lấy `id` và `title`, lấy đủ năm trường, rồi yêu cầu trường `price` không có trong lược đồ để quan sát HTTP 400 và nội dung `errors`. Có thể truyền URL API làm tham số đầu tiên; mặc định là `http://localhost:5200`.

Mở hai terminal tại thư mục `Bai4`. Chạy API ở terminal thứ nhất:

```powershell
dotnet run --project .\BookGraphql\src\BookGraphql.Api --urls http://localhost:5200
```

Giữ API đang chạy, rồi chạy client ở terminal thứ hai:

```powershell
dotnet run --project .\BookGraphql\src\BookGraphql.Client -- http://localhost:5200
```

Kết quả chạy: truy vấn rút gọn in mỗi sách với hai khóa (`id`, `title`), truy vấn đầy đủ in đủ năm trường, và truy vấn `price` in lỗi HTTP 400 kèm thông báo `Truong khong ho tro`. Ba kết quả đều khớp với dự kiến.

![Máy khách trả về năm cuốn sách với id và title](docs/graphql-buoc8-client-compact.png)

![Máy khách trả về dữ liệu đầy đủ, phần đầu](docs/graphql-buoc8-client-full-part1.png)

![Máy khách trả về dữ liệu đầy đủ, phần cuối và lỗi HTTP 400 cho trường price](docs/graphql-buoc8-client-full-part2-error.png)

### Phá thử BookGraphql – dự đoán, chạy và giải thích

Các ca dưới đây được chạy thật với API tại `http://localhost:5205/graphql`. Cột dự đoán ghi kết quả dự kiến trước khi gửi request; sáu ca đều khớp với kết quả quan sát được.

| Thao tác | Dự đoán trước khi chạy | Kết quả thật (đã chạy) | Giải thích |
|---|---|---|---|
| `POST` query `query { books { Title } }` | HTTP 400, trường không hỗ trợ | HTTP 400: `Truong khong ho tro: Title` | Regex tìm trường không phân biệt hoa thường, nhưng kiểm tra lược đồ dùng `Ordinal`, nên `Title` khác `title`. |
| `POST` query `{ book(id: 3) { title } }` | HTTP 400, sai dạng truy vấn | HTTP 400: `Truy van can co dang: query { books { id title } }` | Parser học tập chỉ tìm nhóm `books { ... }`; chưa hỗ trợ `book` hay argument. |
| `POST` thân `{"query":""}` | HTTP 400, query rỗng | HTTP 400: `Truy van GraphQL khong duoc rong.` | Bị từ chối ở nấc 1 của `ExecuteQuery`. |
| `GET /graphql` | HTTP 405 | HTTP 405 Method Not Allowed | API chỉ ánh xạ `MapPost` cho `/graphql`. |
| `POST` JSON không có header `Content-Type` | HTTP 415 | HTTP 415 Unsupported Media Type | Model binding JSON của ASP.NET Core yêu cầu media type JSON; request không header bị từ chối trước khi vào resolver. |
| Tắt API rồi chạy client | Không kết nối được | `HttpRequestException`, socket error `10061` (connection refused) | Client và server là hai tiến trình riêng; client hiện không tự retry khi server dừng. |

Ca 1–5 dùng cùng một API đang chạy; ca 6 được thử sau khi dừng API. Bài học: parser tối giản có giới hạn cú pháp, model binding phụ thuộc `Content-Type`, và client phải xử lý mất kết nối nếu cần retry.

## EduSubmit GraphQL – câu hỏi thiết kế

| Câu hỏi | Trả lời |
|---|---|
| Trường nào cần cho từng màn hình? | Danh sách sinh viên chọn `id`, `title`, `isOpen`; bảng điều khiển giảng viên chọn `id`, `title`, `dueDate`, `submissionCount`. |
| Kiểu dữ liệu và quan hệ ra sao? | `Assignment` có `id`, `title`, `description`, `maxPoints`, `dueDate`, `isOpen`, `submissionCount`; một `Assignment` có nhiều `Submission`. |
| Điểm vào là gì? | `Query.assignments` không nhận tham số trong bản giáo trình; request được gửi bằng `POST /graphql`. |
| Resolver lấy và định dạng dữ liệu thế nào? | Resolver đọc các thuộc tính trực tiếp; định dạng `dueDate` thành `yyyy-MM-dd`; tính `submissionCount` bằng số phần tử trong `Submissions`. |
| Lỗi và thành công được trả ra sao? | Query rỗng, sai dạng hoặc có trường không hỗ trợ trả HTTP 400 cùng `errors`; query hợp lệ trả HTTP 200 cùng `data`. |

`Dictionary<string, object?>` phù hợp ở API vì mỗi query có thể chọn một tập khóa khác nhau; dictionary chỉ chứa đúng các trường được hỏi. Client dùng `JsonElement` để đọc `data` mà không cần DTO cố định cho từng hình dạng phản hồi. REST vẫn phù hợp với thao tác tài nguyên và CRUD quen thuộc; GraphQL hữu ích cho các màn hình EduSubmit cần chọn tập trường khác nhau hoặc gộp dữ liệu trong một request. Hai cách có thể cùng tồn tại.

### Lộ trình EduSubmit GraphQL theo slide

| Bước | Việc | Tệp chính | Kết quả / bằng chứng |
|---|---|---|---|
| 1 | Tạo solution và hai project | Dòng lệnh | Build solution thành công. |
| 2 | Khai báo `Assignment`, `Submission` và ba bài tập mẫu | `Program.cs` | Dữ liệu mẫu nằm trong bộ nhớ. |
| 3 | Thêm `MapPost("/graphql")` và tạo executor một lần | `Program.cs` | `GET /` giới thiệu service; `POST /graphql` là điểm vào. |
| 4 | Kiểm tra query rỗng, dạng truy vấn và trường được hỗ trợ | `SimpleGraphqlExecutor.cs` | Trường lạ như `score` trả HTTP 400. |
| 5 | Định hình assignment và tính `submissionCount` | `SimpleGraphqlExecutor.cs` | Chỉ trả trường được yêu cầu; `curl` nhận đúng các khóa. |
| 6 | Gửi query cho hai màn hình và một query lỗi | `Client/Program.cs` | Hai phản hồi thành công và một khối lỗi. |
| 7 | Đo kích thước phản hồi REST và GraphQL | `Client/Program.cs` | Số đo ghi bên dưới là từ lần chạy thực tế; có thể khác số minh họa trên slide khi dữ liệu mẫu khác. |
| 8 | Thêm ca trong `requests.http`, phá thử, hoàn thiện README và PR | `requests.http`, `README.md` | Có các ca kiểm tra và bảng dự đoán/kết quả/giải thích; PR do người dùng tạo. |

## GraphqlSubmissionSystem – Bước 1–3

Tạo solution `GraphqlSubmissionSystem` cùng cấp với `BookGraphql`, gồm `Submission.GraphqlApi` và `Submission.GraphqlClient`. API có ba assignment mẫu với các trạng thái submission `received`, `processing`, `graded`; `SimpleGraphqlExecutor` được khởi tạo một lần và nhận mọi request qua `POST /graphql`. Ở ba bước đầu, executor cố ý trả lỗi giữ chỗ để các bước sau bổ sung parser và resolver. `GET /` trả HTTP 200 cùng thông tin service.

Build solution:

```powershell
dotnet build .\GraphqlSubmissionSystem\GraphqlSubmissionSystem.slnx
```

Chạy API ở cổng 5000:

```powershell
dotnet run --project .\GraphqlSubmissionSystem\src\Submission.GraphqlApi --urls http://localhost:5000
```

Kiểm tra từ terminal thứ hai bằng `requests.http` hoặc:

```powershell
curl.exe -i http://localhost:5000/
curl.exe -i -X POST http://localhost:5000/graphql -H "Content-Type: application/json" --data-binary '{"query":"query { assignments { id title } }"}'
```

Kết quả đã chạy: build thành công, `GET /` trả HTTP 200, và `POST /graphql` trả HTTP 400 với lỗi giữ chỗ của executor. Hai API project không dùng chung cổng khi chạy đồng thời.

Ảnh chạy thật: request JSON được parse thành công; executor hiện trả lỗi giữ chỗ cho các bước tiếp theo.

![GraphqlSubmissionSystem – Bước 1–3: kết quả gọi API](docs/graphqlsubmission-buoc1-3-terminal.png)

### EduSubmit GraphQL – Bước 4: kiểm tra truy vấn

`SimpleGraphqlExecutor` hiện kiểm tra lần lượt ba nấc: query rỗng, cú pháp không có `assignments { ... }`, rồi trường không thuộc lược đồ. `ParseAssignmentFields` lấy danh sách tên trường bằng Regex; danh sách cho phép là `id`, `title`, `description`, `maxPoints`, `dueDate`, `isOpen`, `submissionCount`. Trường `score` bị từ chối bằng HTTP 400. Truy vấn hợp lệ sẽ được định hình ở Bước 5.

Ba ca trong `GraphqlSubmissionSystem/requests.http` lần lượt kiểm tra query rỗng, sai dạng và trường `score`; cả ba trả HTTP 400 với thông báo tương ứng.

![EduSubmit GraphQL Bước 4: trường score bị từ chối HTTP 400](docs/edusubmit-graphql-buoc4-invalid-field.png)

### EduSubmit GraphQL – Bước 5: định hình Assignment

`ShapeAssignment` tạo dictionary chỉ gồm các trường được hỏi. `maxPoints` được đọc từ thuộc tính của `Assignment`; `dueDate` được đổi sang chuỗi `yyyy-MM-dd`; `submissionCount` được tính từ `assignment.Submissions.Count`, không gửi cả danh sách submission về máy khách. BT1 được cài đặt bằng cách thêm `maxPoints` vào record, dữ liệu mẫu, danh sách trường hỗ trợ và resolver. Query `id title maxPoints` trả HTTP 200; query `id title dueDate submissionCount` trả HTTP 200 với ba assignment và số lượt nộp lần lượt là 2, 1, 0.

![EduSubmit GraphQL Bước 5: chọn trường assignment và tính submissionCount](docs/edusubmit-graphql-buoc5-shaped-assignment.png)

### EduSubmit GraphQL – Bước 6: máy khách gửi ba truy vấn

`Submission.GraphqlClient` dùng `HttpClient.PostAsJsonAsync` gửi truy vấn dạng văn bản tới `/graphql`, đọc `data` khi thành công và `errors` khi thất bại. Client gửi ba truy vấn: danh sách sinh viên (`id`, `title`, `isOpen`) trả HTTP 200; bảng điều khiển (`id`, `title`, `dueDate`, `submissionCount`) trả HTTP 200; truy vấn `score` không hỗ trợ trả HTTP 400.

Chạy API và client ở hai terminal trong thư mục Bài4; dừng API cũ trước để ứng dụng dùng mã mới:

```powershell
dotnet run --project .\GraphqlSubmissionSystem\src\Submission.GraphqlApi --urls http://localhost:5000
dotnet run --project .\GraphqlSubmissionSystem\src\Submission.GraphqlClient -- http://localhost:5000
```

![EduSubmit GraphQL Bước 6: client chạy truy vấn danh sách và bắt đầu bảng điều khiển](docs/edusubmit-graphql-buoc6-client-part1.png)

![EduSubmit GraphQL Bước 6: bảng điều khiển và truy vấn score bị từ chối](docs/edusubmit-graphql-buoc6-client-part2.png)

### EduSubmit GraphQL – Bước 7: đo kích thước phản hồi

API có thêm `GET /api/assignments`, trả toàn bộ dữ liệu assignment cùng danh sách submission. Client so sánh body JSON của endpoint này với GraphQL cùng màn hình danh sách (`id`, `title`, `isOpen`) trên cùng API. Kết quả chạy thật sau khi bổ sung BT1 `maxPoints`: REST 673 byte, GraphQL 198 byte; GraphQL giảm khoảng 71% kích thước body. Query màn hình vẫn chỉ lấy `id`, `title`, `isOpen`, còn REST trả toàn bộ assignment và submission. Số đo 596/207 trên slide là số minh họa của bộ dữ liệu trong tài liệu; ảnh terminal kèm theo ghi kết quả chạy thực tế của phiên bản này.

![EduSubmit GraphQL Bước 7: kết quả truy vấn danh sách](docs/edusubmit-graphql-buoc7-client-part1.png)

![EduSubmit GraphQL Bước 7: kết quả truy vấn dashboard](docs/edusubmit-graphql-buoc7-client-part2.png)

![EduSubmit GraphQL Bước 7: lỗi score và so sánh kích thước phản hồi](docs/edusubmit-graphql-buoc7-byte-comparison.png)

### EduSubmit GraphQL – Bước 8: phá thử

Các thao tác dưới đây đã được gửi thật đến API. Dự đoán được ghi trước khi đối chiếu kết quả.

| Thao tác (`requests.http`) | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| `{ assignments { Title } }` | HTTP 400, trường không hỗ trợ | HTTP 400: `Truong khong ho tro: Title.` | Tên trường được so khớp phân biệt hoa thường (`Ordinal`). |
| `{ assignments { title submissions { status } } }` | HTTP 400, dạng truy vấn không hỗ trợ | HTTP 400: `Truy van can co dang: query { assignments { id title } }.` | Parser học tập chỉ nhận danh sách trường phẳng, chưa hỗ trợ truy vấn lồng. |
| `{ assignment(id: 1) { title } }` | HTTP 400, dạng truy vấn không hỗ trợ | HTTP 400: `Truy van can co dang: query { assignments { id title } }.` | Chưa hỗ trợ root `assignment` hoặc argument `id`. |
| `{ assignments { id id title } }` | HTTP 200, `id` chỉ xuất hiện một lần | HTTP 200, JSON có `id` và `title` | `Distinct` loại trường lặp. |
| `query { banana { id } assignments { id } }` | HTTP 200, trả `assignments`, bỏ qua `banana` | HTTP 200, `data` chỉ có `assignments` | Regex tìm `assignments` ở bất kỳ đâu; executor chưa kiểm tra toàn bộ document GraphQL. |
| POST thiếu `Content-Type` | HTTP 415 | HTTP 415, body rỗng | ASP.NET Core từ chối request trước khi gọi executor. |
| `GET /graphql?query=...` | HTTP 405 | HTTP 405, `Allow: POST` | Endpoint chỉ ánh xạ phương thức POST. |
| Thân `{"q":"{ assignments { id } }"}` | HTTP 400, query rỗng | HTTP 400: `Truy van GraphQL khong duoc rong.` | Sai khóa `q`, nên `GraphqlRequest.Query` nhận `null`. |

Đã kiểm tra đủ 8 ca bằng `requests.http`/HTTP request trực tiếp. Ảnh terminal được để riêng đến sau bước 8 theo yêu cầu.
