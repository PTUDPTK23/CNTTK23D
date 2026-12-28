# OpsDemo – Bài 8 (slide 20–34)

MSSV: dtc245200427

## Chuẩn bị

Mở VS Code tại OpsDemo. Terminal → New Terminal để mở PowerShell. Các lệnh bên dưới chạy trong thư mục chứa compose.yaml. Mở Docker Desktop và chờ Docker chạy.

```powershell
cd D:\CODE\Bai8\OpsDemo
docker version
dotnet build src/WebApi
dotnet build src/BackendWorker
```

MSSV nằm trong src/Shared/StudentInfo.cs và .env. Hai giá trị phải giống nhau.

## Chạy hai tiến trình (slide 21)

Mở hai terminal PowerShell trong VS Code, cùng ở OpsDemo.

Terminal 1
```powershell
dotnet run --project src/BackendWorker
```

Terminal 2
```powershell
dotnet run --project src/WebApi
```

Mở requests.http trong VS Code. Dùng tiện ích REST Client nếu có, bấm Send Request phía trên ca 4. Hoặc mở terminal thứ ba và chạy
```powershell
Invoke-RestMethod http://localhost:5000/api/status
```
B1 tự chụp hai terminal đang chạy và kết quả ca 4 có MSSV. Dừng hai tiến trình bằng Ctrl+C trước khi chạy Compose để tránh trùng cổng.

## Cấu hình (slide 22)

Trong terminal WebApi, chạy lần lượt. Dừng bằng Ctrl+C giữa các lần.

```powershell
dotnet run --project src/WebApi
# Terminal khác
Invoke-RestMethod http://localhost:5000/api/config
```

```powershell
$env:DEMO_RunMode="bien-moi-truong"
dotnet run --project src/WebApi
# Dừng rồi chạy tiếp
dotnet run --project src/WebApi -- --RunMode=dong-lenh
```
Dùng ca 3 để kiểm tra. Dòng lệnh ưu tiên hơn biến môi trường, biến môi trường ưu tiên hơn JSON. Xóa biến khi xong bằng `Remove-Item Env:DEMO_RunMode`.

## Docker và Compose (slide 23–27)

```powershell
docker compose up -d --build
docker compose ps
docker images
```
B2 tự chụp hai container healthy và ca 3 có runMode docker-compose. Dockerfile dùng SDK để build và ASP.NET runtime để chạy. Container WebApi gọi http://backendworker:8080. Máy thật dùng localhost:5000 và localhost:5100.

## Health và log (slide 28–29)

```powershell
Invoke-WebRequest http://localhost:5000/health
Invoke-WebRequest http://localhost:5000/health/ready
docker compose stop backendworker
Invoke-WebRequest http://localhost:5000/health
```

Khi backend dừng, /health vẫn trả 200, /health/ready trả 503. PowerShell có thể báo lỗi HTTP 503, đó là kết quả mong đợi.

```powershell
Invoke-WebRequest http://localhost:5000/health/ready -SkipHttpErrorCheck
docker compose start backendworker
docker compose logs -f backendworker
```
Ctrl+C để thoát xem log.

## Timeout và thử lại (slide 30–31)

Mở terminal 1 theo dõi log
```powershell
docker compose logs -f webapi
```
Ở terminal 2 chạy ca 5 rồi ca 6 trong requests.http. Có thể dùng lệnh PowerShell tương ứng
```powershell
Invoke-RestMethod http://localhost:5100/admin/fault -Method Post -ContentType 'application/json' -Body '{"mode":"fail","count":2}'
Invoke-RestMethod http://localhost:5000/api/status
```
B3 tự chụp kết quả 200 có elapsedMs và log hai lần thử lại. Mỗi lần chờ tối đa 2 giây, cả chuỗi tối đa 15 giây, tối đa 3 lần thử lại. Chạy ca 7–10 để quan sát chậm và lỗi kéo dài. Khi hết số lần thử, API trả 503.

## PT1 – Mất phản hồi (slide 32)

Trước khi thử, dự đoán bằng lời của bạn điều gì xảy ra khi gửi lại POST có và không có khóa. Chạy ca 11, 12, 13, sau đó 14, 15, 16. Xem log bằng `docker compose logs backendworker`. Nếu chạy từ dữ liệu mới, job 42701 có hai task và job 42702 có một task. Khi lặp lại, đổi khóa và job hoặc khởi động lại backend để đặt lại dữ liệu trong bộ nhớ.

## Dừng êm (slide 33)

```powershell
docker compose stop backendworker
docker compose logs backendworker
docker compose ps -a
docker compose start backendworker
```
Dừng êm cho phép StopAsync xử lý phần còn lại. Lệnh kill kết thúc ngay và có thể cho mã 137. Chỉ thực hiện trên OpsDemo của bạn.

## Quan sát (slide 34)

```powershell
docker compose ps -a
docker stats
docker compose logs -f webapi
docker compose logs -f
```
Ctrl+C để thoát stats hoặc logs. Kiểm tra trạng thái, log, /health và /health/ready theo thứ tự.

## Kết thúc

```powershell
docker compose down
```

Ảnh B1, B2, B3 do bạn tự chụp khi chạy. Kết quả thời gian và mã task phụ thuộc lần chạy thực tế. Bản này dùng RetryHandler tự viết để thực hiện timeout, thử lại và giãn cách vì môi trường tạo bài không tải được gói Microsoft.Extensions.Http.Resilience. Slide 30 minh họa AddStandardResilienceHandler; hai cách có cơ chế tương tự cho các ca thử trong bài này, nhưng không hoàn toàn giống nhau.
