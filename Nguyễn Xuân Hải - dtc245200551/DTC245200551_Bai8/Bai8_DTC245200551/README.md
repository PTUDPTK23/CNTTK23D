# Bài 8 – Vận hành hệ thống phân tán bằng Docker Compose

**Sinh viên:** DTC245200551  
**Họ tên:** [Bổ sung họ tên theo hồ sơ lớp]  

## Cấu trúc
- `OpsDemo/`: hai dịch vụ WebApi và BackendWorker, Dockerfile, Compose, requests.http.
- `EduSubmitCompose/`: mã nguồn EduSubmit lấy từ Bài 7, bổ sung health check, 4 Dockerfile, Compose và requests.http.
- `anh/`: nơi lưu ảnh chụp thực tế B1–B6 và PT1a–PT4.

## Chạy OpsDemo
```powershell
cd OpsDemo
docker compose up -d --build
docker compose ps
```

## Chạy EduSubmit
```powershell
cd EduSubmitCompose
docker compose --profile client build
docker compose up -d
docker compose ps
docker compose run --rm realtime-client
```
RabbitMQ Management: http://localhost:15672 (guest/guest).

## Lưu ý kiểm thử
Ảnh minh chứng phải chụp trực tiếp từ máy chạy Docker; thư mục `anh/` hiện để trống, không dùng ảnh giả. Chụp B1–B6 và PT1a/PT1b/PT2a/PT2b/PT3a/PT3b/PT4 sau khi chạy các bước trong tài liệu hướng dẫn.

## Phạm vi cần hoàn thiện/đối chiếu
Bản này đã dựng cấu trúc nộp, tái sử dụng source Bài 7, bổ sung health-check, Dockerfiles và Compose. Phần OpsDemo nâng cao (công tắc lỗi, task/background service, retry Polly, POST job + Idempotency-Key, quan sát shutdown) và các ca phá thử PT1–PT4 cần được đối chiếu/hoàn tất theo `Bai8_Huong-dan-lam-bai_SV.pdf` trước khi coi là bản nộp cuối. Môi trường đóng gói hiện không có .NET SDK/Docker CLI nên chưa thể xác nhận build/run thực tế.
