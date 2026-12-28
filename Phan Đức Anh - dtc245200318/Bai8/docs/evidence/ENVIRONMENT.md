# Ghi chú môi trường kiểm chứng

- .NET SDK: 10.0.401 và 10.0.403.
- RabbitMQ.Client 7.1.2 có trong cache NuGet cục bộ.
- Các package .NET đã restore từ cache; NU1900 xuất hiện do NuGet không truy cập được dịch vụ kiểm tra lỗ hổng.
- Dùng -m:1 khi build solution để tránh lỗi graph restore của MSBuild trên host này.
- Không có lệnh docker trong PATH; C:\Program Files\Docker\Docker\resources\bin\docker.exe cũng không tồn tại.
- Không chạy docker compose up, không kết nối RabbitMQ container, không tạo ảnh B1–B6 hoặc PT1a–PT4.
- Chạy build hai solution .NET độc lập; kết quả chi tiết được lưu ở OpsDemo-build.txt và EduSubmitCompose-build.txt sau khi hoàn tất.

Khi Docker Desktop sẵn sàng, chạy toàn bộ ca trong README.md và chụp kết quả thật vào anh/.
