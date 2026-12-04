# BookGraphql - Bài 4, Phần 2

**Sinh viên:** Phan Đức Anh  
**MSSV:** DTC245200318  
**Lớp:** CNTT K23D  
**Học phần:** Phát triển ứng dụng phân tán

BookGraphql là ví dụ hai tiến trình để quan sát máy khách chọn trường bằng một truy vấn GraphQL gửi qua `POST /graphql`. Máy chủ tối giản tự đọc selection set, kiểm tra trường rồi gọi resolver. Bài dùng ASP.NET Core và `HttpClient` có sẵn trong .NET 10, không thêm gói NuGet GraphQL.

## Chạy

Mở hai terminal trong thư mục `BookGraphql`.

```powershell
dotnet build BookGraphql.slnx
```

Terminal 1:

```powershell
dotnet run --project src/BookGraphql.Api --urls http://localhost:5200
```

Terminal 2:

```powershell
dotnet run --project src/BookGraphql.Client -- http://localhost:5200
```

Máy chủ dùng một điểm GraphQL là `POST /graphql`; `GET /` chỉ trả thông tin dịch vụ. Dữ liệu gồm 5 sách mẫu trong bộ nhớ. Khởi động lại API sẽ khôi phục dữ liệu ban đầu.

## Tám bước thực hiện

1. Solution có hai project độc lập `BookGraphql.Api` và `BookGraphql.Client`.
2. Record `Book` định nghĩa `id`, `title`, `author`, `year`, `genre`; danh sách sách mẫu ở trong API.
3. `MapPost("/graphql")` nhận JSON `{ "query": "..." }`; truy vấn hợp lệ trả 200, lỗi trả 400.
4. Regex đọc các tên trường trong `books { ... }`.
5. Máy chủ kiểm tra truy vấn rỗng, selection set và trường có thuộc lược đồ thu nhỏ không.
6. `ShapeBook` là resolver chọn đúng giá trị cho từng trường. Các khóa đầu ra theo thứ tự trường được hỏi.
7. Client gửi ba truy vấn: gọn, đầy đủ và có trường sai. Client đọc status và `errors` trước khi dùng `data`.
8. [requests.http](requests.http) có request hợp lệ và lỗi; bảng phá thử bên dưới ghi dự đoán và kết quả đã quan sát.

## Kết quả chạy thật

- `dotnet build BookGraphql.slnx`: thành công, 0 warning, 0 error.
- Client nhận 200 cho truy vấn gọn và truy vấn đầy đủ; kết quả lần lượt chỉ có hai trường và đủ năm trường.
- Truy vấn `price` trả 400 cùng `errors`; client in lỗi rồi tiếp tục mà không dừng.
- `GET /graphql` trả 405; query rỗng, sai hoa thường, và truy vấn có `book(id: 3)` đều trả 400; thiếu `Content-Type` trả 415.
- Khi tắt API, client in `HttpRequestException: ... actively refused` cho từng truy vấn và kết thúc gọn.

## PI 4.2 - Viết truy vấn cho BookGraphql mở rộng

Đây là ba truy vấn SDL giả định của bài luyện tập cuối Phần 2; chúng cần mở rộng schema để thực thi, nên không gửi vào máy chủ tối giản hiện tại.

```graphql
# A - Kệ sách Web: lọc theo thể loại
query {
  books(genre: "Web") { title }
}

# B - Chi tiết theo ID (dùng biến)
query ChiTiet($id: ID!) {
  book(id: $id) { title author year }
}
# variables: { "id": 3 }

# C - Thêm sách (mutation)
mutation {
  addBook(title: "Clean Architecture", author: "Robert C. Martin") { id title }
}
```

## Bảng phá thử

| Thao tác | Dự đoán trước khi chạy | Kết quả quan sát | Giải thích |
| --- | --- | --- | --- |
| `{ books { Title } }` | 400 và lỗi tên trường | 400, `Truong khong ho tro: Title` | Tên trường phân biệt hoa thường. |
| `{ book(id: 3) { title } }` | 400, truy vấn không theo dạng hỗ trợ | 400, yêu cầu dạng `query { books { id title } }` | Bản tối giản chưa có argument hoặc trường gốc `book`. |
| `{ "query": "" }` | 400 và `errors` | 400, `Truy van GraphQL khong duoc rong.` | Máy chủ từ chối trước khi gọi resolver. |
| `GET /graphql` | 405 | 405 Method Not Allowed | Chỉ ánh xạ POST. |
| Bỏ `Content-Type` | 415 | 415, thân phản hồi rỗng | Model binding cần JSON. |
| Tắt API rồi chạy client | Client báo lỗi kết nối, không dừng bằng exception không xử lý | Ba lần in lỗi `actively refused`, client kết thúc mã 0 | Client và API là hai tiến trình độc lập. |

## Giới hạn

Đây là bộ thực thi học tập, không phải parser GraphQL đầy đủ. Nó không hỗ trợ argument, variable, alias, fragment, mutation hay selection set lồng nhau. Dự án thật nên dùng thư viện GraphQL để phân tích và kiểm tra cú pháp theo chuẩn.
