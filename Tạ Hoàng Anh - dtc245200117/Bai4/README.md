# Bài 4 – REST và GraphQL

## Phần 2 – BookGraphql

### Bước 1 – Tạo solution và hai project

Tạo solution `BookGraphql` với hai project `BookGraphql.Api` và `BookGraphql.Client`, thêm cả hai project vào solution và tạo `.gitignore`. Lệnh `dotnet build` hoàn tất thành công (`Build succeeded`); hai project API và client đều build được trên .NET 10.

![Kết quả tạo hai project và build solution thành công](docs/graphql-buoc1-build.png)

Lộ trình BookGraphql gồm 8 bước. Mỗi bước sẽ được ghi bổ sung vào nhật ký này khi hoàn thành.

![Lộ trình 8 bước BookGraphql trong tài liệu](docs/graphql-bookgraphql-lo-trinh.png)


### Bước 2 – SDL, record Book và dữ liệu mẫu

Ghi SDL minh họa cho kiểu `Book` với `id`, `title`, `author`, `year`, `genre` và kiểu gốc `Query.books`. Trong `Program.cs`, record C# `Book` cài đặt năm thuộc tính tương ứng; tên trường phía GraphQL viết camelCase, tên thuộc tính C# viết PascalCase. Khởi tạo 5 cuốn sách mẫu trong bộ nhớ. Solution build thành công sau khi thêm mô hình dữ liệu.

Kết quả bước này: SDL và record có cùng cấu trúc, danh sách `books` có 5 phần tử. Chưa có endpoint GraphQL để truy vấn dữ liệu; phần đó sẽ được thêm ở bước sau.

![Build solution thành công sau Bước 2](docs/graphql-buoc2-build.png)

### Bước 3 – Điểm cuối GraphQL

Thêm `GET /` trả JSON giới thiệu dịch vụ với `service: "BookGraphqlApi"` và `graphqlEndpoint: "/graphql"`. Thêm điểm cuối duy nhất `POST /graphql`; ASP.NET Core bind thân JSON `{ "query": "..." }` vào `GraphqlRequest`. Ban đầu endpoint tạm trả lại request; từ Bước 5, request được xử lý qua ExecuteQuery. Solution build thành công.

![BookGraphql API đang chạy tại cổng 5200](docs/graphql-buoc3-server.png)

![GET / trả HTTP 200 và JSON giới thiệu dịch vụ](docs/graphql-buoc3-get-root.png)

### Bước 4 – ParseBookFields đọc tên trường

Thêm `ParseBookFields`: chuẩn hóa khoảng trắng bằng Regex, tìm đoạn `books { ... }` và tách nội dung nhóm `fields` thành danh sách tên trường, loại bỏ mục trùng theo `Ordinal`. Ví dụ `query { books { id title } }` cho danh sách `id`, `title`. Bản parser học tập này chưa xử lý query lồng, argument hoặc alias.


![BookGraphql API chạy sau khi thêm ParseBookFields](docs/graphql-buoc4-server.png)

### Bước 5 – ExecuteQuery kiểm tra bốn nấc

Nối `POST /graphql` tới `ExecuteQuery`. Bộ xử lý từ chối query rỗng, query không có dạng `books { ... }`, và tên trường không thuộc lược đồ thu nhỏ. Query hợp lệ được phân giải thành danh sách sách chỉ có các trường được yêu cầu. API trả HTTP 400 cùng `errors` khi có lỗi, hoặc HTTP 200 cùng `data` khi hợp lệ. Thuộc tính nội bộ `HasErrors` có `[JsonIgnore]` nên không xuất hiện trong JSON.

![POST GraphQL với trường không hỗ trợ trả HTTP 400 và errors](docs/graphql-buoc5-invalid-field.png)


### Bước 6 – ShapeBook chỉ trả các trường được chọn

`ShapeBook` là bộ phân giải cho từng đối tượng `Book`: duyệt các trường client yêu cầu, ánh xạ tên camelCase sang thuộc tính C# tương ứng rồi chỉ thêm các khóa đó vào kết quả. Query `books { title }` trả HTTP 200 và mỗi sách chỉ có khóa `title`; các trường không được yêu cầu không xuất hiện trong JSON.

![Query chỉ chọn title trả HTTP 200 và từng sách chỉ có khóa title](docs/graphql-buoc6-selected-fields.png)

### Bước 7 – Hợp đồng phản hồi data/errors

`GraphqlResponse` giữ `Data` khi thành công hoặc `Errors` khi thất bại. `HasErrors` chỉ dùng nội bộ để chọn HTTP 200/400 và được đánh dấu `[JsonIgnore]`, vì vậy không xuất hiện trong JSON. Đã kiểm tra query chọn `title` trả HTTP 200 với `data` và `errors: null`; query rỗng trả HTTP 400 với `data: null` và mảng `errors`. Đây là mô hình học tập rút gọn; GraphQL chuẩn dùng danh sách lỗi có cấu trúc.

![Query thành công và query rỗng trả BadRequest](docs/graphql-buoc7-response-shapes.png)
