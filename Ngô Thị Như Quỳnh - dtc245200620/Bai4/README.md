# Bài 4 - REST và GraphQL

Bài thực hành .NET 10 gồm **BookGraphql** và **EduSubmit**. Chỉ dùng thư viện có sẵn của .NET; không cần cài gói NuGet ngoài. Bài được lưu trên máy, **chưa push và chưa tạo PR**, theo yêu cầu của người dùng.

## Cấu trúc

```text
Bài 4/
├── BookGraphql/             # API cổng 5200, console client, requests.http, PI 4.2
├── EduSubmit/               # GraphqlSubmissionSystem, API cổng 5000, console client
│   └── LoiGiai/             # BT2: parser đệ quy cho truy vấn lồng, cổng 5300
├── Shared/                 # Máy khách HTTP dùng chung, JsonElement + xử lý errors
├── MinhChung/              # Build, log máy khách, kết quả HTTP và phép đo byte
├── scripts/                # Kiểm thử tích hợp và hiển thị minh chứng HTTP
├── output/pdf/             # Mẫu PI 4.2 hai trang để in và chép tay
├── KiemTra.ps1             # Restore, build và chạy kiểm thử tự động
├── Directory.Build.props   # .NET 10, nullable, cảnh báo được coi là lỗi
└── NuGet.Config            # Không cần nguồn NuGet bên ngoài
```

**Giữ nguyên toàn bộ thư mục này khi sao chép:** hai bài dùng `Directory.Build.props` và `Shared` ở thư mục gốc.

## Chạy BookGraphql

Mở terminal tại thư mục `Bài 4`. Chạy API trong terminal thứ nhất:

```powershell
dotnet run --project .\BookGraphql\src\BookGraphql.Api
```

Trong terminal thứ hai:

```powershell
dotnet run --project .\BookGraphql\src\BookGraphql.Client -- http://localhost:5200
```

Máy khách chạy 3 truy vấn: rút gọn (`id title`), đầy đủ 5 trường và lỗi `price`. Hai truy vấn đầu trả JSON khác hình dạng; truy vấn thứ ba in lỗi HTTP 400 và chương trình kết thúc bình thường.

## Chạy EduSubmit

```powershell
# Terminal 1 - API, mặc định cổng 5000
dotnet run --project .\EduSubmit\src\Submission.GraphqlApi

# Terminal 2 - máy khách
dotnet run --project .\EduSubmit\src\Submission.GraphqlClient -- http://localhost:5000
```

Máy khách chạy danh sách sinh viên, dashboard giảng viên, truy vấn lỗi `score`, rồi đo byte REST/GraphQL và 10 lần gọi cho BT3. Nếu cổng đang dùng bởi bài trước, dừng API cũ hoặc đổi cổng ở cả hai tiến trình bằng `--urls` và đối số URL cho máy khách.

## Kiểm thử tự động

Cần .NET 10 SDK và Python 3. Trong PowerShell:

```powershell
.\KiemTra.ps1
# Nếu Python không nằm trong PATH:
.\KiemTra.ps1 -Python 'C:\duong-dan\python.exe'
```

Script build cả hai solution và BT2, mở các API bằng tiến trình riêng, gửi HTTP thật, chạy máy khách khi API bật/tắt rồi đóng các API do chính script tạo. Script không dừng dịch vụ khác; nếu cổng 5000, 5200 hoặc 5300 bị chiếm thì báo lỗi. Kết quả được ghi lại trong `MinhChung`.

Lần chạy đã lưu: **41/41 ca đạt**, cả 3 mục build đều **0 warning, 0 error**. Xem [bảng kiểm thử thực tế](MinhChung/KetQuaKiemThu.md), [log build](MinhChung/build.txt), [máy khách BookGraphql](MinhChung/BookGraphql-client.txt) và [máy khách EduSubmit](MinhChung/EduSubmit-client.txt).

Xem thêm [báo cáo kiểm tra toàn bộ theo đề](MinhChung/BaoCaoRaSoat.md), bao gồm lần gửi độc lập 33 ca requests.http.

## Ảnh chụp kết quả chạy thật

Ảnh dưới đây chụp trực tiếp cửa sổ terminal gửi 3 truy vấn đến API đang chạy bằng .NET HttpClient trong PowerShell. Nội dung JSON và HTTP status được lấy trực tiếp từ phản hồi; ảnh không dựng lại từ log. Log chạy hai chương trình C# vẫn được giữ riêng trong `MinhChung` và đã qua bộ kiểm thử tự động.

![BookGraphql: hai truy vấn hợp lệ và trường price trả 400](MinhChung/AnhChay/BookGraphql-terminal.png)

![EduSubmit: hai màn hình, lỗi score và số byte đo trực tiếp](MinhChung/AnhChay/EduSubmit-terminal.png)

Muốn hiển thị lại, bật API tương ứng rồi chạy `./scripts/HienThiMinhChung.ps1 -Bai BookGraphql` hoặc `-Bai EduSubmit` từ thư mục gốc. Script chỉ gửi yêu cầu HTTP đến localhost, giữ kết quả hiển thị 90 giây.

## PI 4.2 - bản tham khảo và phiếu viết tay

[Mở PDF hai trang](output/pdf/PI4.2-Mau-chep-tay.pdf): trang 1 có đầy đủ đáp án A/B/C; trang 2 là phiếu có dòng kẻ để tự chép. In trang 2, điền họ tên/MSSV và chép ba truy vấn bằng tay. Đây là mẫu để hoàn thành thao tác viết tay, chưa phải bản viết tay của sinh viên.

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

## Đo byte và BT3

Kết quả lưu trong [do-byte.json](MinhChung/do-byte.json): REST **636 byte**, GraphQL danh sách `id title isOpen` **189 byte**, giảm **70,28%** phần thân phản hồi.

Đếm byte UTF-8 nhận từ HTTP, gồm vỏ `data/errors`, không tính request, header, TCP/TLS và không tính lại từ JSON đã in đẹp. Số liệu khác ví dụ 596/207 của slide vì có thêm `maxPoints`, dữ liệu mô tả khác và đã bỏ trường nội bộ `hasErrors` khỏi JSON.

BT3 gọi tuần tự 10 lần sau warm-up. REST nhận đủ tài nguyên: **6.360 byte**; GraphQL chọn `id title`: **1.460 byte**. Thời gian phụ thuộc runtime và máy khách đo. Thời gian đo bằng console C# có trong log máy khách; bộ kiểm thử Python có số đo khác do overhead khác nhau. Không dùng kết quả loopback để khẳng định GraphQL luôn nhanh hơn REST.

## Bài tập và minh chứng

| Mục | Tệp / cách kiểm tra |
|---|---|
| BookGraphql đủ 8 bước | Source API, client, schema, requests.http, README; lịch sử commit B1 đến B8. |
| PI 4.2, truy vấn A/B/C | [Truy vấn](BookGraphql/PI4.2-TruyVan.graphql) và [mẫu PDF để in/chép tay](output/pdf/PI4.2-Mau-chep-tay.pdf); thao tác viết trên giấy cần sinh viên tự thực hiện. |
| EduSubmit đủ 8 bước | Source API, `SimpleGraphqlExecutor.cs`, client và phép đo byte. |
| BT1 maxPoints | Có ở record, dữ liệu mẫu, SDL, supported fields, switch và ca kiểm thử riêng. |
| BT2 truy vấn lồng | `EduSubmit/LoiGiai`, parser đệ quy riêng, cổng 5300. |
| BT3 hiệu năng 10 lần | `Measurements.cs`, log máy khách và `do-byte.json`. |
| BT4 thiết kế dashboard | [BT4-Dashboard.graphql](EduSubmit/BT4-Dashboard.graphql). |
| Phá thử | Bảng 4 cột trong README của từng bài; kết quả HTTP chi tiết trong `MinhChung`. |
| requests.http | BookGraphql 12 ca, EduSubmit 15 ca, BT2 6 ca. |

## Git và trạng thái nộp

Các commit theo bước được lưu trong Git; `bin/`, `obj/`, `.build/` nằm trong `.gitignore` và không được đưa vào commit. Kiểm tra bằng `git log --oneline` và `git ls-files`.

Thư mục tên **Bài 4** theo yêu cầu người dùng. Khi được yêu cầu nộp vào repo lớp, cần dùng đường dẫn `Bai4/BookGraphql` và `Bai4/EduSubmit` theo ảnh; có thể đổi tên thư mục gốc từ `Bài 4` thành `Bai4` ở bản dùng nộp. Tiêu đề PR theo mẫu `Bai4 - MSSV - Họ tên`. **Chưa nộp, chưa push, chưa tạo PR.**
