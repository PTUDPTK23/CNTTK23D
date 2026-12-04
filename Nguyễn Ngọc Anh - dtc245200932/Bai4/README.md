# Bài 4 — REST và GraphQL

**Nguyễn Ngọc Anh · dtc245200932**

## Cách chạy

Cần .NET SDK 10. Mở thư mục `Bai4`, chạy `dotnet build BookGraphql/BookGraphql.slnx` và `dotnet build GraphqlSubmissionSystem/GraphqlSubmissionSystem.slnx`. Cả hai solution đã build với 0 lỗi và 0 cảnh báo.

Mỗi cặp lệnh chạy ở hai terminal riêng. Khởi động API trước rồi mở máy khách.

| Dự án | Máy chủ | Máy khách |
| --- | --- | --- |
| BookGraphql | `dotnet run --project BookGraphql/src/BookGraphql.Api --urls http://localhost:5200` | `dotnet run --project BookGraphql/src/BookGraphql.Client -- http://localhost:5200` |
| EduSubmit GraphQL | `dotnet run --project GraphqlSubmissionSystem/src/Submission.GraphqlApi --urls http://localhost:5000` | `dotnet run --project GraphqlSubmissionSystem/src/Submission.GraphqlClient -- http://localhost:5000` |

## BookGraphql

Các bước thực hiện và ảnh nằm trong [README của BookGraphql](BookGraphql/README.md). Bộ yêu cầu thử nằm trong [requests.http của BookGraphql](BookGraphql/src/BookGraphql.Api/requests.http).

## Các bước EduSubmit GraphQL

1. Tạo solution với `Submission.GraphqlApi` và `Submission.GraphqlClient`.
2. Tạo dữ liệu bài tập, lượt nộp và REST API để đối chiếu.
3. Thêm `POST /graphql` và lược đồ trường có thể yêu cầu.
4. Phân tích tập trường và từ chối truy vấn sai dạng hoặc chứa trường lạ.
5. Tạo phản hồi theo trường được chọn, tính `submissionCount` và hỗ trợ tập chọn lồng `submissions`.
6. Gửi truy vấn cho hai màn hình và một ca sai từ máy khách.
7. Đo số byte và thời gian phản hồi của REST và GraphQL.
8. Chạy [16 ca HTTP EduSubmit](GraphqlSubmissionSystem/requests.http), ghi kết quả và trả lời câu hỏi.

## Kết quả và thí nghiệm EduSubmit

### Kết quả chạy

Hai kết quả dưới đây trích bài tập đầu tiên từ các phản hồi của cùng điểm cuối `POST /graphql`.

```text
Danh sach sinh vien
{ "id": 1, "title": "Bai tap REST API", "isOpen": true }

Bang dieu khien giang vien
{ "id": 1, "title": "Bai tap REST API", "dueDate": "2026-03-15", "submissionCount": 2 }

Truy van loi
Loi 400: Truong khong ho tro: score.
```

| So sánh phần thân phản hồi | REST | GraphQL |
| --- | ---: | ---: |
| Một lần lấy danh sách sinh viên | 639 byte | 175 byte |
| 10 lần lấy danh sách, GraphQL chọn `id` và `title` | 6.390 byte | 1.320 byte |
| Tổng thời gian của 10 lần trên máy thử | 8,2 ms | 16,9 ms |

Phản hồi GraphQL cho danh sách sinh viên nhỏ hơn **72,6%**. Phép đo 10 lần thực hiện trên cùng máy, có làm nóng và xen kẽ thứ tự. Số byte đo phần thân JSON. Thời gian có thể thay đổi giữa các lần chạy.

Mã HTTP của 16 ca lần lượt là **200, 200, 200, 200, 400, 400, 400, 415, 405, 400, 200, 400, 400, 200, 200, 400**.

### Thí nghiệm EduSubmit

| Thao tác | Dự đoán | Kết quả thực tế | Giải thích |
| --- | --- | --- | --- |
| Hỏi trường `Title` | 400 | 400, trường `Title` không được hỗ trợ | Tên được so sánh theo đúng chữ hoa thường. |
| Hỏi `assignments { title submissions { status } }` | 200 sau khi làm BT2 | 200, mỗi lượt nộp chỉ có `status` | Executor hiểu tập chọn lồng trong `submissions`. |
| Hỏi `assignment(id: 1)` | 400 | 400, truy vấn sai dạng | Điểm vào chỉ là `assignments` và chưa có đối số. |
| Hỏi `id id title` | 200, `id` xuất hiện một lần | 200, mỗi phần tử có `id` và `title` | Các trường trùng được gộp. |
| Hỏi cả `banana` và `assignments` ở cấp gốc | 400 | 400, truy vấn sai dạng | Parser kiểm tra toàn bộ truy vấn và yêu cầu một trường gốc `assignments`. |
| Gửi POST thiếu `Content-Type` | 415 | 415 | Yêu cầu cần khai báo thân JSON. |
| Dùng GET với query string | 405 | 405 | Tuyến GraphQL chỉ dùng POST. |
| Gửi khóa `q` thay cho `query` | 400 | 400, truy vấn không được rỗng | Model binding để `Query` là null. |

Bản EduSubmit đã mở rộng cho BT2 nên ca truy vấn lồng hợp lệ trả 200. Bản này cũng từ chối trường gốc lạ, khác với ví dụ Regex trong slide vốn có thể bỏ qua phần đó.

## Bài tập mở rộng

- **BT1.** Truy vấn `{ assignments { id title maxPoints } }` trả lần lượt 100, 80 và 100 điểm tối đa.
- **BT2.** Truy vấn `{ assignments { title submissions { studentCode status } } }` trả mỗi lượt nộp với đúng hai trường con. Bài tập thứ ba có `submissions: []`.
- **BT3.** Số đo 10 lần nằm trong bảng kết quả. GraphQL gửi ít byte hơn. Trong lần thử trên localhost, thời gian REST thấp hơn nhẹ.
- **BT4.** Lược đồ đề xuất sau mô tả màn hình giảng viên. `gradedRate` nhận giá trị từ 0 đến 1 và có thể tính từ số lượt đã chấm chia tổng lượt, quy ước 0 khi chưa có lượt nào.

```graphql
type Student {
  code: String!
  fullName: String!
}

type AssignmentDashboardItem {
  id: ID!
  title: String!
  dueDate: String!
  submissionCount: Int!
  gradedRate: Float!
  lateStudents: [Student!]!
}

type Query {
  dashboard(courseId: ID!): [AssignmentDashboardItem!]!
}
```

## Năm câu hỏi thiết kế EduSubmit

### 1. Màn hình cần trường nào?

Sinh viên cần `id`, `title`, `isOpen`. Giảng viên cần `id`, `title`, `dueDate`, `submissionCount`.

### 2. Kiểu và quan hệ là gì?

`Assignment` có danh sách `Submission`. Mỗi lượt nộp có `studentCode` và `status`. [Lược đồ SDL EduSubmit](GraphqlSubmissionSystem/schema.graphql) mô tả các kiểu và trường được phép chọn.

### 3. Điểm vào ở đâu?

Máy khách gửi JSON có khóa `query` đến `POST /graphql`. Trường gốc là `Query.assignments`, không có tham số trong project này.

### 4. Resolver lấy dữ liệu từ đâu?

Dữ liệu mẫu nằm trong bộ nhớ. Resolver đọc trực tiếp các thuộc tính, định dạng `dueDate` theo `yyyy-MM-dd`, đếm danh sách để tạo `submissionCount` và chọn trường con khi truy vấn `submissions`.

### 5. Xử lý lỗi và giới hạn thế nào?

Truy vấn rỗng, sai cú pháp hoặc trường lạ trả HTTP 400 có `errors`. Truy vấn hợp lệ trả HTTP 200 có `data`. EduSubmit giới hạn văn bản ở 4.096 ký tự và chỉ cho chọn trường đến hai cấp tính từ bên trong `assignments`. Đây là tập con đọc, hỗ trợ tên trường và tập chọn. Các tính năng argument, variable, alias, mutation và introspection nằm ngoài hai API thực hành. Hai API dùng mảng chuỗi `errors` theo quy ước của bài.

## Ba câu hỏi đầu giờ

### 1. Một API có phục vụ được màn hình cần 2 trường và màn hình cần 5 trường không?

Có. Hai màn hình gửi hai tập chọn đến cùng `/graphql`. BookGraphql minh họa trực tiếp bằng một truy vấn hai trường và một truy vấn năm trường.

### 2. Chi tiết lượt nộp cần dữ liệu từ bốn tài nguyên thì gọi mấy lần?

Theo bốn endpoint riêng trong đề, REST cần bốn yêu cầu. Nếu gọi nối tiếp và mỗi yêu cầu mất 100 ms thì tổng khoảng 400 ms. Một truy vấn GraphQL có thể lấy dữ liệu trong một lượt nếu lược đồ có đủ quan hệ và resolver.

### 3. Khi nào thêm GraphQL và dùng REST cho việc gì?

Thêm GraphQL khi nhiều màn hình cần chọn trường hoặc ghép dữ liệu khác nhau. Với EduSubmit, giữ REST cho thao tác tạo lượt nộp, tải bài và đọc tài nguyên có hợp đồng ổn định. Dùng GraphQL cho danh sách tùy biến và bảng điều khiển.

## Câu hỏi ôn tập

### 1. Over-fetching và under-fetching là gì?

Over-fetching xảy ra khi màn hình chỉ cần tiêu đề nhưng REST trả thêm mô tả và lượt nộp. Under-fetching xảy ra khi phản hồi đầu chỉ có mã bài tập và máy khách phải gọi thêm để biết bài tập, sinh viên hoặc kết quả chấm.

### 2. Lược đồ, truy vấn và resolver phối hợp thế nào?

```mermaid
flowchart LR
    A[Máy khách gửi truy vấn] --> B[Phân tích cú pháp]
    B --> C[Kiểm tra theo lược đồ]
    C --> D[Resolver lấy hoặc tính dữ liệu]
    D --> E[JSON theo trường đã chọn]
```

Lược đồ định nghĩa các trường hợp lệ. Truy vấn chọn trường. Resolver đọc hoặc tính giá trị cho các trường đó.

### 3. Ký hiệu `!` và `[Type!]!` nghĩa là gì?

`String!` là chuỗi bắt buộc có giá trị. `[Type!]!` là danh sách bắt buộc có giá trị và không chứa phần tử null. Danh sách rỗng vẫn hợp lệ.

### 4. N+1 xảy ra khi nào?

Ví dụ API lấy N bài tập bằng một truy vấn CSDL, rồi resolver lại gửi riêng N truy vấn để lấy lượt nộp. Có thể dùng truy vấn gộp theo lô hoặc DataLoader để gom các lần đọc.

### 5. API trả gì khi gặp trường không hỗ trợ?

Hai API thực hành trả 400 với `errors` chỉ rõ tên trường. Kiểm tra theo lược đồ giúp máy khách phát hiện lỗi hợp đồng và máy chủ chỉ gửi dữ liệu cần thiết.

### 6. Ứng dụng di động có 12 màn hình và mỗi màn hình cần 3–5 tài nguyên thì chọn gì?

Ưu tiên GraphQL cho các màn hình đọc nhiều nguồn. Một tập chọn có thể gom dữ liệu cho mỗi màn hình và giảm số byte trên mạng di động.

### 7. Ba cách bảo vệ máy chủ khỏi truy vấn nặng?

Giới hạn độ sâu, tính chi phí theo trường và số phần tử, và giới hạn thời gian thực thi. Có thể phân trang các danh sách lớn để giữ chi phí trong giới hạn.

### 8. Vì sao dùng `Dictionary` và `JsonElement`?

Server dùng `Dictionary<string, object?>` vì khóa JSON thay đổi theo tập trường được yêu cầu. Client dùng `JsonElement` để đọc các hình dạng JSON khác nhau mà không cần tạo DTO cho từng màn hình.

## Luyện tập truy vấn theo lược đồ BookGraphql mở rộng

Các câu dưới đây dùng lược đồ mở rộng trong đề.

```graphql
query KeSachWeb {
  books(genre: "Web") { title }
}

query ChiTiet($id: ID!) {
  book(id: $id) { title author year }
}

mutation ThemSach {
  addBook(title: "Clean Architecture", author: "Robert C. Martin") { id title }
}
```

Ví dụ thân yêu cầu của truy vấn `ChiTiet` truyền biến `"variables": {"id":"3"}`.

## Thử thách chọn REST hay GraphQL

- **A. API công khai để đối tác tra cứu môn học.** Chọn REST vì tài nguyên rõ ràng và cấu trúc danh sách ổn định.
- **B. Ứng dụng sinh viên có 12 màn hình ghép nhiều tài nguyên.** Chọn GraphQL cho kênh đọc để từng màn hình tự chọn trường.
- **C. Dịch vụ nhận tệp ZIP 20 MB.** Chọn REST với một điểm cuối tải tệp và dùng HTTP để xử lý phản hồi, kích thước và lỗi.
- **D. Bảng điều khiển giảng viên về lượt nộp, tỉ lệ chấm và sinh viên trễ.** Chọn GraphQL để lấy các số liệu cần hiển thị trong cùng truy vấn.
