# Bài 4 - BookGraphql

Máy chủ GraphQL tối giản và máy khách console, không dùng gói GraphQL bên ngoài. Dữ liệu sách nằm trong bộ nhớ; API chạy ở cổng 5200.

## Chạy

Từ thư mục `Bai4/BookGraphql`:

```powershell
dotnet build .\BookGraphql.slnx
```

Terminal 1:

```powershell
dotnet run --project .\src\BookGraphql.Api --urls http://localhost:5200
```

Terminal 2:

```powershell
dotnet run --project .\src\BookGraphql.Client -- http://localhost:5200
```

Máy khách gửi ba truy vấn đến cùng `POST /graphql`: truy vấn gọn `id/title`, truy vấn đủ năm trường và truy vấn lỗi yêu cầu `price`. Có thể chạy từng ca trong `requests.http` bằng REST Client.

## Thiết kế

1. **Màn hình và trường:** danh sách gọn cần `id`, `title`; màn hình chi tiết có thể lấy đủ `id`, `title`, `author`, `year`, `genre`.
2. **Kiểu và quan hệ:** `Book` có năm trường; bản thực hành chưa mô hình hóa quan hệ lồng. SDL tương ứng:

   ```graphql
   type Book {
     id: ID!
     title: String!
     author: String!
     year: Int
     genre: String
   }

   type Query {
     books: [Book!]!
   }
   ```

3. **Điểm vào:** `Query.books`, nhận qua `POST /graphql` với JSON `{ "query": "..." }`.
4. **Resolver:** dữ liệu được lấy từ danh sách trong bộ nhớ. `ShapeBook` ánh xạ từng trường GraphQL sang thuộc tính của `Book`.
5. **Lỗi và giới hạn:** truy vấn rỗng, sai dạng hoặc yêu cầu trường ngoài lược đồ nhận HTTP 400 và mảng `errors`. Truy vấn hợp lệ nhận HTTP 200 và `data`.

## Vì sao dùng `Dictionary` và `JsonElement`

`Dictionary<string, object?>` chỉ chứa các khóa được yêu cầu, nên khi tuần tự hóa, JSON không có những trường thừa. Máy khách dùng `JsonElement` để đọc `data` có hình dạng thay đổi theo truy vấn mà không cần một DTO cho mỗi màn hình.

## Chọn REST hay GraphQL

Trong ví dụ thư viện, GraphQL phù hợp với các màn hình cần các tổ hợp trường khác nhau. Với EduSubmit, giữ REST cho thao tác cốt lõi có hợp đồng cố định như tạo lượt nộp và đọc trạng thái; thêm GraphQL cho màn hình tổng hợp của giảng viên. Hai cách có thể cùng tồn tại.

## Các ca phá thử

Bảng dưới ghi kết quả quan sát sau khi chạy `requests.http` và máy khách:

| Thao tác | Kết quả | Giải thích |
|---|---|---|
| `books { Title }` | HTTP 400, `Truong khong ho tro: Title.` | Tên trường phân biệt hoa thường. |
| `book(id: 3) { title }` | HTTP 400, truy vấn sai dạng được hỗ trợ | Bản học tập chỉ phân tích `books { ... }`, chưa có argument. |
| Query rỗng | HTTP 400, `Truy van GraphQL khong duoc rong.` | Kiểm tra đầu tiên trong `ExecuteQuery`. |
| `GET /graphql` | HTTP 405 | Điểm cuối chỉ ánh xạ POST. |
| Thiếu `Content-Type` | HTTP 415 | ASP.NET Core không thể bind JSON body. |
| Máy chủ tắt rồi chạy client | Client báo không kết nối được và dừng | Hai tiến trình giao tiếp qua HTTP. |
| `books { id id title }` | HTTP 200; mỗi sách có `id` một lần và `title` | Parser loại trường trùng bằng `Distinct`. |

## Giới hạn của bản học tập

Regex chỉ đọc lựa chọn trường phẳng trong `books { ... }`; chưa cài cú pháp GraphQL đầy đủ, truy vấn lồng, argument, variable, alias, mutation, phân trang hay cơ sở dữ liệu. Dự án dùng để nhìn rõ các bước parse, kiểm tra lược đồ, gọi resolver và tạo JSON; ứng dụng thật nên dùng Hot Chocolate hoặc GraphQL.NET.
