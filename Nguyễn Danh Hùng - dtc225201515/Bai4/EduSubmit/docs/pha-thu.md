# Bảng phá thử EduSubmit

Các dự đoán dưới đây được ghi trước lần kiểm thử. Các ca 2–7 gửi JSON đúng định dạng và kiểm tra lỗi từ executor. Các ca 1 và 8 kiểm tra đầu vào HTTP.

| Ca | Đầu vào | Dự đoán trước khi chạy | Kết quả thực tế |
| --- | --- | --- | --- |
| 1 | Body `{}`, thiếu `query` | HTTP 400, có `errors` báo thiếu truy vấn | HTTP 400. Thiếu trường query hoặc truy vấn rỗng. |
| 2 | `{ courses { id } }` | HTTP 200, `errors` báo sai trường gốc | HTTP 200. Trường gốc 'courses' không tồn tại. |
| 3 | `{ assignments }` | HTTP 200, `errors` yêu cầu chọn trường cho `assignments` | HTTP 200. Trường assignments phải có danh sách trường trong cặp dấu '{' và '}'. |
| 4 | `{ assignments {} }` | HTTP 200, `errors` yêu cầu ít nhất một trường | HTTP 200. Phải chọn ít nhất một trường của Assignment. |
| 5 | `{ assignments { deadline } }` | HTTP 200, `errors` báo trường `deadline` không tồn tại | HTTP 200. Trường 'deadline' không tồn tại trên kiểu Assignment. |
| 6 | `{ assignments { id { value } } }` | HTTP 200, `errors` báo `id` là giá trị đơn | HTTP 200. Trường 'id' là giá trị đơn và không nhận trường con. |
| 7 | `{ assignments { id }`, thiếu ngoặc đóng truy vấn | HTTP 200, `errors` báo thiếu dấu `}` | HTTP 200. Cần dấu '}' đóng truy vấn. |
| 8 | Body `{"query":` là JSON dở dang | HTTP 400, có `errors` báo body JSON sai | HTTP 400. Body phải là JSON với trường query kiểu chuỗi. |

Script xác nhận cả tám phản hồi chứa `errors`, không có `data` và khớp dự đoán. Trong lần chạy ngày 04/12/2026, thêm một lượt nộp cho bài có ID 4 qua REST trả HTTP 201 và làm `submissionCount` tăng từ 0 lên 1.
