# Bài 4 - REST và GraphQL

**Phan Đức Anh - DTC245200318**

Bài được tách theo yêu cầu thành hai bài thực hành độc lập:

- [BookGraphql](BookGraphql/README.md): máy chủ GraphQL thu nhỏ và client .NET 10.
- [EduSubmit](EduSubmit/README.md): điểm cuối GraphQL cho danh sách bài tập và bảng điều khiển.

Mỗi phần có solution, mã máy chủ/máy khách, `requests.http`, cách chạy và phần giải thích/phá thử riêng. Không cần gói NuGet GraphQL; hai ví dụ dùng bộ phân tích Regex học tập nên chưa thay thế parser GraphQL chuẩn.

## Thứ tự chạy

Chạy từng solution độc lập. BookGraphql dùng cổng 5200; EduSubmit GraphQL dùng cổng 5000 như đề.

```powershell
dotnet build BookGraphql/BookGraphql.slnx
dotnet build EduSubmit/GraphqlSubmissionSystem/GraphqlSubmissionSystem.slnx
```

## Nộp

Đường dẫn theo yêu cầu: `Phan Đức Anh - dtc245200318/Bai4/`. Hai phần được gửi trong cùng PR `Bai4 - dtc245200318 - Phan Đức Anh` theo hướng dẫn repo lớp.
