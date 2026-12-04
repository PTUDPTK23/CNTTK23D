# Bài 4 – EduSubmit GraphQL (GraphqlSubmissionSystem)

Điểm cuối `POST /graphql` cho danh sách bài tập của EduSubmit. Một URL phục vụ hai màn hình: danh sách gọn cho sinh viên và bảng điều khiển cho giảng viên. Bộ thực thi tự viết (`SimpleGraphqlExecutor`), không dùng thư viện GraphQL.

```
EduSubmit/
├─ GraphqlSubmissionSystem.slnx
├─ requests.http                    15 ca kiểm thử
└─ src/
   ├─ Submission.GraphqlApi/        máy chủ, cổng 5000
   │  ├─ Program.cs                 dữ liệu mẫu, MapPost("/graphql"), GET /api/assignments (để so sánh)
   │  └─ SimpleGraphqlExecutor.cs   kiểm tra 3 nấc + resolver ShapeAssignment
   └─ Submission.GraphqlClient/     máy khách console (Program.cs)
```

## Cách chạy

```powershell
dotnet build
# Terminal 1 – máy chủ
dotnet run --project src/Submission.GraphqlApi --urls http://localhost:5000
# Terminal 2 – máy khách (base URL là args[0])
dotnet run --project src/Submission.GraphqlClient -- http://localhost:5000
```

Ví dụ bằng curl (PowerShell, gửi thân bằng file để không mất dấu `"`):

```powershell
Set-Content q.json '{"query":"query { assignments { id title dueDate submissionCount } }"}'
curl.exe -i -X POST http://localhost:5000/graphql -H "Content-Type: application/json" --data-binary "@q.json"
```

## Thiết kế: 5 câu hỏi

| # | Câu hỏi | Trả lời |
|---|---|---|
| ① | Màn hình cần trường nào? | Danh sách cho sinh viên: `id`, `title`, `isOpen`. Bảng điều khiển giảng viên: `id`, `title`, `dueDate`, `submissionCount`. |
| ② | Kiểu và quan hệ? | `Assignment { id, title, description, dueDate, isOpen, submissionCount, maxPoints }`; một `Assignment` có nhiều `Submission(studentCode, status)`. |
| ③ | Điểm vào ở đâu? | `Query.assignments` (không tham số), gửi qua `POST /graphql`. |
| ④ | Resolver lấy dữ liệu từ đâu? | `List<Assignment>` trong bộ nhớ. `id`, `title`, `description`, `isOpen`, `maxPoints` đọc thẳng thuộc tính; `dueDate` định dạng `yyyy-MM-dd`; `submissionCount` **tính ra** bằng `Submissions.Count`, không lưu sẵn. |
| ⑤ | Lỗi và giới hạn? | Truy vấn rỗng, sai dạng (không có `assignments { }`), trường ngoài lược đồ → 400 + `errors`. Hợp lệ → 200 + `data`. Chưa hỗ trợ truy vấn lồng, argument, alias. |

Lược đồ SDL:

```graphql
type Assignment {
  id: ID!
  title: String!
  description: String
  dueDate: String
  isOpen: Boolean!
  submissionCount: Int!
  maxPoints: Int!
}
type Query {
  assignments: [Assignment!]!
}
```

## Đường đi của một truy vấn

| Bước | Ở đâu | Việc |
|---|---|---|
| Nhận | `MapPost("/graphql")` | Model binding `{ "query": "..." }` → `GraphqlRequest`. Executor tạo **một lần** và dùng lại. |
| Phân tích | `ParseAssignmentFields` | Regex tìm `assignments { ... }`, tách tên trường, bỏ trùng. |
| Kiểm tra | `Execute` nấc 1–3 | Rỗng; sai dạng; `.Except(SupportedAssignmentFields)` tìm trường lạ (phân biệt hoa thường). |
| Thực thi | `ShapeAssignment` | `switch` theo tên trường, chỉ giữ khóa được hỏi. |
| Trả về | `GraphqlResponse` | `{ data }` + 200 hoặc `{ errors }` + 400. `HasErrors` có `[JsonIgnore]`. |

## Vì sao dùng `Dictionary` và `JsonElement`

- **Máy chủ – `Dictionary<string, object?>`:** hình dạng mỗi phần tử phụ thuộc vào truy vấn nên không thể viết một record cố định. Khóa nào có trong từ điển mới xuất hiện trong JSON. Trường không được hỏi thì **không có khóa**, khác với có khóa nhưng giá trị `null`. Một record cố định sẽ luôn trả đủ trường, tức là quay lại truy xuất thừa như REST.
- **Máy khách – `JsonElement? Data`:** máy khách gửi nhiều truy vấn với hình dạng khác nhau tới cùng một URL. Nếu tạo DTO cố định thì mỗi truy vấn phải có một DTO riêng. `JsonElement` đọc được mọi hình dạng mà không cần DTO, chỉ đọc đúng các trường đã hỏi. `Errors` vẫn là `string[]` vì hình dạng lỗi cố định.

## Kết quả chạy (04/12/2026)

**Terminal 1 – máy chủ:**

![May chu](img/b7-may-chu.png)

**Terminal 2 – máy khách, màn hình danh sách (mỗi bài tập 3 khóa):**

![May khach phan dau](img/b7-may-khach-1.png)

**Terminal 2 – máy khách, bảng điều khiển (4 khóa, `submissionCount` = 2, 1, 0), truy vấn lỗi `score` và so sánh byte:**

![May khach phan cuoi](img/b7-may-khach-2.png)

Cùng một URL `/graphql` cho hai hình dạng JSON khác nhau. Truy vấn có `score` trả 400 kèm `errors`, máy khách in lỗi và không sập.

## So sánh số byte REST và GraphQL (màn hình danh sách)

| Cách gọi | Trường nhận về | Số byte |
|---|---|---|
| REST `GET /api/assignments` | Đủ 7 trường, kể cả mảng `submissions` | 631 |
| GraphQL `POST /graphql` | `id`, `title`, `isOpen` | 189 |

GraphQL nhẹ hơn khoảng 71% (slide đo 596 so với 207; số của em lệch vì dữ liệu mẫu khác và có thêm `maxPoints`). Đây mới chỉ 3 bài tập; càng nhiều bài tập và lượt nộp thì REST càng gửi thừa nhiều vì kèm cả mảng `submissions`.

`GET /api/assignments` chỉ thêm để đo so sánh theo bước 7 của đề; mọi truy vấn GraphQL vẫn đi qua một điểm cuối `/graphql`.

## BT1 – Trường `maxPoints`

Thêm vào record `Assignment`, dữ liệu mẫu (10, 10, 20), `SupportedAssignmentFields` và nhánh `switch` của resolver.

```
POST /graphql  { "query": "{ assignments { id title maxPoints } }" }
→ 200 {"data":{"assignments":[{"id":1,"title":"Bai tap REST API","maxPoints":10},{"id":2,"title":"Bai tap SignalR","maxPoints":10},{"id":3,"title":"Bai tap GraphQL","maxPoints":20}]},"errors":null}
```

## Bảng phá thử (8 ca + 2 ca thêm)

Cột **Dự đoán** ghi trước khi chạy; cột **Kết quả thật** lấy từ lần chạy curl ngày 04/12/2026.

| # | Thao tác | Dự đoán | Kết quả thật | Khớp? | Giải thích |
|---|---|---|---|---|---|
| 1 | `{ assignments { Title } }` | 200, trả `title` | 400 `Truong khong ho tro: Title.` | Không | `StringComparer.Ordinal`: phân biệt hoa thường |
| 2 | `{ assignments { title submissions { status } } }` | 200, trả kèm `submissions` | 400 `Truy van can co dang…` | Không | Regex `[A-Za-z\s]+?` không chứa `{`, chưa hỗ trợ truy vấn lồng (BT2) |
| 3 | `{ assignment(id: 1) { title } }` | 400 | 400 `Truy van can co dang…` | Có | Chưa hỗ trợ argument; Regex chỉ tìm `assignments` |
| 4 | `{ assignments { id id title } }` | 200, `id` xuất hiện 2 lần | 200, `id` chỉ một lần | Không | `Distinct` bỏ trường trùng |
| 5 | `query { banana { id } assignments { id } }` | 400, báo trường gốc `banana` lạ | 200, bỏ qua `banana` | Không | Regex chỉ tìm `assignments`, không kiểm tra trường gốc: lý do dùng thư viện thật |
| 6 | POST thiếu `Content-Type` | 415 | 415 Unsupported Media Type | Có | Model binding cần `application/json` (như Bài 2) |
| 7 | `GET /graphql?query=…` | 404 Not Found | 405 Method Not Allowed, `Allow: POST` | Không | Chỉ ánh xạ `MapPost` |
| 8 | Thân `{ "q": "…" }` | 400 `khong duoc rong` | 400 `Truy van GraphQL khong duoc rong.` | Có | Sai tên khóa → `Query = null` → nấc 1 |
| 9 | `{ "query": "" }` | 400 | 400 `…khong duoc rong.` | Có | Nấc 1 của `Execute` |
| 10 | `{ assignments { id score } }` | 400 `Truong khong ho tro: score` | 400 `Truong khong ho tro: score.` | Có | Nấc 3: `.Except` tìm trường ngoài lược đồ |

## REST hay GraphQL cho EduSubmit?

Dùng **cả hai**, mỗi cái đúng chỗ:
- **REST** cho các thao tác cốt lõi: tạo bài tập, nộp bài (`POST /api/assignments/{id}/submissions` → 201 + `Location`), đọc trạng thái một lượt nộp. Hợp đồng rõ ràng, dùng đúng mã trạng thái HTTP, `GET` lưu được bộ nhớ đệm HTTP, dễ viết tài liệu.
- **GraphQL** cho các màn hình **đọc dữ liệu tổng hợp**: danh sách gọn trên điện thoại, bảng điều khiển giảng viên (số lượt nộp, sau này là tỉ lệ đã chấm, sinh viên trễ hạn). Mỗi màn hình tự chọn trường nên không bị truy xuất thừa (631 so với 189 byte), và không phải thêm URL mới cho mỗi màn hình mới (tránh phình điểm cuối).
- Không bỏ REST: GraphQL linh hoạt nhưng khó đệm HTTP (mọi thứ đều đi qua `POST`) và máy chủ phải tốn thêm công phân tích, kiểm tra truy vấn.
