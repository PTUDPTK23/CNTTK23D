# Bài 4 - REST và GraphQL

Họ và tên: **Ngô Thị Như Quỳnh**. MSSV: **dtc245200620**.

Bài gồm `BookGraphql` là phần thực hành sách và `EduSubmit` là phần áp dụng GraphQL cho bài tập/lượt nộp. Sử dụng .NET 10 SDK, không cần gói NuGet ngoài.

## Cấu trúc

```text
Bai4/
├── BookGraphql/             # API, client, SDL, requests.http, PI 4.2
├── EduSubmit/               # API, client, SDL, requests.http, BT1–BT4
├── images/                  # Ảnh kết quả chạy
├── Shared/                  # Mã HttpClient dùng chung
├── Directory.Build.props    # Cấu hình .NET 10 cho các project
├── NuGet.Config
├── .gitignore
└── README.md
```

Giữ `Shared/` và `Directory.Build.props` cùng hai thư mục bài khi sao chép để build đầy đủ.

## BookGraphql

### Cách chạy

Từ thư mục gốc của bài:

```powershell
dotnet build .\BookGraphql\BookGraphql.slnx

# Terminal 1 - API cổng 5200
dotnet run --project .\BookGraphql\src\BookGraphql.Api

# Terminal 2 - máy khách
dotnet run --project .\BookGraphql\src\BookGraphql.Client -- http://localhost:5200
```

Mở `BookGraphql/requests.http` bằng REST Client để chạy 12 yêu cầu.

### Kết quả

Client gửi 3 truy vấn: danh sách `id title`, danh sách đầy đủ 5 trường và truy vấn lỗi `price`. Kết quả lần lượt là HTTP 200, 200, 400. Khi API tắt, client báo lỗi mạng và kết thúc với exit code 1, không có exception chưa xử lý.

Ảnh dưới đây chụp terminal gửi trực tiếp 3 truy vấn HTTP đến API đang chạy:

![BookGraphql - ba truy vấn HTTP](images/bookgraphql.png)

Xem [bảng phá thử và truy vấn A/B/C](BookGraphql/README.md). Nội dung PI 4.2 nằm trong [PI4.2-TruyVan.graphql](BookGraphql/PI4.2-TruyVan.graphql); yêu cầu viết tay cần chép ba truy vấn lên giấy.

## EduSubmit

### Cách chạy

```powershell
dotnet build .\EduSubmit\GraphqlSubmissionSystem.slnx

# Terminal 1 - API cổng 5000
dotnet run --project .\EduSubmit\src\Submission.GraphqlApi

# Terminal 2 - máy khách
dotnet run --project .\EduSubmit\src\Submission.GraphqlClient -- http://localhost:5000
```

Mở `EduSubmit/requests.http` bằng REST Client để chạy 15 yêu cầu. Nếu cổng đã dùng bởi bài trước, dừng API cũ hoặc đổi cổng ở cả API và client.

### Kết quả

- Sinh viên: `id title isOpen`, đúng 3 khóa mỗi bài tập.
- Giảng viên: `id title dueDate submissionCount`; số lượt nộp được resolver tính là 2, 1, 0.
- Trường `score` không được hỗ trợ: HTTP 400 và `errors`; client tiếp tục đo byte.
- BT1: truy vấn `id title maxPoints` trả maxPoints bằng 10 cho cả 3 bài.

![EduSubmit - hai màn hình, lỗi và phép đo byte](images/edusubmit.png)

### Bảng phá thử EduSubmit

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| `{ assignments { Title } }` | 400 | 400, errors chứa Title | Tên trường phân biệt hoa thường. |
| `{ assignments { title submissions { status } } }` | 400, sai dạng | 400 | Bản Regex chưa hỗ trợ lựa chọn lồng; BT2 chạy riêng. |
| `{ assignment(id: 1) { title } }` | 400, sai dạng | 400 | Bản cơ bản chưa hỗ trợ argument. |
| `{ assignments { id id title } }` | 200, id chỉ một lần | 200, mỗi bài đúng 2 khóa | Distinct bỏ trường trùng. |
| `{ banana { id } assignments { id } }` | 200, bỏ qua banana | 200, data chỉ có assignments | Regex chỉ tìm đoạn khớp, chưa kiểm tra toàn truy vấn. |
| POST có JSON, thiếu Content-Type | 415 | 415 | Model binding cần application/json. |
| GET /graphql | 405 | 405 | Endpoint chỉ ánh xạ POST. |
| Thân dùng q thay vì query | 400, query null | 400, không được rỗng | Sai tên khóa của GraphqlRequest. |

### Đo byte và BT3

| Phép đo | REST | GraphQL |
|---|---:|---:|
| Một lần cho danh sách sinh viên | 636 byte | 189 byte (`id title isOpen`) |
| 10 lần cho BT3 | 6.360 byte | 1.460 byte (`id title`) |

Danh sách GraphQL giảm **70,28%** byte thân phản hồi. Đếm byte UTF-8 nhận từ HTTP, gồm vỏ `data/errors`, không tính request/header và không tính lại từ JSON đã in đẹp. Số byte khác ví dụ slide do dữ liệu mẫu, maxPoints và việc bỏ hasErrors khỏi JSON.

`Measurements.cs` warm-up trước khi đo và gọi tuần tự 10 lần mỗi loại; tổng thời gian được in khi client chạy. Thời gian loopback thay đổi, không khẳng định GraphQL luôn nhanh hơn REST.

### Bài tập cuối chương

| Bài | Cài đặt |
|---|---|
| BT1 | maxPoints có ở record, dữ liệu, SDL, supported fields và switch. |
| BT2 | Parser đệ quy cho `assignments { submissions { studentCode status } }` trong `EduSubmit/LoiGiai`. |
| BT3 | So sánh tổng byte và thời gian 10 lần gọi trong client. |
| BT4 | [Lược đồ dashboard](EduSubmit/BT4-Dashboard.graphql), chỉ yêu cầu thiết kế. |

Chạy BT2 riêng ở cổng 5300:

```powershell
dotnet run --project .\EduSubmit\LoiGiai\Submission.GraphqlApi
```

Gửi các ca trong `EduSubmit/LoiGiai/requests.http`. Bản này mở rộng lựa chọn lồng, chưa thực thi argument, variable, alias, fragment hoặc mutation.

## Thiết kế - 5 câu hỏi

| Câu hỏi | BookGraphql | EduSubmit |
|---|---|---|
| 1. Màn hình cần trường nào? | Danh sách: `id title`; chi tiết: `id title author year genre`. | Sinh viên: `id title isOpen`; giảng viên: `id title dueDate submissionCount`; BT1: `id title maxPoints`. |
| 2. Kiểu và quan hệ? | `Book` có ID, chuỗi và số nguyên; Query trả danh sách sách. Xem `BookGraphql/schema.graphql`. | `Assignment` có nhiều `Submission`. Bản cơ bản công bố các trường phẳng và `submissionCount`; BT2 cho phép chọn `submissions { studentCode status }`. |
| 3. Điểm vào? | `POST /graphql`, trường gốc `books`. | `POST /graphql`, trường gốc `assignments`; `GET /api/assignments` dùng đối chiếu REST. |
| 4. Resolver lấy dữ liệu từ đâu? | 5 sách mẫu trong bộ nhớ, `ShapeBook` chọn thuộc tính bằng switch. | 3 bài tập trong bộ nhớ. `submissionCount` đếm `Submissions.Count`; `dueDate` định dạng `yyyy-MM-dd`; `maxPoints` đọc từ record. Executor tạo một lần. |
| 5. Lỗi và giới hạn? | Rỗng, sai dạng hoặc trường không hỗ trợ trả 400 với `data: null` và `errors`. | Tương tự BookGraphql; lỗi tầng HTTP: thiếu Content-Type trả 415, GET /graphql trả 405. Regex chỉ hỗ trợ lựa chọn phẳng. |

### Vì sao dùng Dictionary và JsonElement?

Máy chủ dùng `Dictionary<string, object?>` vì danh sách khóa thay đổi theo truy vấn. Khóa không được hỏi sẽ không được thêm, nên JSON không chứa trường thừa, kể cả giá trị `null` cho trường đó. Switch ánh xạ tên GraphQL camelCase sang thuộc tính C# PascalCase.

Máy khách dùng `JsonElement?` vì mỗi truy vấn có hình dạng `data` khác nhau; một DTO cố định sẽ không phù hợp cho mọi màn hình. Máy khách kiểm tra HTTP status, đọc `errors` rồi mới dùng `data`; bắt cả lỗi mạng và timeout. Lỗi `price`/`score` là ca dự kiến, không gây exception chưa xử lý. Khi tắt API, máy khách in lỗi mạng và trả exit code 1.

`HasErrors` có `[JsonIgnore]` để không xuất hiện trong JSON. Bản học tập dùng `errors` là mảng chuỗi, khác GraphQL đầy đủ dùng các đối tượng lỗi có `message`, `locations`, `path` và có thể trả dữ liệu một phần.

### REST hay GraphQL cho EduSubmit?

Giữ REST cho thao tác cố định như tải tệp bài nộp, tạo tài nguyên, API công khai cần hợp đồng đơn giản và bộ nhớ đệm HTTP. Dùng GraphQL cho danh sách và dashboard cần các tổ hợp trường khác nhau. Với REST hiện tại, điện thoại nhận cả mô tả, hạn nộp và lượt nộp dù chỉ cần 3 trường: truy xuất thừa. Màn hình ghép bài tập, sinh viên, lượt nộp, điểm có thể phải gọi nhiều tài nguyên: truy xuất thiếu. Viết một URL riêng cho mỗi màn hình làm tăng số endpoint.

Trong hệ thống thật, GraphQL cần thư viện chuẩn, kiểm soát độ sâu/độ phức tạp, phân quyền và DataLoader khi truy vấn lồng gây N+1. Bản Regex phục vụ học cơ chế; không dùng như một máy chủ GraphQL hoàn chỉnh.

## Kết quả kiểm tra

Các mục build thành công với 0 warning và 0 error. Đã chạy 41 ca kiểm thử API/client và gửi độc lập 33 yêu cầu trong các tệp requests.http; tất cả đạt. Bảng phá thử BookGraphql và EduSubmit đều có 8 dòng với dự đoán được ghi trước khi chạy.
