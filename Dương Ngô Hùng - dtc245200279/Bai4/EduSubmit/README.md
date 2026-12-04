# EduSubmit GraphQL – điểm cuối /graphql cho danh sách bài tập

Bài 4, Phần 3 (PI 4.3). Sinh viên: **Dương Ngô Hùng – dtc245200279**.

Cùng một điểm cuối `POST /graphql` phục vụ hai màn hình: **danh sách gọn cho sinh viên** và **bảng điều khiển cho giảng viên**.
Bộ thực thi tự viết nằm trong lớp riêng `SimpleGraphqlExecutor.cs`; trường `submissionCount` không có sẵn mà do resolver tính ra.

## Cấu trúc

```
EduSubmit/
├─ GraphqlSubmissionSystem.slnx
├─ requests.http                       15 ca (200, 400, 405, 415)
├─ docs/                               ảnh chụp từng bước
└─ src/
   ├─ Submission.GraphqlApi/           máy chủ, cổng 5000
   │   ├─ Program.cs                   dữ liệu mẫu, GET /, GET /api/assignments (REST so sánh), POST /graphql
   │   └─ SimpleGraphqlExecutor.cs     kiểm tra 3 nấc + resolver ShapeAssignment
   └─ Submission.GraphqlClient/        máy khách console: 2 màn hình, 1 truy vấn lỗi, đo byte
```

## Cách chạy

```powershell
# Terminal 1 – máy chủ (launchSettings đã đặt cổng 5000; nhớ tắt máy chủ Bài 3 nếu còn chạy)
dotnet run --project src/Submission.GraphqlApi --urls http://localhost:5000

# Terminal 2 – máy khách
dotnet run --project src/Submission.GraphqlClient -- http://localhost:5000
```

## Thiết kế: 5 câu hỏi trước khi viết code

| # | Câu hỏi | Trả lời cho EduSubmit |
|---|---|---|
| ① | **Trường nào?** | Danh sách sinh viên: `id, title, isOpen`. Bảng điều khiển giảng viên: `id, title, dueDate, submissionCount`. |
| ② | **Kiểu, quan hệ?** | `Assignment { id, title, description, dueDate, isOpen, maxPoints, submissionCount }`; một `Assignment` có nhiều `Submission { studentCode, status }`. |
| ③ | **Điểm vào?** | `Query.assignments` (không tham số), gửi qua một URL duy nhất `POST /graphql`. |
| ④ | **Resolver?** | `id, title, description, isOpen, maxPoints` đọc thẳng thuộc tính; `dueDate` định dạng `yyyy-MM-dd` (khớp `String` của lược đồ); `submissionCount` = `Submissions.Count` (tính ra). |
| ⑤ | **Lỗi?** | Truy vấn rỗng, sai dạng, trường không hỗ trợ → **400 + `errors`**. Hợp lệ → **200 + `data`**. Phản hồi không bao giờ có cả hai. |

Lược đồ SDL tương ứng:

```graphql
type Assignment {
  id: ID!
  title: String!
  description: String!
  dueDate: String!
  isOpen: Boolean!
  maxPoints: Int!
  submissionCount: Int!
}
type Query { assignments: [Assignment!]! }
```

**Khác BookGraphql ở 2 điểm:** (1) bộ thực thi là **lớp riêng** `SimpleGraphqlExecutor`, tạo **một lần** và dùng lại cho mọi yêu cầu;
(2) có **trường tính ra** `submissionCount` – máy khách không phải nhận cả mảng `submissions` rồi tự đếm.

## Tám bước (mỗi bước một commit `Bai4 - EduSubmit B<n>`)

| Bước | Việc | Tệp | Kết quả thấy được | Ảnh |
|---|---|---|---|---|
| B1 | Solution, 2 project, tệp `SimpleGraphqlExecutor.cs` | dòng lệnh | Build succeeded | [b1-build.png](docs/b1-build.png) |
| B2 | `record Assignment`, `Submission` + 3 bài tập | Program.cs | dữ liệu trong bộ nhớ | – |
| B3 | `MapPost("/graphql")`, executor tạo một lần | Program.cs | `GET /` → 200 | [b3-get-root.png](docs/b3-get-root.png) |
| B4 | `Execute` kiểm tra 3 nấc | SimpleGraphqlExecutor.cs | `{ assignments { id score } }` → 400 | [b4-execute-3-nac.png](docs/b4-execute-3-nac.png) |
| B5 | `ShapeAssignment` + `submissionCount` | SimpleGraphqlExecutor.cs | trả đúng trường được hỏi | [b5-shape-submissioncount.png](docs/b5-shape-submissioncount.png) |
| B6 | Máy khách: 2 màn hình + 1 truy vấn lỗi | Client/Program.cs | 3 khối kết quả | [b7-client-so-sanh-byte.png](docs/b7-client-so-sanh-byte.png) |
| B7 | Đo byte REST và GraphQL | Client/Program.cs | REST 584 byte, GraphQL 175 byte | [b7-client-so-sanh-byte.png](docs/b7-client-so-sanh-byte.png) |
| BT1 | Thêm trường `maxPoints` | cả hai tệp | `{ assignments { id title maxPoints } }` → 200 | [bt1-maxpoints.png](docs/bt1-maxpoints.png) |
| B8 | `requests.http` + phá thử + README | requests.http, README.md | 15 ca, bảng 8 dòng | [pha-thu-1-4.png](docs/pha-thu-1-4.png), [pha-thu-5-8.png](docs/pha-thu-5-8.png) |

## Kết quả chạy máy khách

Cùng URL `POST /graphql`, hai truy vấn cho hai hình dạng JSON (toàn văn: [docs/ket-qua-may-khach.txt](docs/ket-qua-may-khach.txt)):

```
Truy van gon cho danh sach bai tap
{ "assignments": [
    { "id": 1, "title": "Bai tap REST API", "isOpen": true },
    { "id": 2, "title": "Bai tap SignalR",  "isOpen": true },
    { "id": 3, "title": "Bai tap GraphQL",  "isOpen": false } ] }

Truy van cho bang dieu khien giang vien
{ "assignments": [
    { "id": 1, "title": "Bai tap REST API", "dueDate": "2026-03-15", "submissionCount": 2 },
    { "id": 2, "title": "Bai tap SignalR",  "dueDate": "2026-03-29", "submissionCount": 1 },
    { "id": 3, "title": "Bai tap GraphQL",  "dueDate": "2026-04-12", "submissionCount": 0 } ] }

Truy van loi - truong khong ho tro
Loi 400: Truong khong ho tro: score.

So sanh kich thuoc phan hoi cho man hinh danh sach
REST    GET  /api/assignments : 629 byte (du moi truong)
GraphQL POST /graphql         : 175 byte (id, title, isOpen)
GraphQL nho hon REST 73%
```

![Máy khách: 2 màn hình, 1 truy vấn lỗi, so sánh byte](docs/b7-client-so-sanh-byte.png)

**Số byte:** lúc làm B7 (chưa có `maxPoints`) đo được **584 so với 175 byte** (ảnh trên); sau BT1 REST tăng lên **629 byte**
vì REST tự gửi thêm `maxPoints` cho mọi màn hình, còn GraphQL vẫn **175 byte** vì màn hình danh sách không hỏi trường đó.
Số liệu khác bài giảng (596/207) do dữ liệu mẫu khác chữ và phản hồi của em đã bỏ khóa `errors: null`, `hasErrors`.
Chỉ có 3 bài tập; càng nhiều bài tập và lượt nộp thì REST càng nặng vì phải gửi cả mảng `submissions`.

## requests.http (15 ca, đã chạy thật)

| Ca | Yêu cầu | Kết quả thật |
|---|---|---|
| 1 | `GET /` | 200 `{"service":"EduSubmitGraphqlApi","graphqlEndpoint":"/graphql"}` |
| 2 | `{ assignments { id title isOpen } }` | 200, mỗi bài tập 3 khóa |
| 3 | `{ assignments { id title dueDate submissionCount } }` | 200, `submissionCount` = 2, 1, 0 |
| 4 | `{ assignments { id title maxPoints } }` | 200, `maxPoints` = 10, 10, 20 |
| 5 | `{ assignments { id score } }` | 400 `{"errors":["Truong khong ho tro: score."]}` |
| 6 | `{ "query": "" }` | 400 `Truy van GraphQL khong duoc rong.` |
| 7 | `{ assignments { Title } }` | 400 `Truong khong ho tro: Title.` |
| 8 | POST không `Content-Type` | 415 Unsupported Media Type |
| 9 | `{ assignments { title submissions { status } } }` | 400 `Truy van can co dang…` |
| 10 | `{ assignment(id: 1) { title } }` | 400 `Truy van can co dang…` |
| 11 | `{ assignments { id id title } }` | 200, `id` một lần |
| 12 | `query { banana { id } assignments { id } }` | 200, `banana` bị bỏ qua |
| 13 | `GET /graphql?query=…` | 405 Method Not Allowed |
| 14 | `{ "q": "…" }` | 400 `Truy van GraphQL khong duoc rong.` |
| 15 | `GET /api/assignments` (REST) | 200, đủ mọi trường kể cả `submissions` |

## Phá thử: 8 ca, dự đoán trước, chạy sau

| Thao tác | Dự đoán của em (ghi trước khi chạy) | Kết quả thật (đã chạy) | Giải thích |
|---|---|---|---|
| `{ assignments { Title } }` | 200 vì chỉ khác hoa thường | **400** "Truong khong ho tro: Title." | `Except(…, StringComparer.Ordinal)`: tên trường phân biệt hoa thường |
| `{ assignments { title submissions { status } } }` | 400 trường `submissions` không hỗ trợ | **400** "Truy van can co dang…" | Regex `[A-Za-z\s]+?` gặp `{` lồng nên không khớp: chưa hỗ trợ truy vấn lồng (bài tập 2) |
| `{ assignment(id: 1) { title } }` | 400 | **400** "Truy van can co dang…" | Không có `assignments { … }`; bản tự viết chưa có argument |
| `{ assignments { id id title } }` | 200, `id` xuất hiện hai lần | **200**, `id` chỉ một lần | `Distinct` bỏ trường trùng trước khi phân giải |
| `query { banana { id } assignments { id } }` | 400 vì `banana` không có trong lược đồ | **200**, bỏ qua `banana` | Regex chỉ tìm `assignments { … }`, không kiểm tra trường gốc khác: lý do hệ thống thật dùng thư viện có parser đúng chuẩn |
| POST thiếu `Content-Type` | 400 | **415** Unsupported Media Type | Model binding chỉ đọc `application/json` (như Bài 2), bị chặn trước handler |
| `GET /graphql?query=…` | 404 | **405** Method Not Allowed | Đường dẫn có nhưng chỉ ánh xạ `MapPost` |
| Thân `{"q": "…"}` | 400 lỗi JSON | **400** "Truy van GraphQL khong duoc rong." | Sai tên khóa → `Query = null` → nấc 1 |

![Phá thử 1–4](docs/pha-thu-1-4.png)
![Phá thử 5–8](docs/pha-thu-5-8.png)

## Vì sao dùng `Dictionary` và `JsonElement`

- **Máy chủ – `Dictionary<string, object?>`** trong `ShapeAssignment`: hình dạng JSON do truy vấn quyết định lúc chạy.
  Chỉ trường được hỏi mới thành khóa trong từ điển, nên JSON không có trường thừa (không phải trả `null`).
  Nếu trả `record Assignment` thì luôn đủ mọi thuộc tính – đúng kiểu truy xuất thừa của REST.
- **Máy khách – `JsonElement? Data`**: mỗi màn hình hỏi một tập trường khác nhau, không có một DTO cố định nào khớp hết;
  đọc `data` dạng cây JSON. Máy khách đọc theo thứ tự: bắt `HttpRequestException` (máy chủ tắt) → kiểm tra mã trạng thái →
  đọc `errors` → chỉ khi không có lỗi mới dùng `data`.

## REST hay GraphQL cho EduSubmit?

**Dùng cả hai, mỗi cái đúng chỗ.**

- **REST** cho thao tác cốt lõi: tạo bài tập, nộp bài, đọc trạng thái lượt nộp. Hợp đồng rõ, mỗi URL một tài nguyên,
  dùng được mã trạng thái (201, 404, 409) và bộ đệm HTTP theo URL.
- **GraphQL** cho màn hình tổng hợp: danh sách sinh viên cần 3 trường, bảng điều khiển giảng viên cần 4 trường khác,
  sau này thêm tỉ lệ đã chấm, sinh viên trễ hạn… Một điểm cuối, máy khách tự chọn trường: tránh **truy xuất thừa**
  (REST gửi 629 byte cho màn hình chỉ cần 175 byte), tránh **truy xuất thiếu** (không phải gọi nhiều URL rồi tự ghép)
  và tránh **phình điểm cuối** (không phải thêm `/api/assignments/summary`, `/api/dashboard`… cho mỗi màn hình).

## Giới hạn của bản tự viết

Regex chỉ hiểu một cấp `assignments { … }`: không có truy vấn lồng, argument, variable, alias, mutation; không kiểm tra trường gốc lạ
(ca `banana`); `errors` là mảng chuỗi thay vì `{ message, locations, path }`. Dự án thật nên dùng thư viện như Hot Chocolate.
