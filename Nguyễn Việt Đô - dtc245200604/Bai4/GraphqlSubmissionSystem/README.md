# Bài 4 — EduSubmit GraphQL

**Nguyễn Việt Đô — dtc245200604** · ASP.NET Core Minimal API và console `HttpClient` (.NET 10), không dùng thư viện GraphQL.

## Chạy và kiểm tra

Mở hai terminal tại thư mục `GraphqlSubmissionSystem`:

```bash
# Terminal 1: build rồi chạy API ở http://localhost:5000
dotnet build GraphqlSubmissionSystem.slnx
dotnet run --project src/Submission.GraphqlApi
```

```bash
# Terminal 2: chạy máy khách (hai truy vấn đúng, một truy vấn lỗi, rồi đo REST/GraphQL)
dotnet run --project src/Submission.GraphqlClient
```

Nếu cổng 5000 đang được dùng, chạy API với `-- --urls http://127.0.0.1:5150` và client với `-- http://127.0.0.1:5150`; cập nhật `@baseUrl` trong [`requests.http`](requests.http). File có 24 yêu cầu có thể chạy tuần tự; nên đo hiệu năng trước ca 23 vì ca đó ghi thêm lượt nộp. Khởi động lại API để phục hồi dữ liệu mẫu.

## Thiết kế: năm câu hỏi

1. **Màn hình cần gì?** Danh sách sinh viên lấy `id`, `title`, `isOpen`. Bảng điều khiển giảng viên lấy `id`, `title`, `dueDate`, `submissionCount`.
2. **Kiểu và quan hệ?** `Assignment` có nhiều `Submission` (`studentCode`, `status`). `id`, `maxPoints`, `submissionCount` là số nguyên; `title`, `description`, `dueDate` là chuỗi; `isOpen` là Boolean. `submissions` trả danh sách rỗng nếu chưa có lượt nộp.
3. **Điểm vào?** Cả hai màn hình dùng `Query.assignments` ở `POST /graphql`, thân JSON `{ "query": "..." }`. `GET /api/assignments` trả toàn bộ bản ghi mẫu để đối chiếu. `GET /graphql/schema` chỉ đọc SDL của API đang chạy.
4. **Resolver lấy ở đâu?** Đọc từ danh sách trong bộ nhớ; định dạng `DateOnly` theo `yyyy-MM-dd`; tính `submissionCount` bằng `Submissions.Count` lúc truy vấn. `Dictionary<string, object?>` dựng đúng các khóa được chọn (kể cả alias), không serialize cả record. Client dùng `JsonElement` vì hai kết quả thành công không có cùng các trường, không cần hai DTO.
5. **Lỗi và giới hạn?** Parser đọc toàn bộ truy vấn thành cây; executor kiểm tra tên trường, kiểu tham số và trường con trước resolver. Query rỗng, sai cú pháp hoặc sai lược đồ → `400` và `errors`, không có `data`; thành công → `200` và `data`. POST sai loại nội dung → `415`; GET vào `/graphql` → `405`. Giới hạn: body 64 KiB, truy vấn 8.192 ký tự và 8 cấp selection set.

**REST hay GraphQL?** Giữ REST cho thao tác trên tài nguyên và những màn hình có hình dạng dữ liệu cố định. Dùng GraphQL cho các màn hình khác nhau cần chọn trường khác nhau, hoặc cần lấy bài tập và lượt nộp trong cùng một yêu cầu. Client kiểm tra mã HTTP, rồi `errors`, rồi mới dùng `data`.

## Kết quả chạy

Chạy trên Windows, SDK .NET `10.0.404`, ngày **04/12/2026**, API ở cổng **5000**. Build: **0 cảnh báo, 0 lỗi**. Phản hồi thực tế của ba ca chính:

**03 — Danh sách cho sinh viên (`200`)**

```json
{"data":{"assignments":[
  {"id":1,"title":"Bai tap REST API","isOpen":true},
  {"id":2,"title":"Bai tap SignalR","isOpen":true},
  {"id":3,"title":"Bai tap GraphQL","isOpen":false}
]}}
```

**04 — Bảng điều khiển giảng viên (`200`)**

```json
{"data":{"assignments":[
  {"id":1,"title":"Bai tap REST API","dueDate":"2026-03-15","submissionCount":2},
  {"id":2,"title":"Bai tap SignalR","dueDate":"2026-03-22","submissionCount":1},
  {"id":3,"title":"Bai tap GraphQL","dueDate":"2026-03-29","submissionCount":0}
]}}
```

**05 — Trường `score` không hợp lệ (`400`)**

```json
{"errors":[{"message":"Truong khong ho tro: score. Kieu: Assignment."}]}
```

Client in hai khối `HTTP 200` rồi `HTTP 400` với thông báo lỗi; không in `data` cho ca lỗi.

## Phá thử — 8 ca

Các dự đoán được ghi ở ca 09–16 của `requests.http`; cột kết quả lấy từ HTTP chạy thực tế trên API sau khi làm BT1–BT2 và phần mở rộng.

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| 09. `{ assignments { Title } }` | 400, tên sai hoa/thường | `400`: `Truong khong ho tro: Title. Kieu: Assignment.` | `Title` không phải `title`. |
| 10. `{ assignments { title submissions { status } } }` | 200, lượt nộp chỉ có `status` | `200`: các danh sách trạng thái lần lượt `[received, graded]`, `[processing]`, `[]` | BT2 đã hỗ trợ selection set lồng; bản Regex trong giáo trình chưa hỗ trợ. |
| 11. `{ assignment(id: 1) { title } }` | 200, trả tên bài 1 | `200`: `data.assignment.title` là `Bai tap REST API` | Phần mở rộng có `assignment(id: ID!)`; bản cơ bản chưa có argument. |
| 12. `{ assignments { id id title } }` | 200, một khóa `id` trên mỗi bài | `200`: ba mục chỉ có `id` và `title`, không lặp khóa | Gộp các yêu cầu trùng cùng khóa phản hồi. |
| 13. `query { banana { id } assignments { id } }` | 400, không có `data` | `400`: `Truong khong ho tro: banana. Kieu: Query.` | Parser đọc cả hai trường gốc; executor từ chối trường lạ thay vì bỏ qua như bản Regex. |
| 14. POST thiếu `Content-Type` | 415 | `415`: `Content-Type phai la application/json.` | API kiểm tra loại nội dung trước khi đọc JSON. |
| 15. `GET /graphql?query=…` | 405 | `405`, thân rỗng | Routing chỉ cho phép POST tại `/graphql`. |
| 16. Thân `{"q":"{ assignments { id } }"}` | 400, thiếu `query` | `400`: `Truy van GraphQL khong duoc rong.` | `q` không phải trường `query`. |

## Bài tập cuối chương

- **BT1:** Ca 07 trả `id`, `title`, `maxPoints`; cả ba bài mẫu có điểm tối đa `100`.
- **BT2:** Ca 08 trả hai cấp `assignments → submissions`, với `studentCode` và `status`; bài 3 trả `submissions: []`. Ca 21 xác nhận trường con lạ vẫn bị từ chối.
- **Phần mở rộng:** Ca 17 trả hai alias `dangMo` (bài 1, 2) và `daDong` (bài 3); ca 18 truyền `id` và `status` qua `variables` và chỉ trả lượt `SV002/graded`. Ca 22–24 từ chối nộp vào bài đóng, ghi `SV003/received` vào bài 2 rồi đọc lại `submissionCount: 2`. Dữ liệu không lưu xuống đĩa.

### BT3 — Đo kích thước và thời gian

Một lượt chạy thật cùng máy, trên dữ liệu mới khởi động. Với danh sách sinh viên (`id`, `title`, `isOpen`), REST trả **632 byte**, GraphQL trả **175 byte**. BT3 chỉ cần `id`, `title`; client dùng cùng một `HttpClient`, khởi động trước, rồi gọi tuần tự 10 lượt cho mỗi cơ chế. Đếm byte thân phản hồi thực đọc, không tính header hay body gửi đi; thời gian tính cả lượt HTTP, đọc và kiểm tra JSON, không tính khởi động/in console.

| 10 lượt đo | Tổng byte | Tổng thời gian |
|---|---:|---:|
| `GET /api/assignments` | 6.320 | 6,164 ms |
| `POST /graphql` với `{ assignments { id title } }` | 1.320 | 5,373 ms |

REST trả cả mô tả, ngày hạn, trạng thái, điểm tối đa và lượt nộp mặc dù màn hình không dùng. GraphQL giảm byte trong mẫu này; thời gian trên localhost dao động giữa các lần chạy và không chứng minh GraphQL luôn nhanh hơn.

### BT4 — Thiết kế SDL cho bảng điều khiển giảng viên (không cài đặt)

```graphql
type Query {
  dashboard(courseId: ID!): [Assignment!]!
}

type Assignment {
  id: ID!
  title: String!
  dueDate: String!
  submissionCount: Int!
  gradedRate: Float!
  lateStudents: [Student!]!
}

type Student {
  code: String!
  fullName: String!
}
```

`gradedRate` là số lượt đã chấm chia cho tổng lượt nộp (từ 0 đến 1; bằng 0 khi chưa có lượt nộp). `lateStudents` là các sinh viên có lượt nộp sau hạn; cần lưu thời điểm nộp và nối hồ sơ sinh viên, chưa có trong dữ liệu mẫu. Màn hình có thể gửi một truy vấn:

```graphql
query {
  dashboard(courseId: "PTUDPT") {
    title dueDate submissionCount gradedRate
    lateStudents { code fullName }
  }
}
```

**Giới hạn của bản học tập:** Một operation trên mỗi request; chỉ hỗ trợ biến kiểu `ID`, `String`, `Boolean` và một trường gốc cho mutation. Không hỗ trợ fragment, directive, introspection hoặc giá trị mặc định của biến. BT4 là thiết kế riêng, không nằm trong SDL đang phục vụ ở `/graphql/schema`.
