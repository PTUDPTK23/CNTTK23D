# Bài 4 – Các kiểu API phía máy khách: REST và GraphQL

Sinh viên: **Dương Ngô Hùng** – MSSV **dtc245200279** – lớp CNTT K23D.

| Thư mục | Nội dung | Cổng | README |
|---|---|---|---|
| [BookGraphql/](BookGraphql/) | Phần 2: máy chủ GraphQL tối giản (8 bước), máy khách 3 truy vấn, phá thử, luyện tập PI 4.2 | 5200 | [BookGraphql/README.md](BookGraphql/README.md) |
| [EduSubmit/](EduSubmit/) | Phần 3: `GraphqlSubmissionSystem` – `/graphql` cho danh sách bài tập, `SimpleGraphqlExecutor`, `submissionCount`, BT1 `maxPoints`, so sánh byte REST/GraphQL, phá thử 8 ca | 5000 | [EduSubmit/README.md](EduSubmit/README.md) |

Không dùng gói NuGet nào ngoài mẫu `dotnet new web` / `dotnet new console`. Build cả hai solution: 0 lỗi.

## Chạy nhanh

```powershell
cd BookGraphql
dotnet run --project src/BookGraphql.Api --urls http://localhost:5200      # terminal 1
dotnet run --project src/BookGraphql.Client -- http://localhost:5200        # terminal 2

cd EduSubmit
dotnet run --project src/Submission.GraphqlApi --urls http://localhost:5000 # terminal 1
dotnet run --project src/Submission.GraphqlClient -- http://localhost:5000  # terminal 2
```

## Đối chiếu thang điểm

| Tiêu chí | Minh chứng |
|---|---|
| Chạy đúng | BookGraphql: 3 truy vấn (2 khóa, 5 khóa, lỗi 400). EduSubmit: 2 truy vấn (danh sách, bảng điều khiển) + truy vấn lỗi. Ảnh trong `docs/` mỗi bài. |
| Đúng cơ chế GraphQL | Một điểm cuối `POST /graphql`; kiểm tra truy vấn theo nấc trước khi thực thi; phản hồi có `data` hoặc `errors`; `submissionCount` do resolver tính. |
| Xử lý lỗi | Rỗng / sai dạng / trường lạ / sai hoa thường → 400 + `errors` rõ ràng; máy khách kiểm tra mã trạng thái và `errors` trước khi dùng `data`, bắt lỗi mạng nên không sập khi máy chủ tắt. |
| Thí nghiệm | Bảng phá thử có cột dự đoán: BookGraphql 8 dòng, EduSubmit 8 ca. |
| Nộp đúng quy cách | Thư mục `Bai4/`, một PR `Bai4 - dtc245200279 - Dương Ngô Hùng`, commit theo bước, không có `bin/`, `obj/`. |
