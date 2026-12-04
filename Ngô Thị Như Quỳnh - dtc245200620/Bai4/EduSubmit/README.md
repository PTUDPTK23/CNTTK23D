# EduSubmit - GraphqlSubmissionSystem

Solution có `Submission.GraphqlApi` và `Submission.GraphqlClient`. API mặc định cổng 5000; executor được tạo một lần ở `Program.cs`. Tên thư mục ngoài là EduSubmit theo tiêu chí nộp trong ảnh, tên solution giữ `GraphqlSubmissionSystem` theo giáo trình.

Xem [README chung](../README.md) để chạy, kiểm tra 5 câu hỏi thiết kế và phân tích REST/GraphQL.

## Đủ 8 bước

| Bước | Cài đặt |
|---|---|
| 1 | Solution và hai project .NET 10. |
| 2 | Record Assignment, Submission và 3 bài tập, số lượt nộp 2/1/0. |
| 3 | GET /; POST /graphql gọi executor; GET /api/assignments để so sánh. |
| 4 | `SimpleGraphqlExecutor.cs`: kiểm tra rỗng, dạng truy vấn, trường không hỗ trợ. |
| 5 | `ShapeAssignment`: chọn trường, định dạng ngày, tính submissionCount; có maxPoints. |
| 6 | Client gửi 2 truy vấn hợp lệ và 1 truy vấn lỗi; đọc errors trước data. |
| 7 | Đo byte phản hồi thực tế và BT3 gọi 10 lần. |
| 8 | requests.http, bảng phá thử, README, minh chứng; phần PR đang để lại theo yêu cầu chưa nộp. |

## Kết quả chạy

- Sinh viên: chỉ `id title isOpen`; 3 bài tập, JSON 189 byte.
- Giảng viên: chỉ `id title dueDate submissionCount`; số lượt nộp lần lượt 2, 1, 0.
- Trường `score`: HTTP 400 và errors; máy khách tiếp tục chạy phép đo.
- BT1: `id title maxPoints` trả maxPoints bằng 10 cho cả 3 bài tập.
- REST đầy đủ: 636 byte; GraphQL danh sách: 189 byte, giảm 70,28% thân phản hồi.

Xem [log chạy máy khách](../MinhChung/EduSubmit-client.txt), [log khi API tắt](../MinhChung/EduSubmit-offline-client.txt), [số đo máy](../MinhChung/do-byte.json) và [bảng kiểm thử](../MinhChung/KetQuaKiemThu.md).

## Ảnh chụp terminal

Ảnh chụp cửa sổ gửi HTTP thực tế đến API bằng script `HienThiMinhChung.ps1`; các ca tương ứng cũng đã chạy bằng client C# trong log phía trên.

![EduSubmit - ba truy vấn HTTP thực tế](../MinhChung/AnhChay/EduSubmit-terminal.png)

## Bảng phá thử - 8 ca

Dự đoán được khai báo trước khi gửi yêu cầu. Tất cả kết quả đã được chạy thật trên bản cơ bản.

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| `{ assignments { Title } }` | 400, không hỗ trợ Title | 400, errors chứa Title | Tên trường phân biệt hoa thường. |
| `{ assignments { title submissions { status } } }` | 400, sai dạng | 400, yêu cầu dạng truy vấn phẳng | Regex chưa hỗ trợ ngoặc lồng; BT2 chạy ở cổng 5300. |
| `{ assignment(id: 1) { title } }` | 400, sai dạng | 400 | Argument chưa hỗ trợ trong bản cơ bản. |
| `{ assignments { id id title } }` | 200, id chỉ một lần | 200; đúng 2 khóa mỗi bài tập | Distinct bỏ trường trùng trước khi resolve. |
| `{ banana { id } assignments { id } }` | 200, bỏ qua banana | 200, data chỉ có assignments | Regex chỉ tìm đoạn khớp assignments, chưa kiểm tra toàn truy vấn. |
| POST có thân JSON, thiếu Content-Type | 415 | 415 | Tầng HTTP từ chối trước executor. |
| GET /graphql | 405 | 405 | Endpoint chỉ có POST. |
| Thân dùng `q` thay vì `query` | 400, query bị null | 400, `khong duoc rong` | Sai khóa không ánh xạ vào Query. |

## BT1 - maxPoints

Đã thêm thuộc tính MaxPoints vào record, đặt dữ liệu mẫu bằng 10, cập nhật `schema.graphql`, `SupportedAssignmentFields` và nhánh switch. Ca riêng trong requests.http và script tự động kiểm tra cả khóa và giá trị.

## BT2 - Truy vấn lồng

```powershell
# Chạy từ thư mục gốc Bài 4
dotnet run --project .\EduSubmit\LoiGiai\Submission.GraphqlApi
```

Gửi ca đầu tiên trong `LoiGiai/requests.http` đến cổng 5300:

```graphql
query {
  assignments {
    title
    submissionCount
    submissions { studentCode status }
  }
}
```

Parser đệ quy đọc từng selection set thành cây Field. Bộ thực thi kiểm tra toàn bộ cây rồi gọi resolver cho từng cấp. Bài tập chưa có lượt nộp trả `submissions: []`. Trường con lạ, object thiếu selection, scalar có selection hoặc cú pháp chưa đóng đều trả 400. Khác bản Regex, trường gốc lạ cũng bị từ chối.

Bản BT2 chỉ mở rộng lựa chọn trường lồng; chưa thực thi argument, variable, alias, fragment hay mutation. Có giới hạn độ sâu 8 và độ dài 10.000 ký tự để giới hạn parser học tập.

## BT3 - Hiệu năng và BT4 - Thiết kế

BT3 trong `Measurements.cs` có warm-up và 10 request tuần tự mỗi loại; REST nhận toàn bộ dữ liệu, GraphQL chỉ hỏi `id title`. Tổng byte: 6.360 và 1.460. Thời gian có trong log, không bảo đảm GraphQL luôn nhanh hơn.

[BT4-Dashboard.graphql](BT4-Dashboard.graphql) định nghĩa `dashboard(courseId)`, `submissionCount`, `gradedRate`, `lateStudents`. Khi chưa có lượt nộp quy ước gradedRate = 0. Để tính sinh viên trễ hạn thật cần danh sách lớp và thời gian nộp; dữ liệu mẫu tối giản hiện chưa có hai phần đó. BT4 chỉ yêu cầu thiết kế SDL, không yêu cầu cài đặt.
