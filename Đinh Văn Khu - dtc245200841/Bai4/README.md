# Bài 4 – BookGraphql và EduSubmit

Bài thực hành dùng ASP.NET Core Minimal API để tự cài bộ xử lý GraphQL rút gọn. Cả hai API đều nhận `POST /graphql`, kiểm tra tên trường trước khi đọc dữ liệu, chỉ trả các trường được chọn, và trả HTTP 400 cùng `errors` khi truy vấn không hợp lệ.

## Yêu cầu và cấu trúc

- .NET 10 SDK
- Không cần gói NuGet bên ngoài
- `GraphqlSubmissionSystem.sln`: API và console client của BookGraphql, EduSubmit
- `book-requests.http`: 6 ca BookGraphql
- `requests.http`: 10 ca EduSubmit

## Chạy

Từ thư mục gốc:

```powershell
dotnet build GraphqlSubmissionSystem.sln
```

Terminal 1 – BookGraphql API (cổng 5200):

```powershell
dotnet run --project src/BookGraphql.Api --urls http://localhost:5200
```

Terminal 2 – BookGraphql client:

```powershell
dotnet run --project src/BookGraphql.Client -- http://localhost:5200
```

Terminal 3 – EduSubmit API (cổng 5000):

```powershell
dotnet run --project src/Submission.GraphqlApi --urls http://localhost:5000
```

Terminal 4 – EduSubmit client:

```powershell
dotnet run --project src/Submission.GraphqlClient -- http://localhost:5000
```

## Kết quả chính

BookGraphql client gửi ba truy vấn tới cùng `/graphql`: danh sách gọn, danh sách đầy đủ và trường sai `price`. Hai truy vấn đầu chỉ có các khóa được chọn; truy vấn cuối in lỗi 400 trước khi đọc `data`.

EduSubmit client gửi danh sách gọn (`id`, `title`, `isOpen`), bảng giảng viên (`id`, `title`, `dueDate`, `submissionCount`, `maxPoints`) và một truy vấn lỗi `score`. Nó cũng đo kích thước thân phản hồi REST so với GraphQL bằng UTF-8 byte. Số byte phụ thuộc dữ liệu mẫu và serializer; chương trình in kết quả thực tế khi chạy.

## Thiết kế GraphQL EduSubmit

1. Màn hình sinh viên cần `id`, `title`, `isOpen`; bảng giảng viên cần `id`, `title`, `dueDate`, `submissionCount`, `maxPoints`.
2. `Assignment` có nhiều `Submission`; phiên bản bài này trả các trường phẳng của `Assignment`.
3. Điểm vào là `POST /graphql` với `{ "query": "..." }`; REST giữ `GET /api/assignments`.
4. Dữ liệu mẫu nằm trong bộ nhớ. Resolver định dạng ngày, đếm submissions, và trả `maxPoints`.
5. Truy vấn rỗng, sai dạng, hoặc chứa trường lạ trả HTTP 400 và `errors`. Bộ phân tích dùng regex chỉ hỗ trợ dạng `assignments { ... }`, không phải parser GraphQL đầy đủ.

### Vì sao dùng `Dictionary` và `JsonElement`?

Mỗi đối tượng phản hồi được dựng thành `Dictionary<string, object?>`, vì máy khách chọn một tập khóa khác nhau theo màn hình. Khóa không được chọn sẽ vắng khỏi JSON. Client dùng `JsonElement` vì hình dạng `data` thay đổi theo query, không cần một DTO cố định cho từng màn hình.

### Chọn REST hay GraphQL?

Giữ REST cho thao tác lõi có hình dạng ổn định như tạo bài tập, nộp bài và đọc trạng thái. GraphQL phù hợp bảng tổng hợp cần trường khác nhau theo từng màn hình. REST có cache HTTP thuận tiện; GraphQL giảm dữ liệu dư và số lượt gọi cho các màn hình tổng hợp.

## Phá thử EduSubmit

Chạy các ca tương ứng trong `requests.http`. Cột kết quả dự kiến được xác định từ mã; hãy thay bằng kết quả quan sát nếu khác.

| Thao tác | Dự đoán | Kết quả dự kiến | Giải thích |
|---|---|---|---|
| `assignments { id score }` | 400 | `Truong khong ho tro: score.` | `score` không có trong danh sách trường. |
| `assignments { Title }` | 400 | `Truong khong ho tro: Title.` | Tên trường phân biệt hoa thường. |
| query rỗng | 400 | `Truy van GraphQL khong duoc rong.` | Kiểm tra rỗng chạy đầu tiên. |
| `assignment { id }` | 400 | `Truy van can co dang: ...` | Bản đơn giản chỉ nhận root `assignments`. |
| POST thiếu `Content-Type` | 415 | Unsupported Media Type | Model binding cần JSON. |
| GET `/graphql` | 405 | Method Not Allowed | Chỉ ánh xạ POST. |
| `{ "q": "..." }` | 400 | Query rỗng | Request model đọc khóa `query`. |
| `{ assignments { id id title } }` | 200 | Trường `id` xuất hiện một lần | `Distinct` bỏ trường lặp. |

## Phá thử BookGraphql

| Thao tác | Dự đoán | Kết quả dự kiến | Giải thích |
|---|---|---|---|
| `books { id title }` | 200 | Chỉ có `id`, `title` | Máy khách chọn hình dạng dữ liệu. |
| `books { Title }` | 400 | Trường `Title` không hỗ trợ | So khớp phân biệt hoa thường. |
| `books { id price }` | 400 | `Truong khong ho tro: price.` | `price` không nằm trong schema rút gọn. |
| query rỗng | 400 | Thông báo truy vấn rỗng | Chặn trước khi phân tích. |

## Nộp GitHub

Đề lớp yêu cầu một PR duy nhất, tiêu đề `Bai4 - dtc245200841 - Đinh Văn Khu`, và chỉ thay đổi trong thư mục sinh viên. Không đưa `bin/` hoặc `obj/` vào PR.
