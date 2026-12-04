# Bài 4.2 – EduSubmit GraphQL

Nguyễn Danh Hùng · `dtc225201515`

EduSubmit mở rộng Web API của Bài 1 với một điểm cuối `POST /graphql`. REST và GraphQL dùng chung kho bài tập và lượt nộp trong bộ nhớ.

## Tám bước thực hiện

1. Tạo solution với máy chủ ASP.NET Core `Submission.Api` và console `Submission.Client`.
2. Tạo dữ liệu bài tập và lượt nộp mẫu trong `EduSubmitStore`, rồi đăng ký kho dùng chung.
3. Tạo `SimpleGraphqlExecutor.cs` để đọc truy vấn và kiểm tra thao tác, trường gốc, cặp ngoặc và danh sách trường.
4. Tạo resolver cho từng trường. `submissionCount` đếm lượt nộp theo mã bài tập từ kho dữ liệu khi được yêu cầu.
5. Ánh xạ `POST /graphql`, đọc JSON và trả `data` hoặc `errors`.
6. Viết máy khách `HttpClient` gửi hai truy vấn hợp lệ và một truy vấn lỗi. Client kiểm tra HTTP và `errors` trước khi sử dụng `data`.
7. Đo số byte của hai phản hồi REST và GraphQL dùng cho màn hình danh sách.
8. Ghi dự đoán trước, chạy tám ca phá thử và kiểm tra số lượt nộp thay đổi sau khi thêm dữ liệu qua REST.

## Chạy thử

Cần .NET 10 SDK. Chạy lệnh dưới đây tại thư mục `EduSubmit` trong terminal thứ nhất.

```powershell
dotnet run --project src/Submission.Api --urls http://localhost:5104
```

Mở terminal thứ hai tại cùng thư mục.

```powershell
dotnet run --project src/Submission.Client -- http://localhost:5104
```

Để chạy tám ca phá thử và kiểm tra resolver, dùng PowerShell 7.

```powershell
pwsh -NoProfile -File ./scripts/verify.ps1
```

Script tạo một lượt nộp mẫu qua REST trong máy chủ cục bộ. Khởi động lại server để quay về bộ dữ liệu mẫu.

## Ba truy vấn từ máy khách

```graphql
query DanhSach {
  assignments { id title }
}

query SoLuotNop {
  assignments { id title submissionCount }
}

query TruongSai {
  assignments { id deadline }
}
```

- `DanhSach` trả ba bài tập, mỗi bài có hai trường `id` và `title`.
- `SoLuotNop` trả thêm `submissionCount`, lần lượt là 2, 1 và 0 khi mới khởi động. Sau khi gửi thêm một lượt nộp cho Bài 4 qua REST, resolver trả từ 0 thành 1.
- `TruongSai` trả `errors` vì `deadline` không có trong kiểu `Assignment`. Client đọc và in thông báo lỗi.

## So sánh byte cho màn hình danh sách

Màn hình hiện `id` và `title` của cùng ba bài tập. Số đo lấy từ body JSON chưa nén mà `HttpClient` nhận được, bao gồm phần bao `data` của GraphQL.

| Yêu cầu | Trường nhận được | Số byte đo thực tế |
| --- | --- | ---: |
| `GET /api/assignments` | `id`, `title`, `description` | 333 |
| `POST /graphql` với truy vấn `DanhSach` | `id`, `title` | 128 |

GraphQL giảm **205 byte (61,6%)** cho cặp yêu cầu này. Số đo chỉ tính body phản hồi. Nội dung dữ liệu, cách mã hóa JSON và các trường được yêu cầu có thể làm thay đổi kết quả.

Executor minh họa một tập con GraphQL gồm một thao tác đọc với trường gốc `assignments` và các trường `id`, `title`, `description`, `submissionCount`. Nó hỗ trợ tên thao tác tùy chọn và chú thích. Biến, đối số, bí danh, fragment và mutation nằm ngoài phạm vi triển khai. JSON hợp lệ chứa truy vấn sai trả HTTP 200 cùng `errors`. Body sai JSON hoặc thiếu `query` trả HTTP 400 cùng `errors`.

[Nhật ký tám ca phá thử](docs/pha-thu.md)
