## Bai 4: BookGraphql

- **Họ tên:** Hà Yến Giang
- **MSSV:** DTC245200643
- **Lớp:** CNTT K23D

## Các bước thực hiện
- Tạo Solution và hai Project API/Client.
- Khai báo Book, Schema GraphQL và danh sách 5 cuốn sách.
- Tạo endpoint GET / giới thiệu dịch vụ và endpoint POST /graphql.
- Xây dựng ParseBookFields bằng Regex để phân tích các trường được yêu cầu.
- Xây dựng ExecuteQuery với các bước kiểm tra truy vấn và thực thi.
- Xây dựng ShapeBook để mỗi kết quả chỉ chứa những trường được yêu cầu.
- Xây dựng GraphqlResponse để trả về data khi thành công hoặc errors khi thất bại; ẩn thuộc tính hỗ trợ HasErrors khỏi JSON.

Schema GraphQL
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

## Bước 1. 
![Build succeeded, 0 Error(s) ](img/buoc1-build.png)

## Bước 2.
![SDL va Record Book](img/buoc2.png)

## Bước 3
![JSON gioi thieu dich vu](img/buoc3.png)

## Bước 4
![ParseBookFields bang Regex](img/buoc4.png)

## Bước 5
![Kiem tra truy van rong](img/buoc5-nac1.png)
![Kiem tra cau truc truy van](img/buoc5-nac2.png)
![Kiem tra truong khong ho tro](img/buoc5-nac3.png)
![Thuc thi truy van hop le](img/buoc5-nac4.png)

- Nối 4 nấc với quy trình xử lý truy vấn
Nấc | Công việc	| Quy trình
1 | Kiểm tra truy vấn rỗng	| Kiểm tra
2 |	Phân tích dạng books { } | Phân tích
3 | Đối chiếu trường với lược đồ | Kiểm tra
4 | Định hình và trả dữ liệu sách | Thực thi

Phân tích: Đọc truy vấn và tách danh sách trường cần lấy.
Kiểm tra: Kiểm tra truy vấn rỗng, đúng cấu trúc và trường được hỗ trợ.
Thực thi: Lấy dữ liệu sách, chỉ trả về những trường người dùng yêu cầu.

## Bước 6. 
![Kiem tra ShapeBook](img/buoc6.png)

## Bước 7. 
![Kiem tra phan hoi GraphQL](img/buoc7.png)

## Bước 8.
![Client gui truy van GraphQL](img/buoc8.png)

Kiểm thử | Kết quả mong đợi | Trạng thái
GET / | 200, thông tin dịch vụ | Đã kiểm tra
Truy vấn id, title | 200, chỉ trả về hai trường | Đã kiểm tra
Truy vấn title | 200, chỉ trả về trường title | Đã kiểm tra
Truy vấn trường price | 400, trả về errors | Cần kiểm tra
Truy vấn rỗng | 400, trả về errors | Cần kiểm tra
Truy vấn sai cấu trúc | 400, trả về errors | Cần kiểm tra