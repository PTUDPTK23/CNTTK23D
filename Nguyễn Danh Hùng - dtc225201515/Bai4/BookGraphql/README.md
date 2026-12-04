# Bài 4.1 - BookGraphql

- Sinh viên: Nguyễn Danh Hùng
- MSSV: `dtc225201515`
- Nội dung: máy chủ GraphQL tại `/graphql` và máy khách console dùng `HttpClient`
- Công nghệ: .NET 10, ASP.NET Core, Hot Chocolate 16.8.0

## Cấu trúc

```text
BookGraphql/
├── src/
│   ├── BookGraphql.Server/   # Máy chủ GraphQL
│   └── BookGraphql.Client/   # Máy khách HttpClient
├── docs/
│   ├── ket-qua-chay.md       # Kết quả build/chạy thực tế
│   └── pha-thu.md            # Dự đoán trước và kết quả phá thử
├── queries.graphql           # P.I 4.2: truy vấn A, B, C viết thủ công
├── requests.http             # Ba truy vấn và các ca phá thử
└── BookGraphql.slnx
```

## Tám bước thực hiện

1. Tạo solution `BookGraphql.slnx` và hai project độc lập `BookGraphql.Server`, `BookGraphql.Client`.
2. Cài `HotChocolate.AspNetCore` cho máy chủ và khai báo mô hình `Book`.
3. Tạo `BookRepository` chứa năm cuốn sách mẫu với các thể loại khác nhau.
4. Tạo `Query` gồm `books`, `bookById(id)`, `booksByGenre(genre)` và `bookCount`.
5. Đăng ký GraphQL bằng `builder.AddGraphQL().AddQueryType<Query>()`.
6. Ánh xạ endpoint bằng `app.MapGraphQL("/graphql")`, rồi chạy máy chủ ở cổng 5000.
7. Viết máy khách `HttpClient` gửi POST JSON chứa câu truy vấn đến `/graphql`.
8. Chạy ba truy vấn A, B, C, đối chiếu ba kết quả khác nhau và hoàn thành bảng phá thử.

## Cách chạy

Mở terminal thứ nhất tại thư mục `BookGraphql`:

```powershell
dotnet run --project src/BookGraphql.Server --urls http://localhost:5000
```

Mở terminal thứ hai:

```powershell
dotnet run --project src/BookGraphql.Client -- http://localhost:5000/graphql
```

Có thể mở `http://localhost:5000/graphql` để dùng giao diện Nitro hoặc chạy từng request trong `requests.http`.

## Ba truy vấn và ba kết quả khác nhau

### A - Danh sách rút gọn

```graphql
query A {
  books {
    id
    title
  }
}
```

Kết quả: danh sách năm cuốn sách, mỗi cuốn chỉ có `id` và `title`.

### B - Tìm một sách theo mã

```graphql
query B {
  bookById(id: 3) {
    title
    author
    publicationYear
  }
}
```

Kết quả: một cuốn `C# in Depth` cùng tác giả và năm xuất bản.

### C - Lọc theo thể loại và lấy tổng số

```graphql
query C {
  booksByGenre(genre: "GraphQL") {
    id
    title
    pages
  }
  bookCount
}
```

Kết quả: hai cuốn thuộc thể loại GraphQL và `bookCount = 5`.

Ba truy vấn P.I 4.2 cũng được lưu riêng trong `queries.graphql`. Bảng tối thiểu bốn dòng dự đoán trước/chạy sau nằm tại `docs/pha-thu.md`; kết quả build và chạy thực tế nằm tại `docs/ket-qua-chay.md`.

