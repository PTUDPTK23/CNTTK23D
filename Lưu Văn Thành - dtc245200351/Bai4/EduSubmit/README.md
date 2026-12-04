# EduSubmit - GraphQL API & Client

## Cấu trúc project
- `src/EduSubmit.Api`: GraphQL API & REST endpoint (`/graphql`, `/api/assignments`)
- `src/EduSubmit.Client`: Console client kiểm thử GraphQL, so sánh byte REST vs GraphQL và chạy 8 test cases

## So sánh dung lượng byte (REST vs GraphQL)
- REST (`GET /api/assignments`): trả về toàn bộ dữ liệu theo cấu trúc endpoint cố định
- GraphQL (`{ assignments { id title submissionCount } }`): chỉ lấy đúng các trường cần thiết, giảm lượng byte truyền tải khi truy vấn chọn lọc

## Tổng hợp 8 test cases
1. **Query rỗng**: trả về `errors`
2. **Thiếu dấu ngoặc `}`**: lỗi cú pháp GraphQL, trả về `errors`
3. **Trường không tồn tại**: lỗi validation schema, trả về `errors`
4. **Root field không tồn tại**: lỗi không tìm thấy field trên query root, trả về `errors`
5. **ID không tồn tại**: trả về `assignment: null` (không lỗi cú pháp/schema)
6. **Sai kiểu dữ liệu ID**: truyền số vào trường `ID` gây lỗi kiểu dữ liệu, trả về `errors`
7. **Query hợp lệ**: không có `errors`, trả về đầy đủ `data`
8. **JSON lỗi cú pháp**: trả về lỗi HTTP/JSON không hợp lệ

## Ảnh minh chứng
Các ảnh chụp màn hình quá trình chạy và kiểm thử được lưu trong thư mục `anh/` của bài làm.