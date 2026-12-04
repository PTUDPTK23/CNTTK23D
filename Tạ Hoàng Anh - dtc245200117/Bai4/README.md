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
