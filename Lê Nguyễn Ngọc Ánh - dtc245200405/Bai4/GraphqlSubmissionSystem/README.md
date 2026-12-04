# Bài 4 - EduSubmit GraphQL

Họ tên: Lê Nguyễn Ngọc Ánh. MSSV: dtc245200405. Lớp: CNTTK23D.

## Chạy chương trình

Mở terminal tại thư mục `GraphqlSubmissionSystem`. Cần .NET SDK 10, không cần gói NuGet ngoài.

```powershell
dotnet restore GraphqlSubmissionSystem.slnx -p:NuGetAudit=false
dotnet build GraphqlSubmissionSystem.slnx --no-restore
dotnet run --project src/Submission.GraphqlApi --no-restore --urls http://localhost:5000
```

Giữ API chạy. Mở terminal thứ hai tại cùng thư mục:

```powershell
dotnet run --project src/Submission.GraphqlClient --no-restore -- http://localhost:5000
```

Mở `requests.http` trong VS Code có REST Client, bấm Send Request cho từng khối.

## Thiết kế

1. Trường cần lấy: danh sách sinh viên lấy `id, title, isOpen`; bảng điều khiển giảng viên lấy `id, title, dueDate, submissionCount`.
2. Kiểu và quan hệ: `Assignment` có `id, title, description, dueDate, isOpen, maxPoints` và danh sách `Submission(studentCode, status)`; một bài tập có nhiều lượt nộp.
3. Điểm vào: `Query.assignments`, không có tham số trong bản tối giản; mọi truy vấn đi qua `POST /graphql`. `GET /api/assignments` dùng để so sánh với REST.
4. Resolver: `ShapeAssignment` đọc các thuộc tính, định dạng `dueDate` thành `yyyy-MM-dd`; tính `submissionCount` bằng `assignment.Submissions.Count`.
5. Lỗi: query rỗng, sai dạng hoặc trường không hỗ trợ trả `400` và `errors`; hợp lệ trả `200` và `data`.

Lược đồ đối chiếu, gồm BT1 `maxPoints`:

```graphql
type Assignment {
  id: ID!
  title: String!
  description: String!
  dueDate: String!
  isOpen: Boolean!
  submissionCount: Int!
  maxPoints: Int!
}
type Query {
  assignments: [Assignment!]!
}
```

BT1: `maxPoints` đã được thêm vào record, ba bài tập mẫu (100 điểm mỗi bài), `SupportedAssignmentFields` và nhánh switch của resolver. Request `id title maxPoints` trả đúng ba trường này.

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

Truy van cho bang dieu khien giang vien
HTTP 200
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

Truy van loi - truong khong ho tro
HTTP 400
Loi 400: Truong khong ho tro: score.

So sanh kich thuoc than phan hoi cho man hinh danh sach
REST GET /api/assignments: 636 byte
GraphQL POST /graphql: 189 byte
Giam: 70.28%
```

Kích thước đo trên toàn bộ body phản hồi UTF-8: REST **636 byte**, GraphQL **189 byte**, giảm **70.28%**. REST trả cả `submissions` và `maxPoints`; GraphQL chỉ trả `id, title, isOpen`, có tính cả lớp bao `data/errors`. Đây là so sánh lượng dữ liệu cho cùng màn hình, không phải kết luận GraphQL luôn nhanh hơn REST.

## Phá thử

Dự đoán được ghi trước khi thực hiện kiểm thử. Kết quả dưới đây được đối chiếu bằng request và Client chạy thực tế.

| Thao tác | Dự đoán trước khi chạy | Kết quả thực tế | Giải thích |
| --- | --- | --- | --- |
| Sai hoa thường: `{"query": "{ assignments { Title } }"}` | HTTP 400. Tên trường phân biệt hoa thường. | HTTP 400; Truong khong ho tro: Title. | Tên trường phân biệt hoa thường. |
| Truy vấn lồng chưa hỗ trợ: `{"query": "{ assignments { title submissions { status } } }"}` | HTTP 400. Regex chưa xử lý tập chọn lồng nhau. | HTTP 400; Truy van can co dang: query { assignments { id title } }. | Regex chưa xử lý tập chọn lồng nhau. |
| Argument chưa hỗ trợ: `{"query": "{ assignment(id: 1) { title } }"}` | HTTP 400. Chưa hỗ trợ argument và trường gốc assignment. | HTTP 400; Truy van can co dang: query { assignments { id title } }. | Chưa hỗ trợ argument và trường gốc assignment. |
| Trường trùng: `{"query": "{ assignments { id id title } }"}` | HTTP 200. Distinct loại trường lặp, id chỉ xuất hiện một lần. | HTTP 200; `{"assignments":[{"id":1,"title":"Bai tap REST API"},{"id":2,"title":"Bai tap SignalR"},{"id":3,"title":"Bai tap GraphQL"}]}` | Distinct loại trường lặp, id chỉ xuất hiện một lần. |
| Trường gốc lạ banana: `{"query": "query { banana { id } assignments { id } }"}` | HTTP 200. Giới hạn bản học tập: Regex bỏ qua banana, chỉ xử lý assignments. | HTTP 200; `{"assignments":[{"id":1},{"id":2},{"id":3}]}` | Giới hạn bản học tập: Regex bỏ qua banana, chỉ xử lý assignments. |
| Thiếu Content-Type: `{"query": "{ assignments { id } }"}` | HTTP 415. Model binding yêu cầu Content-Type: application/json. | HTTP 415 | Model binding yêu cầu Content-Type: application/json. |
| Sai method: `GET /graphql?query=test` | HTTP 405. Chỉ đăng ký POST /graphql. | HTTP 405 | Chỉ đăng ký POST /graphql. |
| Sai khóa query: `{"q": "{ assignments { id } }"}` | HTTP 400. Query nhận null khi body dùng khóa q. | HTTP 400; Truy van GraphQL khong duoc rong. | Query nhận null khi body dùng khóa q. |
