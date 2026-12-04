# Bài 4: Các kiểu API phía máy khách – REST và GraphQL

* **Sinh viên thực hiện:** Triệu Văn Huy
* **Mã sinh viên:** dtc245200686
* **Lớp:** CNTTK23D

---

## 1. Kiến trúc và Cấu trúc thư mục

Thư mục `bai4` gồm hai giải pháp (solution) độc lập chạy trên cổng khác nhau để minh họa từ cơ chế lõi đến ứng dụng thực tế EduSubmit:
* **`BookGraphql/` (Cổng `5200`):** Cài đặt thủ công máy chủ và máy khách GraphQL tối giản (Regex phân tích trường, kiểm tra 4 nấc, định hình dữ liệu qua `Dictionary`).
* **`GraphqlSubmissionSystem/` (Cổng `5000`):** Áp dụng GraphQL vào hệ thống quản lý bài tập EduSubmit với bộ thực thi tách riêng `SimpleGraphqlExecutor.cs`, bổ sung trường `maxPoints` (BT1) và điểm cuối REST `/api/assignments` để đo so sánh hiệu năng.

---

## 2. Thiết kế (5 câu hỏi thiết kế GraphQL cho EduSubmit)

1. **Màn hình cần trường nào?**
   * *Màn hình danh sách bài tập cho sinh viên:* chỉ lấy `id`, `title`, `isOpen` để tối ưu băng thông.
   * *Màn hình bảng điều khiển giảng viên:* lấy `id`, `title`, `dueDate`, `submissionCount`, `maxPoints`.
2. **Kiểu dữ liệu và quan hệ là gì?**
   * Kiểu `Assignment { id: ID!, title: String!, description: String, dueDate: String, isOpen: Boolean!, maxPoints: Int!, submissionCount: Int! }`.
   * Quan hệ: Một `Assignment` có danh sách nhiều `Submission { studentCode: String!, status: String! }`.
3. **Điểm vào (Entry point) ở đâu?**
   * Điểm vào đọc dữ liệu là `Query.assignments`, truy cập thông qua một điểm cuối duy nhất `POST /graphql`.
4. **Resolver lấy dữ liệu từ đâu?**
   * Các trường `id`, `title`, `description`, `isOpen`, `maxPoints` đọc trực tiếp từ thuộc tính của đối tượng `Assignment` trong bộ nhớ.
   * Trường `dueDate` được định dạng từ `DateOnly` sang chuỗi `"yyyy-MM-dd"`.
   * Trường tính ra `submissionCount` được resolver đếm trực tiếp từ `assignment.Submissions.Count`.
5. **Lỗi và giới hạn xử lý thế nào?**
   * Truy vấn rỗng, sai cú pháp `assignments { ... }`, hoặc hỏi trường không nằm trong lược đồ hỗ trợ (`score`, `Title`...) trả về mã `400 Bad Request` kèm mảng `errors` mô tả chi tiết.
   * Truy vấn hợp lệ trả về `200 OK` cùng đối tượng `data` chỉ chứa đúng các trường được yêu cầu.

---

## 3. Giải thích kỹ thuật

* **Vì sao dùng `Dictionary<string, object?>` ở phía máy chủ?**
  * Trong GraphQL, tập hợp trường trả về thay đổi linh hoạt theo từng truy vấn của máy khách. Nếu dùng một `record` hoặc `class` cố định, khi tuần tự hóa sang JSON sẽ sinh ra các khóa không được hỏi với giá trị `null` (vẫn gây truy xuất thừa). Dùng `Dictionary<string, object?>` giúp bộ phân giải chỉ thêm đúng các khóa được hỏi vào từ điển, đảm bảo hình dạng JSON trả về khớp hoàn toàn với câu truy vấn.
* **Vì sao dùng `JsonElement` ở phía máy khách?**
  * Vì mỗi màn hình gửi một câu truy vấn khác nhau nên cấu trúc JSON nhận về từ `/graphql` không cố định theo một khuôn mẫu duy nhất. Kiểu `JsonElement?` của `System.Text.Json` cho phép máy khách đọc dữ liệu JSON linh hoạt theo từng trường mà không cần khai báo nhiều lớp DTO cứng nhắc cho từng màn hình.
* **Chọn REST hay GraphQL cho hệ thống EduSubmit?**
  * **Giữ lại REST** cho các thao tác nghiệp vụ cốt lõi (tạo bài tập, sinh viên nộp bài, đọc chi tiết một tài nguyên đơn lẻ) vì hợp đồng API rõ ràng, dễ kiểm thử và tận dụng được cơ chế bộ nhớ đệm HTTP (HTTP Caching).
  * **Áp dụng GraphQL** cho bảng điều khiển giảng viên và ứng dụng di động nhiều màn hình, giúp tổng hợp linh hoạt nhiều trường và quan hệ trong một lượt gọi duy nhất, loại bỏ tình trạng truy xuất thừa dữ liệu.

---

## 4. Thí nghiệm phá thử

### 4.1. Phá thử ví dụ `BookGraphql`

| Thao tác kiểm thử | Dự đoán trước khi chạy | Kết quả thật | Giải thích cơ chế |
| :--- | :--- | :--- | :--- |
| Gửi truy vấn `{ books { Title } }` | Lỗi 400 báo không hỗ trợ trường `Title` | `400 Bad Request`: `"Truong khong ho tro: Title..."` | Kiểm tra tên trường phân biệt chữ hoa/thường (`StringComparer.Ordinal`). |
| Gửi truy vấn có tham số `{ book(id: 3) { title } }` | Lỗi 400 báo sai cú pháp | `400 Bad Request`: `"Truy van can co dang..."` | Bản học tập dùng Regex tối giản chưa hỗ trợ argument. |
| Gửi thân yêu cầu rỗng `{ "query": "" }` | Lỗi 400 báo truy vấn rỗng | `400 Bad Request`: `"Truy van GraphQL khong duoc rong."` | Bị chặn ngay ở nấc kiểm tra số 1 của `ExecuteQuery`. |
| Gọi bằng phương thức `GET /graphql` | Lỗi 405 sai phương thức HTTP | `405 Method Not Allowed` | Máy chủ chỉ ánh xạ điểm cuối duy nhất bằng `MapPost("/graphql", ...)`. |

### 4.2. Phá thử dự án chính `EduSubmit GraphQL` (`requests.http`)

| Thao tác kiểm thử | Dự đoán trước khi chạy | Kết quả thật | Giải thích cơ chế |
| :--- | :--- | :--- | :--- |
| Gửi `{ assignments { Title } }` | Lỗi 400 báo trường không hỗ trợ | `400 Bad Request`: `"Truong khong ho tro: Title."` | So sánh tên trường phân biệt hoa/thường (`Ordinal`). |
| Gửi truy vấn lồng `{ assignments { title submissions { status } } }` | Lỗi 400 báo sai dạng truy vấn | `400 Bad Request`: `"Truy van can co dang..."` | Regex một cấp chưa hỗ trợ phân tích cặp ngoặc `{ }` lồng nhau. |
| Gửi trùng trường `{ assignments { id id title } }` | Trả về 200, khóa `id` chỉ xuất hiện 1 lần | `200 OK`, mỗi đối tượng chỉ có 1 khóa `id` và 1 khóa `title` | Hàm `ParseAssignmentFields` dùng `.Distinct()` để lọc trùng trường. |
| Gửi `POST /graphql` nhưng bỏ header `Content-Type` | Lỗi 415 không hỗ trợ định dạng | `415 Unsupported Media Type` | ASP.NET Core Minimal API yêu cầu `application/json` để bind vào `GraphqlRequest`. |
| Gửi sai tên khóa JSON `{ "q": "..." }` | Lỗi 400 báo truy vấn rỗng | `400 Bad Request`: `"Truy van GraphQL khong duoc rong."` | `GraphqlRequest` mong đợi khóa `"query"`, nên `request.Query` nhận giá trị `null`. |

---

## 5. Kết quả chạy thực tế

### 5.1. Ví dụ luyện tập `BookGraphql` (Cổng 5200)
* Máy khách gửi 3 truy vấn tới cùng một điểm cuối `POST /graphql`: truy vấn rút gọn (2 trường `id`, `title`), truy vấn đầy đủ (5 trường) và truy vấn lỗi hỏi trường `price`.

![Kết quả chạy BookGraphql](ket-qua-bookgraphql.png)
> **Chú thích ảnh 1:** Màn hình Terminal chạy `BookGraphql.Client` hiển thị 3 khối kết quả tương ứng với 3 truy vấn gửi lên cùng một URL `http://localhost:5200/graphql`.

### 5.2. Dự án chính `GraphqlSubmissionSystem` (Cổng 5000) & So sánh kích thước Byte
* Máy khách gửi truy vấn danh sách gọn cho sinh viên, truy vấn bảng điều khiển giảng viên (có trường tính ra `submissionCount` và trường `maxPoints` của BT1), truy vấn lỗi (`score`), đồng thời đo so sánh kích thước phản hồi giữa REST (`GET /api/assignments`) và GraphQL (`POST /graphql`).

![Kết quả chạy EduSubmit GraphQL](ket-qua-edusubmit.png)
> **Chú thích ảnh 2:** Màn hình Terminal chạy `Submission.GraphqlClient` hiển thị dữ liệu 2 màn hình khác nhau từ cùng điểm cuối `/graphql`, xử lý lỗi 400 và kết quả đo dung lượng byte (GraphQL nhẹ hơn REST ~65%).