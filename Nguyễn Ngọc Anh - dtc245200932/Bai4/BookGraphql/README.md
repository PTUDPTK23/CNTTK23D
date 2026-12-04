### Bước 1: Khởi tạo Solution và các Project thành phần
* Tạo solution `BookGraphql.slnx` và hai project:
  ![alt text](image.png)
### Bước 2: Khởi tạo dữ liệu mẫu và Endpoint kiểm tra sức khỏe (`GET /`)
![alt text](image-1.png)
### Bước 3: Thiết lập Endpoint tiếp nhận truy vấn (`POST /graphql`)
![alt text](image-2.png)
### Bước 4: Phân tích cú pháp truy vấn (`ParseBookFields`)
![alt text](image-3.png)
### Bước 5: Kiểm tra tính hợp lệ của truy vấn (Validation)
![alt text](image-4.png)
### Bước 6: Định hình dữ liệu mức đối tượng (`ShapeBook`)

![alt text](image-5.png)
### Bước 7: Chuẩn hóa cấu trúc phản hồi (`GraphqlResponse`) và Kiểm thử
![alt text](image-6.png)
### Bước 8: Xây dựng ứng dụng máy khách (`BookGraphql.Client`)

![alt text](image-7.png)