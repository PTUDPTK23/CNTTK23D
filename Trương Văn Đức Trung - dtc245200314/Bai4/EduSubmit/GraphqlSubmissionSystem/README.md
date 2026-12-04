# EduSubmit GraphQL

Solution GraphqlSubmissionSystem có API và client console độc lập. API lắng nghe cổng 5000, trả dữ liệu mẫu từ bộ nhớ và expose REST cùng GraphQL để so sánh hai hình dạng phản hồi.

## Tám bước đã hoàn thành

1. Tạo GraphqlSubmissionSystem với Submission.GraphqlApi và Submission.GraphqlClient.
2. Tạo ba Assignment mẫu, quan hệ một-nhiều tới Submission.
3. Tạo GET /, GET /api/assignments và POST /graphql.
4. Đặt SimpleGraphqlExecutor trong cùng thư mục với Program.cs; kiểm tra query rỗng, dạng và trường hỗ trợ.
5. ShapeAssignment chỉ trả trường được hỏi; submissionCount do resolver đếm, dueDate định dạng ISO; có thêm maxPoints.
6. Client gửi hai query đúng cho hai màn hình và query sai score, đọc errors khi HTTP 400.
7. Đo số byte thật của REST GET và GraphQL POST cho màn hình danh sách.
8. requests.http có các ca REST/GraphQL; bảng dưới ghi dự đoán, chờ chạy thật.

## Chạy

Trong thư mục Bai4:

    dotnet build EduSubmit/GraphqlSubmissionSystem.slnx

Terminal 1:

    dotnet run --project EduSubmit/GraphqlSubmissionSystem/src/Submission.GraphqlApi --urls http://localhost:5000

Terminal 2:

    dotnet run --project EduSubmit/GraphqlSubmissionSystem/src/Submission.GraphqlClient -- http://localhost:5000

Hoặc chọn Submission.GraphqlApi - port 5000 / Submission.GraphqlClient trong .vscode/launch.json.

## Năm câu hỏi thiết kế GraphQL

1. Trường cho hai màn hình: danh sách sinh viên cần id, title, isOpen; dashboard giảng viên cần id, title, dueDate, submissionCount.
2. Kiểu và quan hệ: Assignment có id, title, description, dueDate, isOpen, maxPoints, submissions; mỗi Submission có studentCode và status; Assignment có nhiều Submission.
3. Điểm vào: Query.assignments, gửi bằng POST /graphql. Bản mini không có tham số.
4. Resolver: trường thông thường đọc thuộc tính; dueDate đổi thành yyyy-MM-dd; submissionCount tính từ Submissions.Count thay vì gửi cả mảng submissions.
5. Lỗi: query rỗng, sai dạng hoặc trường không hỗ trợ trả HTTP 400 và errors; query hợp lệ trả HTTP 200 và data.

## Vì sao dùng Dictionary và JsonElement?

Resolver dùng Dictionary với khóa là các trường client yêu cầu. Khi tuần tự hóa, API không gửi dư description, ngày hạn hoặc mảng submissions cho màn hình chỉ cần ba trường.

Client dùng JsonElement cho data vì query gọn và query dashboard có hình dạng JSON khác nhau; không cần DTO riêng hoặc DTO lớn cho mỗi màn hình. Client kiểm tra mã HTTP, đọc errors khi request thất bại, chỉ đọc data khi thành công.

## REST hay GraphQL cho EduSubmit?

REST phù hợp thao tác có URL/tài nguyên ổn định, mã HTTP rõ và cache đơn giản; đây vẫn là lựa chọn tốt cho tạo/đọc một submission. GraphQL phù hợp khi nhiều màn hình cần các tập trường khác nhau từ cùng Assignment: danh sách sinh viên lấy id/title/isOpen, dashboard lấy dueDate/submissionCount. Bài này giữ REST để đối chiếu và dùng GraphQL cho hai màn hình; GraphQL không tự làm truy vấn nhanh hơn, số byte bên dưới đo riêng cho cùng màn hình danh sách.

## Ba truy vấn client

- Danh sách sinh viên: assignments { id title isOpen }.
- Dashboard: assignments { id title dueDate submissionCount }.
- Lỗi có chủ ý: assignments { id score }; client in errors và tiếp tục, không sập.

Output client thật: [edusubmit-client.txt](docs/evidence/edusubmit-client.txt).

## So sánh kích thước phản hồi

Chỉ đếm bytes thân phản hồi qua HttpClient, không đếm header hay request:

- REST GET /api/assignments: 687 byte.
- GraphQL POST /graphql với id/title/isOpen: 189 byte, ít hơn REST 72,5% (REST lớn gấp 3,63 lần).

## Phá thử tám ca: dự đoán trước khi chạy

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
| --- | --- | --- | --- |
| Query assignments { Title } | 400 | 400, errors: Truong khong ho tro: Title. | Trường phân biệt hoa thường |
| Query assignments { submissions { status } } | 400 | 400, errors: Truy van can co dang ... (selection nested). | Parser mini chưa hỗ trợ trường lồng |
| Query assignment(id: 1) { title } | 400 | 400, errors: Truy van can co dang ... (argument/root unsupported). | Chưa hỗ trợ argument hoặc root assignment |
| Query assignments { id id title } | 200, id chỉ một lần | 200, chỉ id/title; trường id trùng đã loại bỏ. | Distinct loại trường trùng |
| query { banana { id } assignments { id } } | 200, lấy phần assignments | 200, chỉ trả assignments; root banana bị bỏ qua. | Regex tìm assignments và bỏ root không biết |
| POST không có Content-Type | 415 | 415 UnsupportedMediaType. | Model binding yêu cầu application/json |
| GET /graphql | 405 | 405 MethodNotAllowed. | Chỉ ánh xạ POST |
| Body { "q": "..." } | 400, Query null | 400, errors: Truy van GraphQL khong duoc rong. | Tên khóa không khớp GraphqlRequest.Query |

requests.http còn có query score bị từ chối, query rỗng và query bonus maxPoints.

## Ảnh kết quả chạy

Kết quả console thật được lưu tại docs/evidence/edusubmit-client.txt; số đo là thân response UTF-8, không gồm header.
