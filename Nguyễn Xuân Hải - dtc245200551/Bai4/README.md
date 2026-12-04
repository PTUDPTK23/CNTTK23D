# Bài 4 – REST và GraphQL
**Nguyễn Xuân Hải – dtc245200551**

## Chạy trên .NET 10 (PowerShell)
Mở thư mục Bai4 trong VS Code. Tắt server Bài 3 đang dùng cổng 5000.

Terminal 1:
```powershell
 dotnet build GraphqlSubmissionSystem/GraphqlSubmissionSystem.slnx
 dotnet run --project GraphqlSubmissionSystem/src/Submission.GraphqlApi --urls http://localhost:5000
```
Terminal 2:
```powershell
 dotnet run --project GraphqlSubmissionSystem/src/Submission.GraphqlClient -- http://localhost:5000
```
BookGraphql: hai terminal tương tự:
```powershell
 dotnet build BookGraphql/BookGraphql.slnx
 dotnet run --project BookGraphql/src/BookGraphql.Api --urls http://localhost:5200
```
```powershell
 dotnet run --project BookGraphql/src/BookGraphql.Client -- http://localhost:5200
```
Mở requests.http trong mỗi solution, dùng REST Client để Send Request.

## 5 câu hỏi thiết kế
1. Sinh viên cần id, title, isOpen; giảng viên cần id, title, dueDate, submissionCount.
2. Assignment có quan hệ một-nhiều với Submission; schema.graphql mô tả kiểu và trường.
3. Query.assignments là điểm vào đọc, POST /graphql; REST giữ thao tác nộp bài.
4. Resolver lấy dữ liệu bộ nhớ; submissionCount đếm lượt nộp thực tế; REST và SignalR dùng chung danh sách như Bài 3.
5. Rỗng, sai cú pháp hoặc trường lạ trả 400; giới hạn độ dài và độ sâu; sai HTTP method trả 405.

Dictionary chỉ chứa khóa được yêu cầu, tránh DTO cố định. JsonElement cho client đọc các hình dạng JSON khác nhau. REST phù hợp tạo/nộp bài, HTTP cache; GraphQL phù hợp màn hình tổng hợp, giảm dữ liệu thừa và số lượt gọi. SignalR vẫn đẩy trạng thái.

## Bài tập
BT1: maxPoints có trong record, seed, schema và resolver. BT2: parser đệ quy cho submissions. BT3: client đo byte thân phản hồi và thời gian thực của 10 lần gọi mỗi loại, không dùng số giả. BT4: dashboard.graphql là SDL thiết kế, không phải endpoint đã triển khai.

## Phá thử
Chạy và điền cột thực tế; môi trường tạo mã không có SDK .NET nên chưa kiểm thử runtime.

| Thao tác | Dự đoán | Kết quả thực tế | Giải thích |
|---|---|---|---|
| score | 400 | Chưa chạy | Không có trong schema |
| Title | 400 | Chưa chạy | Phân biệt hoa thường |
| query rỗng | 400 | Chưa chạy | Kiểm tra đầu vào |
| GET /graphql | 405 | Chưa chạy | Chỉ MapPost |
| thiếu Content-Type | 415 | Chưa chạy | Model binding JSON |
| submissions lồng | 200 | Chưa chạy | BT2 đã bổ sung parser |
| banana kèm assignments | 400 | Chưa chạy | Parser chặt hơn Regex mẫu |

## Minh chứng và Git
Chụp terminal build, client, các ca requests.http vào Screenshots. Không ghi kết quả chưa chạy là kết quả thật. Khi làm trên repo lớp, commit theo 8 bước thực tế: solution, seed/schema, endpoint, parser, resolver, client, đo byte, kiểm thử/README. PR: `Bai4 - dtc245200551 - Nguyễn Xuân Hải`. ZIP không chứa lịch sử commit hay PR; cần thực hiện trên repo lớp. Bản này hỗ trợ tập con GraphQL phục vụ bài tập; không triển khai argument, variable, alias, mutation nâng cao của LoiGiai.
