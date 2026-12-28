# BÀI 8 – MICROSERVICES VÀ OBSERVABILITY
- **Sinh viên:** Hà Yến Giang
- **MSSV:** DTC245200643


# PHẦN 2 – OPSDEMO
## O1. Tạo Solution và các Project
![O1 - Tạo solution và hai project WebApi, BackendWorker](anh/O1.png)

## O2. Xây dựng BackendWorker
![O2 - BackendWorker hoạt động và xử lý yêu cầu API](anh/O2.png)

## O3. WebApi gọi BackendWorker qua HTTP
Sử dụng `HttpClientFactory` để WebApi gửi yêu cầu HTTP đến BackendWorker. Đo thời gian phản hồi và xử lý trường hợp BackendWorker không phản hồi bằng mã HTTP 503.
![B1 - WebApi gọi BackendWorker thành công, API trả về HTTP 200](anh/B03.png)

# PHẦN 3 – EDUSUBMIT TRONG DOCKER COMPOSE

Sử dụng hệ thống EduSubmit từ Bài 7, bổ sung Health Check, tạo Dockerfile cho các dịch vụ và cấu hình `compose.yaml` để chạy toàn bộ hệ thống.

![B4 - Cấu hình Dockerfile cho các dịch vụ](anh/B4.png)

![B5 - Cấu hình Docker Compose](anh/B5.png)

![B6 - Khởi chạy và kiểm tra hệ thống EduSubmit](anh/B6.png)

---

# PHẦN 4 – PHÁ THỬ CÓ KIỂM SOÁT

Thực hiện các tình huống cố ý gây lỗi để kiểm tra khả năng phát hiện, xử lý và phục hồi của hệ thống.

![PT1a - Kết quả phá thử lần 1a](anh/PT1a.png)

![PT1b - Kết quả phá thử lần 1b](anh/PT1b.png)

![PT2a - Kết quả phá thử lần 2a](anh/PT2a.png)

![PT2b - Kết quả phá thử lần 2b](anh/PT2b.png)

![PT3a - Kết quả phá thử lần 3a](anh/PT3a.png)

![PT3b - Kết quả phá thử lần 3b](anh/PT3b.png)

![PT4 - Kết quả phá thử lần 4](anh/PT4.png)

---

# PHẦN 5 – BÀI TẬP CỘNG ĐIỂM

Thực hiện các bài tập mở rộng theo yêu cầu, gồm BT3 và BT4.

![B7 - Kết quả thực hiện bài tập cộng điểm](anh/B7.png)