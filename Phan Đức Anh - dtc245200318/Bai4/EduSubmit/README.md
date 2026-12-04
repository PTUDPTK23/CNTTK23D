# EduSubmit GraphQL - Bài 4, Phần 3

**Sinh viên:** Phan Đức Anh  
**MSSV:** DTC245200318  
**Lớp:** CNTT K23D  
**Học phần:** Phát triển ứng dụng phân tán

Phần này thêm GraphQL cho hai màn hình đọc danh sách bài tập: danh sách gọn cho sinh viên và bảng điều khiển giảng viên. REST vẫn cung cấp tài nguyên đầy đủ tại `GET /api/assignments`. Cả hai giao diện dùng cùng một bộ dữ liệu ba bài tập trong bộ nhớ.

## Chạy

Yêu cầu .NET 10 SDK; không cần gói NuGet ngoài.

```powershell
dotnet build GraphqlSubmissionSystem/GraphqlSubmissionSystem.slnx
```

Terminal 1:

```powershell
dotnet run --project GraphqlSubmissionSystem/src/Submission.GraphqlApi --urls http://localhost:5000
```

Terminal 2:

```powershell
dotnet run --project GraphqlSubmissionSystem/src/Submission.GraphqlClient -- http://localhost:5000
```

Các request thủ công nằm trong [requests.http](GraphqlSubmissionSystem/requests.http).

## Tám bước thực hiện

1. Solution `GraphqlSubmissionSystem` có API và Client độc lập.
2. API khai báo `Assignment`, `Submission` và ba bài tập mẫu trong bộ nhớ.
3. `MapPost("/graphql")` nhận mọi truy vấn GraphQL; REST `GET /api/assignments` dùng để đối chiếu byte.
4. `SimpleGraphqlExecutor.Execute` kiểm tra query rỗng, selection và trường theo danh sách hỗ trợ.
5. Resolver định dạng `dueDate`, tính `submissionCount` từ `Submissions.Count`, và hỗ trợ thêm `maxPoints` theo BT1.
6. Client có hai truy vấn màn hình và một truy vấn lỗi; kiểm tra status và errors trước data.
7. Client đo kích thước JSON UTF-8 từ REST và GraphQL cho danh sách gọn.
8. `requests.http`, bảng phá thử, README và PR bao phủ các yêu cầu nộp.

## Năm câu hỏi thiết kế

1. **Trường nào?** Danh sách sinh viên cần `id`, `title`, `isOpen`; bảng giảng viên cần `id`, `title`, `dueDate`, `submissionCount`.
2. **Kiểu và quan hệ?** Assignment có `id`, `title`, `description`, `dueDate`, `isOpen`, `maxPoints`, `submissions`; submission gồm `studentCode`, `status`. Resolver tính số submission cho từng Assignment.
3. **Điểm vào?** Mọi truy vấn đi qua `POST /graphql`; truy vấn gốc hiện hỗ trợ là `assignments`.
4. **Resolver?** Các trường cơ bản đọc thuộc tính record; `dueDate` định dạng `yyyy-MM-dd`; `submissionCount` tính từ `Submissions.Count`; `maxPoints` là trường thêm theo BT1.
5. **Lỗi?** Truy vấn rỗng, sai dạng, hoặc yêu cầu trường không hỗ trợ trả HTTP 400 với `errors`; truy vấn hợp lệ trả HTTP 200 với `data`.

## Vì sao dùng `Dictionary` và `JsonElement`?

`Dictionary<string, object?>` giúp máy chủ chỉ tạo các khóa mà máy khách đã chọn. Một DTO cố định sẽ khó diễn tả nhiều hình dạng kết quả từ cùng `/graphql`. Client giữ phần `data` trong `JsonElement` vì danh sách gọn và bảng điều khiển có các trường khác nhau; không cần tạo một record client cho mọi truy vấn. Client kiểm tra mã HTTP và `errors` trước khi in `data`.

## So sánh REST và GraphQL

| Cách gọi | Màn hình | Hình dạng |
| --- | --- | --- |
| REST `GET /api/assignments` | Tài nguyên đầy đủ, dễ dùng cache HTTP và hợp với thao tác CRUD | Mọi trường và danh sách submission |
| GraphQL `POST /graphql` | Danh sách hoặc bảng tổng hợp cần tổ hợp trường khác nhau | Chỉ có các trường được chọn; `submissionCount` tính ở resolver |

GraphQL không thay REST. Bài giữ REST cho thao tác tài nguyên cốt lõi và thêm GraphQL cho màn hình tổng hợp. Đo byte trong client dựa trên phản hồi JSON thật ở lần chạy, vì vậy số đo thay đổi nếu sửa dữ liệu mẫu.

## Kết quả chạy thật

- `dotnet build GraphqlSubmissionSystem.slnx`: thành công, 0 warning, 0 error.
- Truy vấn danh sách sinh viên và bảng điều khiển đều trả HTTP 200 với đúng các trường đã chọn. `submissionCount` lần lượt là 2, 1, 0.
- Trường sai, query rỗng, sai hoa thường, body sai khóa, truy vấn lồng và argument trả HTTP 400 cùng `errors`; GET `/graphql` trả 405; thiếu `Content-Type` trả 415.
- Bản dữ liệu hiện tại đo được REST **629 byte** và GraphQL **189 byte** cho danh sách gọn (GraphQL ít hơn khoảng 70%). Thay đổi nội dung mẫu sẽ làm số byte đổi.
- BT1 thêm `maxPoints` vào record, dữ liệu mẫu, danh sách trường hỗ trợ và resolver; request `4b` trả về 100 điểm cho mỗi bài.

## Hai truy vấn màn hình

```graphql
# Danh sách sinh viên
query { assignments { id title isOpen } }

# Bảng điều khiển giảng viên
query { assignments { id title dueDate submissionCount } }
```

## Bảng phá thử EduSubmit

| Thao tác | Dự đoán trước khi chạy | Kết quả quan sát | Giải thích |
| --- | --- | --- | --- |
| `{ assignments { Title } }` | 400, sai tên trường | 400, `Truong khong ho tro: Title` | Tên trường phân biệt hoa thường. |
| `{ assignments { title submissions { status } } }` | 400, selection lồng chưa hỗ trợ | 400, yêu cầu dạng `assignments { ... }` | Executor chỉ đọc selection một cấp. |
| `{ assignment(id: 1) { title } }` | 400, root field không hỗ trợ | 400, yêu cầu dạng `assignments { ... }` | Bản này không hỗ trợ argument. |
| `{ assignments { id id title } }` | 200, `id` xuất hiện một lần | 200, `id` xuất hiện một lần | `Distinct` bỏ trường lặp. |
| `query { banana { id } assignments { id } }` | Parser Regex chỉ tìm `assignments`, có thể bỏ qua `banana` | 200 và trả danh sách id | Giới hạn Regex; parser chuẩn sẽ từ chối root field lạ. |
| POST thiếu `Content-Type` | 415 | 415 Unsupported Media Type | JSON model binding của ASP.NET Core. |
| `GET /graphql` | 405 | 405 Method Not Allowed | Điểm cuối GraphQL chỉ nhận POST. |
| `{ "q": "query { assignments { id } }" }` | Query bị null, 400 | 400, truy vấn GraphQL rỗng | Sai tên thuộc tính request. |

## Giới hạn

Executor dùng Regex nên chưa phải máy chủ GraphQL chuẩn: chưa có AST, argument, variables, truy vấn lồng, mutation hoặc giới hạn độ sâu. Dữ liệu chỉ nằm trong bộ nhớ và sẽ mất khi khởi động lại API.
