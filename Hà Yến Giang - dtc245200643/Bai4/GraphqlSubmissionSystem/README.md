## EduSubmit GraphQL – Phần 3

## Trả lời câu hỏi
## Thiết kế

### 1. Trường dữ liệu cần trả về
- Danh sách sinh viên: `id`, `title`, `isOpen`.
- Bảng điều khiển giảng viên: `id`, `title`, `dueDate`, `submissionCount`.

### 2. Kiểu dữ liệu và quan hệ
- `Assignment` gồm: `id`, `title`, `description`, `dueDate`, `isOpen`, `submissionCount`.
- Một `Assignment` có nhiều `Submission`.

### 3. Điểm vào GraphQL
- Sử dụng `Query.assignments` để lấy danh sách bài tập.
- Không sử dụng tham số trong phiên bản này.
- API nhận truy vấn bằng phương thức `POST` tại `/graphql`.

### 4. Resolver
- Các trường dữ liệu được đọc từ thuộc tính của đối tượng `Assignment`.
- `dueDate` được định dạng theo `yyyy-MM-dd`.
- `submissionCount` được tính bằng số lượng phần tử trong danh sách `Submissions`.

### 5. Xử lý lỗi
- Truy vấn rỗng, sai cấu trúc hoặc chứa trường không hỗ trợ sẽ trả về HTTP 400 kèm `errors`.
- Truy vấn hợp lệ trả về HTTP 200 kèm `data`.

## Kết quả chạy
## Bước 1
![Build succeeded, 0 Error(s)](img/buoc1.png)

## Bước 2–3 
![Khởi tạo dữ liệu và kiểm thử API GraphQL](img/buoc2-3.png)

## Bước 4
![Kiểm tra truy vấn GraphQL](img/buoc4.png)

## Bước 5
![Xử lý và định dạng dữ liệu GraphQL](img/buoc5.png)

## Bước 6
![Máy khách GraphQL – Hai màn hình và truy vấn lỗi](img/buoc6.png)

## Bước 7
![So sánh kích thước phản hồi REST và GraphQL](img/buoc7.png)

## Bước 8
| Thao tác | Dự đoán | Kết quả thực tế | Giải thích |
|---|---|---|---|
| `{ assignments { Title } }` | HTTP 400 |  | Phân biệt hoa thường |
| `{ assignments { title submissions { status } } }` | HTTP 400 |  | Chưa hỗ trợ truy vấn lồng |
| `{ assignment(id: 1) { title } }` | HTTP 400 |  | Chưa hỗ trợ argument |
| `{ assignments { id id title } }` | HTTP 200 |  | Distinct loại trường trùng |
| `query { banana { id } assignments { id } }` | HTTP 200 |  | Regex chỉ tìm assignments |
| POST thiếu Content-Type | HTTP 415 |  | Thiếu kiểu nội dung |
| GET /graphql | HTTP 405 |  | API chỉ ánh xạ POST |
| Thân JSON `{"q":"..."}` | HTTP 400 |  | Sai tên thuộc tính Query |

![Kiểm thử các trường hợp lỗi GraphQL](img/buoc8-case5.png)
![Kiểm thử các trường hợp lỗi GraphQL](img/buoc8-case6.png)
![Kiểm thử các trường hợp lỗi GraphQL](img/buoc8-case7.png)
![Kiểm thử các trường hợp lỗi GraphQL](img/buoc8-case8.png)