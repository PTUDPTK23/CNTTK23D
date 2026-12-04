# Nhật ký Bài 4 – REST và GraphQL (Đỗ Trọng Dũng – dtc245200730)

Nhật ký đầy đủ (lệnh, kết quả, ảnh, giải thích) ở [../README.md](../README.md). File này tóm tắt tiến trình theo commit và các bảng thí nghiệm.

## Tiến trình theo bước

| Phần | Bước | Commit | Việc | Kết quả thấy được | Ảnh |
|---|---|---|---|---|---|
| BookGraphql | 1 | `buoc 1` | Solution `BookGraphql` + `BookGraphql.Api`, `BookGraphql.Client`, không gói NuGet | Build succeeded, 0 Error(s) | `anh/book-buoc1-build.png` |
| BookGraphql | 2 | `buoc 2` | Lược đồ SDL + `record Book`, 5 cuốn sách trong bộ nhớ | Log `Da nap 5 cuon sach vao bo nho.` | `anh/book-buoc2-dulieu.png` |
| BookGraphql | 3 | `buoc 3` | `MapPost("/graphql")` + `GraphqlRequest`/`GraphqlResponse` | `GET /` → 200; `POST /graphql` trả lại văn bản truy vấn; `GET /graphql` → 405 | `anh/book-buoc3-diemcuoi.png` |
| BookGraphql | 4 | `buoc 4` | `ParseBookFields` bằng Regex | `books { id title }` → `["id","title"]`; `book(id: 3)` → `[]` | `anh/book-buoc4-parse.png` |
| BookGraphql | 5 | `buoc 5` | `ExecuteQuery` kiểm tra 4 nấc | `price` → 400 `Truong khong ho tro` | `anh/book-buoc5-kiemtra.png` |
| BookGraphql | 6 | `buoc 6` | `ShapeBook` (resolver) + `Dictionary` | Chỉ còn khóa được hỏi | `anh/book-buoc6-shape.png` |
| BookGraphql | 7 | `buoc 7` | Máy khách 3 truy vấn, `JsonElement` | 2 khóa / 5 khóa / `Loi 400` | `anh/book-buoc7-client.png` |
| BookGraphql | 8 | `buoc 8` | `requests.http` 11 ca + phá thử | `dat 11/11 ca`; máy chủ tắt → máy khách không sập | `anh/book-buoc8-requests.png`, `anh/book-buoc8-maychutat.png` |
| EduSubmit | 1 | `buoc 1` | Solution `GraphqlSubmissionSystem` + 2 project | Build succeeded, 0 Error(s) | `anh/edu-buoc1-build.png` |
| EduSubmit | 2 | `buoc 2` | `record Assignment`, `Submission` + 3 bài tập mẫu | 3 bài tập, 3 lượt nộp; REST 576 byte | `anh/edu-buoc2-dulieu.png` |
| EduSubmit | 3 | `buoc 3` | `MapPost("/graphql")` + `SimpleGraphqlExecutor` tạo một lần | `GET /` → 200 thông tin dịch vụ | `anh/edu-buoc3-diemvao.png` |
| EduSubmit | 4 | `buoc 4` | `Execute` 3 nấc, `SupportedAssignmentFields` + `Except` | `score` → 400 `Truong khong ho tro: score.` | `anh/edu-buoc4-kiemtra.png` |
| EduSubmit | 5 | `buoc 5` | `ShapeAssignment`, `submissionCount` tính ra | `submissionCount` 2 / 1 / 0 | `anh/edu-buoc5-shape.png` |
| EduSubmit | 6 | `buoc 6` | Máy khách: 2 màn hình + 1 truy vấn lỗi | 3 khối kết quả | `anh/edu-buoc6-client.png` |
| EduSubmit | 7 | `buoc 7` | Đo byte REST và GraphQL + BT3 gọi 10 lần | 576 so với 189 byte; 10 lần: 5760 so với 1460 byte | `anh/edu-buoc7-dobyte.png` |
| EduSubmit | 8 | `buoc 8` | BT1 `maxPoints`, `requests.http` 15 ca, phá thử, thiết kế, BT4 SDL | `dat 15/15 ca`; REST 620 byte, GraphQL vẫn 189 byte | `anh/edu-buoc8-bt1.png`, `anh/edu-buoc8-requests.png`, `anh/edu-buoc8-maychutat.png` |

## Đo kích thước phản hồi (EduSubmit, màn hình danh sách)

| Lần đo | REST `GET /api/assignments` | GraphQL `id title isOpen` | GraphQL nhẹ hơn |
|---|---|---|---|
| Slide (28/11/2026) | 596 byte | 207 byte (có `"hasErrors":false`) | 65% |
| Bước 7 | 576 byte | 189 byte | 67% |
| Bước 8 (sau BT1 `maxPoints`) | 620 byte | 189 byte | 70% |

| BT3 – 10 lần `id title` | REST tổng byte | GraphQL tổng byte | Tỉ lệ byte |
|---|---|---|---|
| Slide | 6 840 | 1 460 | 4,7 lần |
| Bước 7 | 5 760 | 1 460 | 3,9 lần |
| Bước 8 (sau BT1) | 6 200 | 1 460 | 4,2 lần |

Thời gian 10 lần mỗi kiểu chỉ khoảng 1,5–3 ms trên `localhost`, mỗi lần chạy một khác, GraphQL không nhanh hơn: lợi ích nằm ở số byte, thấy rõ trên mạng di động chậm.

## Bài tập cuối chương

| BT | Mức | Trạng thái |
|---|---|---|
| BT1 – thêm trường `maxPoints` | Dễ | Đã làm (bước 8), ca 4 trong `requests.http` |
| BT2 – truy vấn lồng `submissions { ... }` | Khó | Chưa làm: vẫn trả 400 `Truy van can co dang...` (ca 9) |
| BT3 – đo 10 lần REST và GraphQL | Vừa | Đã làm (bước 7), có trong máy khách |
| BT4 – lược đồ SDL bảng điều khiển giảng viên | Thiết kế | Đã viết SDL trong README (bước 8) |
