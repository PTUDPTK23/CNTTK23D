# Trả lời câu hỏi đầu giờ – Bài 4, trang 66

**Bùi Quang Huy – dtc245200387**

## 1. Một API có phục vụ được cả màn hình cần 2 trường và màn hình cần 5 trường không?

Có. Cả hai màn hình gửi truy vấn đến cùng `POST /graphql` và tự chọn trường. Ví dụ một màn hình hỏi `assignments { id title }`, màn hình khác hỏi `assignments { id title description dueDate submissionCount }`. Máy chủ kiểm tra theo lược đồ rồi trả JSON chứa đúng các trường đã chọn.

## 2. Màn hình chi tiết lượt nộp cần gọi máy chủ mấy lần?

Trong cách chia điểm cuối REST của ví dụ bài giảng, máy khách gọi **4 lần** để lấy bài tập, sinh viên, lượt nộp và kết quả. Với GraphQL, máy khách có thể lấy các phần đó trong **1 lần** bằng truy vấn lồng nếu lược đồ có các quan hệ tương ứng. Máy chủ gọi các resolver để ghép dữ liệu trả về.

## 3. Khi nào đáng thêm GraphQL? Có nên bỏ REST không?

GraphQL phù hợp khi nhiều màn hình cần các tổ hợp trường khác nhau hoặc phải đọc nhiều dữ liệu liên quan. Trong EduSubmit, giữ REST cho các thao tác có hợp đồng ổn định như tạo bài tập, nộp bài và đọc trạng thái. Những lượt GET phù hợp vẫn có thể dùng bộ nhớ đệm HTTP. Dùng GraphQL cho màn hình tổng hợp cần tự chọn trường, và dùng SignalR để nhận thông báo trạng thái.
