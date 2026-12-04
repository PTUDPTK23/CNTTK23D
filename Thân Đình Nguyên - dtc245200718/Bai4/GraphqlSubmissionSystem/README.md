# EduSubmit GraphQL

Ứng dụng gồm Submission.GraphqlApi và Submission.GraphqlClient.

## Chạy chương trình

Tại thư mục GraphqlSubmissionSystem, chạy API:

dotnet run --project src/Submission.GraphqlApi --no-launch-profile -- --urls http://localhost:5000

Mở terminal thứ hai để chạy Client:

dotnet run --project src/Submission.GraphqlClient

## Tiến độ

- [x] Tạo solution và hai project.
- [x] Thêm ba bài tập mẫu và đường dẫn `/graphql`.
- [ ] Xử lý truy vấn trong SimpleGraphqlExecutor.
- [ ] Viết Client, requests.http và bảng phá thử.
## Thiết kế

1. **Hai màn hình cần trường nào?** Danh sách sinh viên cần `id`, `title`, `isOpen`. Bảng điều khiển giảng viên cần `id`, `title`, `dueDate`, `submissionCount`. Mỗi màn hình tự chọn các trường cần dùng.
2. **Kiểu dữ liệu và quan hệ?** `Assignment` có `id`, `title`, `description`, `dueDate`, `isOpen` và `submissionCount`. Một `Assignment` có nhiều `Submission`.
3. **Điểm vào của truy vấn?** Client gửi `POST /graphql` với truy vấn `Query.assignments`. Bản này chưa nhận tham số lọc.
4. **Các trường được xử lý thế nào?** Những trường thông thường lấy từ thuộc tính của bài tập; `dueDate` được định dạng `yyyy-MM-dd`; `submissionCount` được tính bằng số lượt nộp thuộc bài tập đó.
5. **Xử lý lỗi?** Truy vấn hợp lệ trả `200` cùng `data`. Truy vấn rỗng, sai dạng hoặc có trường không hỗ trợ trả `400` cùng `errors`.

### Vì sao dùng Dictionary và JsonElement?

API dùng `Dictionary<string, object?>` để tạo từng đối tượng kết quả theo đúng danh sách trường client yêu cầu. Nhờ vậy, truy vấn chỉ chọn `id` và `title` sẽ không gửi các trường khác. Client dùng `JsonElement` để đọc phản hồi JSON có hình dạng thay đổi theo từng truy vấn, đồng thời kiểm tra `errors` trước khi đọc `data`.

### Chọn REST hay GraphQL?

REST phù hợp với các thao tác có dữ liệu trả về cố định. GraphQL phù hợp với hai màn hình EduSubmit cần các nhóm trường khác nhau: sinh viên xem danh sách gọn, giảng viên xem hạn nộp và số lượt nộp. Trong lần chạy này, phản hồi REST là **593 byte**, còn truy vấn GraphQL cho danh sách sinh viên là **189 byte**.

## Phá thử

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| Truy vấn `id title isOpen` | 200 | 200, trả 3 bài tập | Các trường đều được hỗ trợ |
| Truy vấn `id score` | 400 | 400, báo không hỗ trợ `score` | `score` không có trong danh sách trường hợp lệ |
| Gửi truy vấn rỗng | 400 | 400, báo truy vấn không được rỗng | API kiểm tra nội dung trước khi xử lý |
| Truy vấn trường `Title` | 400 | 400, báo không hỗ trợ `Title` | Tên trường phân biệt chữ hoa và chữ thường |
| `GET /graphql` | 405 | 405 Method Not Allowed | Đường dẫn này nhận POST |
| POST thiếu `Content-Type` | 415 | 415 Unsupported Media Type | API yêu cầu JSON |