# BookGraphql

Mục tiêu: tự dựng một API GraphQL tối giản bằng ASP.NET Core và một client HttpClient, không dùng gói GraphQL bên ngoài. Solution có hai project độc lập: API lắng nghe cổng 5200 và ứng dụng console.

## Tám bước đã hoàn thành

1. Tạo solution, project API và project Client; build không lỗi.
2. Khai báo schema SDL, record Book và 5 sách mẫu trong bộ nhớ.
3. Tạo GET / giới thiệu dịch vụ và POST /graphql.
4. Dùng Regex để tìm selection set books và tách danh sách trường.
5. Kiểm tra query rỗng, cú pháp sách và tên trường; lỗi trả 400 cùng errors.
6. Resolver ShapeBook chỉ đưa các khóa được yêu cầu vào Dictionary.
7. Client gửi hai query hợp lệ và một query sai; đọc lỗi trước khi dùng data.
8. requests.http có 9 trường hợp và bảng phá thử ghi dự đoán, kết quả đã chạy, giải thích.

## Chạy hai tiến trình

Trong thư mục Bai4:

    dotnet build BookGraphql/BookGraphql.slnx

Terminal 1:

    dotnet run --project BookGraphql/src/BookGraphql.Api --urls http://localhost:5200

Terminal 2:

    dotnet run --project BookGraphql/src/BookGraphql.Client -- http://localhost:5200

Có thể chọn BookGraphql.Api - port 5200 hoặc BookGraphql.Client trong .vscode/launch.json khi mở thư mục Bai4 bằng VS Code.

## Kết quả chạy thật

GET / trả:

    {"service":"BookGraphqlApi","graphqlEndpoint":"/graphql"}

Client chạy ba query trên cùng POST /graphql:

- Query gọn trả 5 sách, mỗi phần tử chỉ có id và title.
- Query đầy đủ trả id, title, author, year và genre.
- Query yêu cầu price trả HTTP 400, errors ghi “Truong khong ho tro: price”.

Ảnh chụp console client: ![Ba kết quả truy vấn BookGraphql](docs/evidence/bookgraphql-client.png)

## Bảng phá thử

| Thao tác | Dự đoán trước khi chạy | Kết quả thật | Giải thích |
| --- | --- | --- | --- |
| Query books { id price } | 400 và lỗi tên trường | 400, errors chứa Truong khong ho tro: price. | price không nằm trong schema rút gọn |
| Query books { Title } | 400 | 400, errors chứa Truong khong ho tro: Title. | Tên trường phân biệt hoa thường |
| Query book(id: 3) { title } | 400 | 400, lỗi truy vấn không đúng dạng books { fields }. | Parser chỉ hỗ trợ selection set books |
| POST với query rỗng | 400 | 400, errors chứa Truy van GraphQL khong duoc rong. | Nấc kiểm tra đầu tiên |
| GET /graphql | 405 | 405 Method Not Allowed. | Chỉ ánh xạ POST /graphql |
| POST không có Content-Type | 415 | 415 Unsupported Media Type. | Model binding cần JSON |
| Tắt API rồi chạy Client | Connection refused | HttpRequestException: connection refused; client thoát mã 2. | Hai project là hai tiến trình độc lập |
| Query lặp id id title | 200, khóa id chỉ xuất hiện một lần | 200, mỗi phần tử chỉ có id và title; id trùng được loại bỏ. | Parser dùng Distinct theo Ordinal |

## PI 4.2 - ba truy vấn viết tay cho BookGraphql mở rộng

Các câu dưới đây là bài luyện viết tay theo schema mở rộng trong đề. Server tối giản ở bài này hiện chỉ chạy query books không tham số; parser chưa cài argument, variable, book(id) hay mutation.

A. Kệ sách Web - chỉ lấy tên:

    query {
      books(genre: "Web") {
        title
      }
    }

B. Chi tiết theo id do người dùng nhập:

    query ChiTiet($id: ID!) {
      book(id: $id) {
        title
        author
        year
      }
    }

Biến gửi kèm:

    { "id": "3" }

C. Mutation thêm Clean Architecture:

    mutation {
      addBook(title: "Clean Architecture", author: "Robert C. Martin") {
        id
        title
      }
    }

## Ghi chú kỹ thuật

Regex và executor là bản học tập: chưa hỗ trợ argument, biến, alias, mutation hoặc selection lồng. Trường hợp không được hỗ trợ trả lỗi thay vì làm hỏng client. Dictionary giúp JSON chỉ có trường đã hỏi; JsonElement cho client đọc hình dạng phản hồi linh hoạt mà không cần DTO cho từng query.


