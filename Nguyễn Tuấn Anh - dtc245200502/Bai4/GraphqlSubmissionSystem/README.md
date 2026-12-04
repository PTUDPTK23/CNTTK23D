# EduSubmit GraphQL – Nguyễn Tuấn Anh – dtc245200502

Ứng dụng gồm API ASP.NET Core và Console Client. REST trả danh sách bài tập đầy đủ. GraphQL chọn các trường cần cho từng màn hình.

## Các bước thực hành

| Bước | Nội dung |
| --- | --- |
| EduSubmit Bước 1 | Tạo `GraphqlSubmissionSystem.slnx`, hai project và tệp `SimpleGraphqlExecutor.cs`. |
| EduSubmit Bước 2 | Thêm mô hình `Assignment`, `Submission`, lược đồ và ba bài tập mẫu. |
| EduSubmit Bước 3 | Ánh xạ `GET /` và `POST /graphql`, tạo executor một lần. |
| EduSubmit Bước 4 | Kiểm tra chuỗi rỗng, dạng truy vấn và tên trường. |
| EduSubmit Bước 5 | Định hình kết quả và tính `submissionCount`. |
| EduSubmit Bước 6 | Chạy truy vấn màn hình sinh viên, màn hình giảng viên và truy vấn sai trường. |
| EduSubmit Bước 7 | Đo số byte thân phản hồi từ REST và GraphQL. |
| EduSubmit Bước 8 | Chạy `requests.http`, ghi bảng phá thử và kết quả vào README. |

## Chạy trên máy

Mở terminal tại thư mục chứa `GraphqlSubmissionSystem.slnx` và build.

```powershell
dotnet build GraphqlSubmissionSystem.slnx
```

Terminal 1 chạy API.

```powershell
dotnet run --project src/Submission.GraphqlApi --urls http://localhost:5000
```

Terminal 2 chạy Client.

```powershell
dotnet run --project src/Submission.GraphqlClient -- http://localhost:5000
```

Nếu cổng 5000 đang được ứng dụng khác sử dụng, chọn một cổng trống và đổi địa chỉ trong hai lệnh cùng biến `@host` trong tệp `.http`. [requests.http](requests.http) chứa 15 ca cho chế độ mặc định.

## Thiết kế

1. **Màn hình cần trường nào?** Sinh viên cần `id`, `title`, `isOpen`. Giảng viên cần `id`, `title`, `dueDate`, `submissionCount`.
2. **Kiểu và quan hệ là gì?** [Lược đồ SDL](src/Submission.GraphqlApi/schema.graphql) mô tả `Assignment`; trong bộ nhớ một bài tập có nhiều `Submission`.
3. **Điểm vào ở đâu?** Cả hai truy vấn vào trường `Query.assignments` qua `POST /graphql`.
4. **Resolver lấy dữ liệu thế nào?** Đọc thuộc tính từ mô hình, định dạng `dueDate` thành `yyyy-MM-dd`, đếm danh sách lượt nộp để trả `submissionCount`.
5. **Lỗi xử lý thế nào?** Truy vấn rỗng, sai dạng hoặc hỏi trường ngoài lược đồ của bản cơ bản trả `400` kèm `errors`. Hợp lệ trả `200` và `data`.

Executor dùng `Dictionary` để mỗi phần tử JSON có đúng các khóa được hỏi. Client dùng `JsonElement` vì hình dạng dữ liệu thay đổi theo truy vấn. REST phù hợp với thao tác có hợp đồng cố định. GraphQL hữu ích cho các màn hình đọc có tập trường khác nhau.

## Kết quả chạy thật

Build thành công với 0 cảnh báo và 0 lỗi. Ba truy vấn từ Console Client cho kết quả sau.

| Truy vấn | Kết quả |
| --- | --- |
| Danh sách sinh viên | 200, ba bài tập, mỗi bài có đúng `id`, `title`, `isOpen`. |
| Bảng giảng viên | 200, ba bài tập với `dueDate` và `submissionCount`. Số lượt nộp lần lượt là 2, 1 và 0. |
| Hỏi `score` | Client in `Loi 400: Truong khong ho tro: score.` và thoát bình thường. |

Lần chạy trên localhost với bộ dữ liệu của bài, REST trả **640 byte**. Truy vấn GraphQL cho màn hình sinh viên trả **175 byte**, giảm **72,7%**. Số liệu tính theo thân JSON; dữ liệu mẫu và trường `maxPoints` ảnh hưởng kích thước phản hồi REST.

## Phá thử

Cả 15 ca mặc định đều trả mã ghi trong tệp `requests.http`.

| Thao tác | Dự đoán | Kết quả chạy thật | Giải thích |
| --- | --- | --- | --- |
| Hỏi `assignments { Title }` | 400 | 400, báo không hỗ trợ `Title` | Tên trường phân biệt chữ hoa và chữ thường. |
| Hỏi `assignments { title submissions { status } }` ở chế độ mặc định | 400 | 400, báo dạng truy vấn không hợp lệ | Bản Regex cơ bản đọc danh sách trường phẳng. |
| Hỏi `assignment(id: 1) { title }` | 400 | 400, báo dạng truy vấn không hợp lệ | Bản cơ bản chỉ có trường gốc `assignments` và không nhận đối số. |
| Hỏi `assignments { id id title }` | 200, một khóa `id` | 200, mỗi bài chỉ có `id` và `title` | `Distinct` bỏ tên trường trùng. |
| Gửi `banana { id } assignments { id }` trong cùng truy vấn | 200, chỉ có `assignments` | 200, mỗi bài chỉ có `id` | Regex tìm khối `assignments`. Đây là giới hạn của bản học tập so với parser đầy đủ. |
| POST thiếu `Content-Type` | 415 | 415 | ASP.NET Core cần biết thân yêu cầu là JSON. |
| GET `/graphql?query=…` | 405 | 405 | Endpoint GraphQL chỉ nhận POST. |
| Gửi thân JSON với khóa `q` | 400 | 400, báo truy vấn rỗng | Khóa `q` không ánh xạ sang `Query`. |

Client báo lỗi kết nối và thoát bình thường khi API đã dừng.

## Bài tập cuối chương

### BT1 · Điểm tối đa

Truy vấn `{ assignments { id title maxPoints } }` ở ca 15 trả `maxPoints` lần lượt là 10, 15 và 20.

### BT2 · Truy vấn lồng

Chạy API ở chế độ mở rộng bằng lệnh dưới đây và thử [requests-nested.http](requests-nested.http).

```powershell
dotnet run --project src/Submission.GraphqlApi --urls http://localhost:5000 -- --Graphql:NestedSelections=true
```

`NestedSelectionParser` đọc đệ quy mỗi cặp dấu ngoặc nhọn. Resolver tạo danh sách `submissions` và chỉ lấy các trường con được chọn. Bốn ca mở rộng chạy đúng theo thứ tự `200, 400, 400, 400`.

```graphql
{
  assignments {
    title
    submissions { studentCode status }
  }
}
```

### BT3 · Đo 10 lượt gọi cho mỗi API

```powershell
dotnet run --project src/Submission.GraphqlClient -- http://localhost:5000 --benchmark
```

Một lần đo thật trên cùng máy, sau khi làm nóng mỗi tuyến một lượt.

| API | Tổng byte thân phản hồi | Tổng thời gian |
| --- | ---: | ---: |
| REST `GET /api/assignments` | 6400 | 5,58 ms |
| GraphQL `assignments { id title }` | 1320 | 5,60 ms |

GraphQL trả ít byte hơn trong ca này. Thời gian trên localhost gần bằng nhau và có thể dao động giữa các lần chạy.

### BT4 · Lược đồ bảng điều khiển

[dashboard.graphql](dashboard.graphql) mô tả truy vấn theo khóa học, số lượt nộp, tỷ lệ đã chấm và danh sách sinh viên trễ hạn. Đây là thiết kế SDL cho bài tập.
