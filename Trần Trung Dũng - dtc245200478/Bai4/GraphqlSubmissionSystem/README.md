# Bài 4 - EduSubmit GraphQL

`GraphqlSubmissionSystem` là dự án độc lập với `BookGraphql`, gồm máy chủ Minimal API và máy khách console. Dự án giữ REST để đọc tài nguyên đầy đủ, đồng thời thêm GraphQL để mỗi màn hình chọn trường cần nhận. Không dùng gói GraphQL bên ngoài; dữ liệu mẫu nằm trong bộ nhớ.

## Chạy

Từ thư mục `Bai4/GraphqlSubmissionSystem`:

```powershell
dotnet build .\GraphqlSubmissionSystem.slnx
```

Terminal 1 - API:

```powershell
dotnet run --project .\src\Submission.GraphqlApi --urls http://localhost:5000
```

Terminal 2 - client:

```powershell
dotnet run --project .\src\Submission.GraphqlClient -- http://localhost:5000
```

`requests.http` có REST, hai truy vấn GraphQL hợp lệ, truy vấn lỗi và các ca phá thử. Client in hai hình dạng JSON, lỗi `score`, rồi đo số byte của phần thân phản hồi REST và GraphQL cho danh sách sinh viên.

## Thiết kế

1. **Màn hình và trường:** danh sách sinh viên cần `id`, `title`, `isOpen`; bảng điều khiển giảng viên cần `id`, `title`, `dueDate`, `submissionCount`. Bài tập BT1 bổ sung `maxPoints`.
2. **Kiểu và quan hệ:** mỗi `Assignment` có nhiều `Submission`. Lược đồ phẳng dùng trong bài:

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

3. **Điểm vào:** `Query.assignments`, nhận qua `POST /graphql`. Bản giáo trình không dùng argument.
4. **Resolver:** `id`, `title`, `description`, `isOpen`, `maxPoints` đọc từ record; `dueDate` chuyển sang `yyyy-MM-dd`; `submissionCount` đếm `Submissions`.
5. **Lỗi:** query rỗng, sai dạng hoặc tên trường ngoài danh sách được hỗ trợ trả HTTP 400 với `errors`; query hợp lệ trả HTTP 200 với `data`.

`GET /api/assignments` giữ nguyên hình dạng REST đầy đủ để so sánh lượng dữ liệu với GraphQL. Dự án không thay REST: REST phù hợp cho thao tác cốt lõi có hợp đồng cố định; GraphQL phù hợp cho màn hình tổng hợp cần các tổ hợp trường thay đổi.

## Vì sao dùng `Dictionary` và `JsonElement`

`Dictionary<string, object?>` chỉ thêm những trường GraphQL được hỏi, nên JSON không mang theo các trường dư. Client đọc `data` bằng `JsonElement`, vì hình dạng phản hồi thay đổi theo query và không cần DTO riêng cho từng màn hình.

## Đo kích thước phản hồi

Client gọi `GET /api/assignments` và gửi query gọn `{ id title isOpen }` tới `/graphql`. Phép đo chỉ tính byte của phần thân phản hồi, không tính header hay request body. Với ba assignment mẫu hiện tại, kết quả chạy là:

| REST | GraphQL | Giảm |
|---:|---:|---:|
| 618 byte | 175 byte | 71,7% |

Số byte thay đổi nếu dữ liệu mẫu thay đổi. GraphQL giảm dữ liệu nhận về vì không gửi `description`, `dueDate` và danh sách `submissions`.

## Các ca phá thử đã chạy

| Thao tác | Dự đoán | Kết quả thực tế | Giải thích |
|---|---|---|---|
| `{ assignments { Title } }` | 400 | 400, `Title` không được hỗ trợ | Tên trường phân biệt hoa thường. |
| Query rỗng | 400 | 400, `Truy van GraphQL khong duoc rong.` | Kiểm tra đầu tiên của executor. |
| `{ assignments { title submissions { status } } }` | 400 | 400, sai dạng query hỗ trợ | Chưa phân tích selection set lồng. |
| `{ assignment(id: 1) { title } }` | 400 | 400, sai dạng query hỗ trợ | Chưa hỗ trợ root field đơn/argument. |
| `{ assignments { id id title } }` | 200 | 200; `id` xuất hiện một lần | Parser loại trường trùng. |
| `banana` cùng `assignments` | 200 | 200; trả `assignments` | Regex chỉ tìm root `assignments`, bỏ qua root khác. |
| Body dùng khóa `q` | 400 | 400, query rỗng | Model binding không tìm thấy khóa `query`. |
| Thiếu `Content-Type` | 415 | 415 | ASP.NET Core không bind body thành JSON. |
| `GET /graphql?query=...` | 405 | 405 | Chỉ ánh xạ POST. |

## Giới hạn

`SimpleGraphqlExecutor` dùng Regex cho bài tập, không phải parser GraphQL đầy đủ. Nó hỗ trợ danh sách trường phẳng ở `assignments { ... }`; chưa hỗ trợ trường lồng, argument, variable, alias, mutation, phân trang hoặc cơ sở dữ liệu. Dự án thật nên dùng Hot Chocolate hoặc GraphQL.NET.
