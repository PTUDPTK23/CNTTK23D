# Bài 4 - REST và GraphQL

Hai solution .NET độc lập minh họa một GraphQL executor nhỏ để học cách kiểm tra field và chọn hình dạng phản hồi. Đây là parser phục vụ các truy vấn mẫu trong bài, không thay thế một GraphQL server đầy đủ.

## Chạy

Yêu cầu .NET 8 SDK trở lên. Mở terminal tại thư mục `Bai4`.

### BookGraphql

Terminal 1: `dotnet run --project BookGraphql/src/BookGraphql.Api`

Terminal 2: `dotnet run --project BookGraphql/src/BookGraphql.Client`

API lắng nghe `http://localhost:5200`; GraphQL dùng `POST /graphql`, trang gốc `GET /`.

### GraphqlSubmissionSystem

Terminal 1: `dotnet run --project GraphqlSubmissionSystem/src/Submission.GraphqlApi`

Terminal 2: `dotnet run --project GraphqlSubmissionSystem/src/Submission.GraphqlClient`

API lắng nghe `http://localhost:5000`; GraphQL dùng `POST /graphql`; REST so sánh tại `GET /api/assignments`.

## Thiết kế BookGraphql

1. **GraphQL là gì?** Một ngôn ngữ truy vấn API và mô hình thực thi cho phép client chỉ định dữ liệu cần nhận.
2. **Vì sao dùng một endpoint?** Cùng một URL tiếp nhận nhiều hình dạng query; server không cần tạo route cho từng tổ hợp field.
3. **Khác REST ra sao?** REST thường biểu diễn tài nguyên bằng nhiều URL và response theo endpoint; GraphQL thường có một endpoint và response theo selection của query.
4. **Vì sao chỉ trả field được hỏi?** Giảm dữ liệu truyền qua mạng và tránh gửi thừa cho client.
5. **Giới hạn demo?** Executor tự viết nhận diện một tập cú pháp nhỏ, chưa triển khai schema introspection, variables, fragments hay toàn bộ chuẩn GraphQL.

`Dictionary<string, object>` phù hợp để dựng object response linh hoạt theo field do query chọn. Client dùng `JsonElement` vì hình dạng JSON thay đổi giữa query gọn và query đầy đủ; client có thể đọc mà không cần một DTO cứng cho mọi response.

Sách có `id`, `title`, `author`, `year`, `genre`, `maxPoints`. Query `{ books { id title } }` chỉ trả `id` và `title`. Tên field có phân biệt hoa thường; `Title` hoặc `price` bị từ chối HTTP 400.

## Thiết kế EduSubmit

Student xem `id`, `title`, `isOpen`; giảng viên xem `id`, `title`, `dueDate`, `submissionCount`. Assignment chứa nhiều Submission; `submissionCount` được tính từ danh sách submission hiện có. Ngày dùng định dạng `yyyy-MM-dd`. Query GraphQL chỉ đọc dữ liệu. Một endpoint `POST /graphql` phục vụ hai góc nhìn; endpoint REST `/api/assignments` được giữ để so sánh payload.

### REST và GraphQL trong EduSubmit

REST phù hợp endpoint tài nguyên ổn định, tận dụng cache HTTP và quy ước phổ biến. GraphQL có lợi khi student và giảng viên cần các tập field khác nhau, vì client chỉ lấy field cần thiết. Với hệ thống lớn, GraphQL cần kiểm soát độ sâu, quyền truy cập từng field, giới hạn chi phí query và schema rõ ràng; demo này chỉ phục vụ minh họa học tập.

## HTTP và thí nghiệm

Các request có thể chạy trong `requests.http` bằng REST Client extension của VS Code. Client console cũng gửi ba query (gọn, đầy đủ, field sai) và ghi status cùng số byte body thực nhận.

| Thí nghiệm / thao tác | Dự đoán | Quan sát khi chạy | Giải thích |
|---|---|---|---|
| Query gọn chỉ chọn id/title | HTTP 200, response ít field và byte hơn | HTTP 200, 191 bytes | Server chiếu đúng field selection |
| Query toàn bộ field hỗ trợ | HTTP 200, nhiều dữ liệu hơn | HTTP 200, 541 bytes | Selection gồm author/year/genre/maxPoints |
| Field `price` không tồn tại | HTTP 400 cùng errors | HTTP 400, body lỗi 54 bytes | Executor xác thực tên field trước khi tạo response |
| Field `Title` sai chữ hoa | HTTP 400 | HTTP 400 | Tên field phân biệt hoa thường |
| Query rỗng hoặc JSON sai | HTTP 400 | Cả hai HTTP 400 | Không có query hợp lệ để thực thi |
| GET `/graphql` | HTTP 405 | HTTP 405 | Endpoint chỉ đăng ký POST |
| POST thiếu Content-Type JSON | HTTP 415 | HTTP 415 | API kiểm tra media type trước khi parse body |
| Student query so với REST danh sách | GraphQL student nhỏ hơn | Student GraphQL 123 bytes; REST 504 bytes | Selection gọn bỏ description, dueDate và submissions |
| Instructor dashboard | HTTP 200 | HTTP 200, 270 bytes | `submissionCount` tính từ danh sách submissions |
| Field `score` trong EduSubmit | HTTP 400 | HTTP 400, body lỗi 54 bytes | Field không thuộc view được hỗ trợ |

Số byte đo từ body response thực tế trên .NET SDK 10.0.202; giá trị có thể khác nếu đổi serializer hoặc dữ liệu mẫu.

## Chạy từng solution

```powershell
dotnet build BookGraphql/BookGraphql.slnx
dotnet build GraphqlSubmissionSystem/GraphqlSubmissionSystem.slnx
```

Thư mục `bin/` và `obj/` bị loại khỏi Git bằng `.gitignore`.
