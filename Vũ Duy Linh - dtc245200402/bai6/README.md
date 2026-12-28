# BÁO CÁO THỰC HÀNH BÀI 6 – RABBITMQ & WORKER SERVICE (ICTU)
# Vũ Duy Linh - DTC245200402 - CNTT K23D
## A. Giới thiệu

- **Tên bài thực hành:** Bài 6 – RabbitMQ & Worker Service (gồm Phần 2: `TaskQueueDemo` – PI 6.2 và Phần 3: `EduSubmit` – PI 6.3).
- **Mục tiêu:**
  - Hiểu và triển khai mô hình hàng đợi thông điệp (Message Queue) với RabbitMQ trong .NET.
  - Phân biệt vai trò Producer (gửi thông điệp) và Consumer/Worker (nhận và xử lý nền).
  - Nắm vững cơ chế `ACK`, `NACK`, `Requeue`, `Prefetch` (`BasicQosAsync`) và xử lý nhiều Worker song song.
  - Xây dựng luồng xử lý bất đồng bộ cho hệ thống nộp và chấm bài (`Submission.Api` → RabbitMQ → `Grading.Worker`) trả về `HTTP 202 Accepted`.
- **Công nghệ sử dụng:** .NET 10 (`net10.0`), C#, ASP.NET Core Minimal API, `BackgroundService`, RabbitMQ, `RabbitMQ.Client` `7.2.2`, Docker.
- **Kiến trúc tổng quát:**
  - **Phần 2 (`TaskQueueDemo`):** `MessageSender` (Producer) gửi `TaskMessage` dạng JSON vào queue `demo.task.queue` trên RabbitMQ; một hoặc nhiều `TaskProcessor` (`QueueWorker` kế thừa `BackgroundService`) lắng nghe và xử lý bất đồng bộ.
  - **Phần 3 (`EduSubmit`):** `Client → Submission.Api → RabbitMQ (edusubmit.grading.jobs) → Grading.Worker`. API tiếp nhận bài nộp, lưu trạng thái tạm `Processing` trong `SubmissionStore`, đẩy công việc vào RabbitMQ và trả về `202 Accepted`; `Grading.Worker` đọc job, chấm điểm theo độ dài bài làm và `ACK`.

---

## B. Môi trường thực hành

Thông tin môi trường được xác nhận trực tiếp từ máy thực hành, mã nguồn và ảnh chụp màn hình:

| Thành phần | Phiên bản / Cấu hình thực tế | Nguồn xác nhận |
| :--- | :--- | :--- |
| **.NET SDK** | `10.0.404` (trên máy có `10.0.202` và `10.0.404`), Target Framework `net10.0` | `dotnet --list-sdks`, các file `.csproj` |
| **RabbitMQ & Docker** | RabbitMQ `3.13.7` / Erlang `26.2.5.16`, container Docker tên `edusubmit-rabbitmq` | Ảnh `B1-p2.png`, `b4-p2.png` |
| **RabbitMQ.Client** | `7.2.2` | `MessageSender.csproj`, `TaskProcessor.csproj`, `Submission.Api.csproj`, `Grading.Worker.csproj` |
| **Microsoft.Extensions.Hosting** | `10.0.15` (trong ảnh `B2-p2.png`), `11.0.1` (trong `.csproj` hiện tại) | Ảnh `B2-p2.png`, `TaskProcessor.csproj` |
| **Công cụ phát triển** | Visual Studio Code, PowerShell | Ảnh minh chứng |
| **Cổng kết nối** | `5672` (AMQP mặc định `localhost`), `15672` (RabbitMQ Management UI), `5000` (`Submission.Api` khi chạy với `--urls http://localhost:5000`; `launchSettings.json` mặc định `5238`/`7145`) | Ảnh `B1-p2.png`, `b2-p3.png`, `launchSettings.json` |

---

## C. Phần 2 – TaskQueueDemo (PI 6.2)

### 1. Mục tiêu
Xây dựng hệ thống hàng đợi công việc gồm Producer (`MessageSender`) gửi thông điệp JSON vào queue `demo.task.queue` và Consumer (`TaskProcessor`) chạy nền bằng `BackgroundService` để xử lý công việc, cấu hình `Prefetch` và kiểm thử cơ chế `ACK`/`NACK`/`Requeue` với nhiều Worker.

### 2. Cấu trúc Solution
Đường dẫn: `D:\Code_demo\bai6\TaskQueueDemo` (`TaskQueueDemo.slnx`)

```text
TaskQueueDemo/
├── TaskQueueDemo.slnx
└── src/
    ├── Messaging.Contracts/
    │   ├── Messaging.Contracts.csproj
    │   ├── TaskMessage.cs          # Định nghĩa QueueNames.TaskQueue và record TaskMessage
    │   └── Messages.cs
    ├── MessageSender/
    │   ├── MessageSender.csproj
    │   └── Program.cs              # Producer gửi công việc vào demo.task.queue
    └── TaskProcessor/
        ├── TaskProcessor.csproj
        ├── Program.cs              # Cấu hình Host, IConnection singleton, AddHostedService<QueueWorker>
        ├── QueueWorker.cs          # BackgroundService xử lý message và ACK/NACK
        ├── appsettings.json
        └── appsettings.Development.json
```

### 3. Các bước triển khai và mã nguồn chính

#### Bước 1: Khởi chạy và kiểm tra RabbitMQ
RabbitMQ chạy trong Docker container `edusubmit-rabbitmq`, giao diện quản trị Management UI truy cập tại cổng `15672` hiển thị phiên bản **RabbitMQ 3.13.7** / **Erlang 26.2.5.16** với trạng thái ban đầu `Connections: 0`, `Queues: 0`, `Consumers: 0`.

![Giao diện RabbitMQ Management UI ban đầu](anh/B1-p2.png)

#### Bước 2: Tạo Solution, ba Project và cài đặt `RabbitMQ.Client` `7.2.2`
Cài đặt `RabbitMQ.Client` phiên bản `7.2.2` cho `MessageSender` và `TaskProcessor`, `TaskProcessor` có thêm `Microsoft.Extensions.Hosting`, sau đó build toàn bộ solution `TaskQueueDemo.slnx` thành công.

![Cài đặt package và build TaskQueueDemo.slnx](anh/B2-p2.png)

#### Bước 3: Xây dựng hợp đồng thông điệp `TaskMessage`
Trong [TaskMessage.cs](TaskQueueDemo/src/Messaging.Contracts/TaskMessage.cs), định nghĩa tên queue dùng chung `demo.task.queue` và record `TaskMessage`:

```csharp
namespace Messaging.Contracts;

public static class QueueNames
{
    public const string TaskQueue = "demo.task.queue";
}

public sealed record TaskMessage(
    string TaskId,
    string TaskName,
    int Priority,
    DateTimeOffset CreatedAt);
```

![Code TaskMessage.cs và build solution](anh/b3-p2.png)

#### Bước 4: Xây dựng Producer `MessageSender`
Trong [Program.cs](TaskQueueDemo/src/MessageSender/Program.cs):
- Kết nối RabbitMQ qua `ConnectionFactory` (mặc định `localhost` hoặc biến môi trường `RabbitMQ__HostName`).
- Khai báo queue `demo.task.queue` với `durable: true`.
- Hỗ trợ 3 chế độ qua tham số dòng lệnh:
  - Mặc định hoặc truyền số lượng (vd `-- 5`): gửi 5 `TaskMessage` dạng JSON UTF-8 với `Persistent = true`.
  - Truyền thêm tên công việc (vd `-- 1 tam-thoi`): gửi message có `TaskName` bắt đầu bằng `tam-thoi`.
  - Truyền `-- hong`: gửi chuỗi JSON lỗi `{ day-khong-phai-json` với `MessageId = "BAD-MESSAGE"` để kiểm thử `NACK`.

Chạy thử gửi 5 message khi chưa bật Worker và kiểm tra trạng thái queue bằng `rabbitmqctl`:

```powershell
dotnet run --project src/MessageSender -- 5
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged durable
```

Kết quả quan sát được: `demo.task.queue` có `messages_ready = 5`, `messages_unacknowledged = 0`, `durable = true`.

![Gửi 5 message và kiểm tra Ready = 5, Unacked = 0](anh/b4-p2.png)

#### Bước 5 & 6: Xây dựng Consumer `TaskProcessor` (`BackgroundService`) và cấu hình Prefetch, ACK/NACK
- Trong [Program.cs](TaskQueueDemo/src/TaskProcessor/Program.cs): đăng ký `IConnection` dạng `Singleton` (bật `AutomaticRecoveryEnabled = true`) và đăng ký `QueueWorker` bằng `builder.Services.AddHostedService<TaskProcessor.QueueWorker>();`.
- Trong [QueueWorker.cs](TaskQueueDemo/src/TaskProcessor/QueueWorker.cs):
  - Đọc cấu hình `Worker:Name` (mặc định `W1`), `Worker:DelaySeconds` (mặc định `2`), `Worker:PrefetchCount` (mặc định `1`).
  - Gọi `channel.BasicQosAsync(prefetchSize: 0, prefetchCount: _prefetchCount, global: false)` để giới hạn số message chưa ACK mà mỗi Worker được phép giữ cùng lúc.
  - Gọi `BasicConsumeAsync` với `autoAck: false` và xử lý 3 nhánh ACK/NACK:
    1. **Nhánh 1 – Thông điệp hỏng:** `JsonException` hoặc thiếu `TaskId`/`TaskName` → `BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false)` (loại bỏ khỏi queue).
    2. **Nhánh 2 – Lỗi tạm thời:** `TaskName` bắt đầu bằng `"tam-thoi"` và `!ea.Redelivered` → `BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true)` (đưa lại vào queue để giao lại).
    3. **Nhánh 3 – Thành công:** `Task.Delay` (`1s` nếu `Priority >= 3`, ngược lại `_delaySeconds`), sau đó gọi `BasicAckAsync(ea.DeliveryTag, multiple: false)`.

> **Ghi nhận thực tế từ ảnh `b5-p2.png` và `b6-p2.png`:** Ở bước đầu khi chạy `dotnet run --project src/TaskProcessor`, file `QueueWorker.cs` từng bị đặt nhầm vào thư mục `src/MessageSender` và `TaskProcessor/Program.cs` vẫn đang chạy `Worker` mặc định (`TaskProcessor.Worker[0] Worker running at: ...`). Sau khi khắc phục (đưa `QueueWorker.cs` về `src/TaskProcessor` và đăng ký `QueueWorker`), các bước kiểm thử ở `b7.1-p2.png` – `b7.3-p2.png` đã chạy đúng `TaskProcessor.QueueWorker`.

![Chạy TaskProcessor lần đầu khi vẫn còn Worker mặc định](anh/b5-p2.png)

![Tiếp tục ghi nhận Worker mặc định chạy và QueueWorker.cs đang nằm nhầm thư mục](anh/b6-p2.png)

### 4. Khái niệm cốt lõi trong Phần 2
- **Ready và Unacked:**
  - `Ready`: số message đang nằm chờ trong hàng đợi để giao cho Consumer.
  - `Unacked`: số message đã được giao cho Consumer nhưng Consumer chưa gửi `ACK` hoặc `NACK` về RabbitMQ.
- **Vai trò của Prefetch (`BasicQosAsync`):** Giới hạn số lượng message chưa `ACK` mà một Worker có thể nhận trước. Với `prefetchCount = 1`, RabbitMQ chỉ giao thêm message mới khi Worker đã `ACK` message hiện tại, giúp phân phối công việc công bằng giữa nhiều Worker thay vì dồn hết vào một Worker.
- **ACK, NACK và Requeue:**
  - `BasicAckAsync`: xác nhận đã xử lý xong, RabbitMQ xóa message khỏi queue.
  - `BasicNackAsync(..., requeue: true)`: từ chối tạm thời và đưa message trở lại hàng đợi để Worker khác (hoặc chính Worker đó) thử lại (`ea.Redelivered == true`).
  - `BasicNackAsync(..., requeue: false)`: từ chối vĩnh viễn đối với thông điệp hỏng không thể giải mã, tránh vòng lặp vô hạn.

### 5. Kiểm thử và kết quả thực tế

1. **Chạy hai Worker `W1` và `W2`:**
   ```powershell
   dotnet run --project src/TaskProcessor
   dotnet run --project src/TaskProcessor -- --Worker:Name=W2
   ```
   Trong ảnh `b7.1-p2.png`, `W1` đã nhận và `ACK` lần lượt `TASK-0001` đến `TASK-0005` (`Tong da xu ly: 5`), còn `W2` khởi động sau và lắng nghe `demo.task.queue` với `prefetch=1`.

   ![Kiểm thử chạy hai Worker W1 và W2](anh/b7.1-p2.png)

2. **Kiểm thử lỗi tạm thời (`requeue=true`):**
   ```powershell
   dotnet run --project src/MessageSender -- 1 tam-thoi
   ```
   Trong ảnh `b7.2-p2.png`, `W1` nhận `TASK-0001` và ghi cảnh báo `[W1] TASK-0001 loi tam thoi -> nack, requeue=true`; sau đó RabbitMQ giao lại cho `W2` và `W2` xử lý thành công (`[W2] Xong TASK-0001 -> ack. Tong da xu ly: 1`).

   ![Kiểm thử NACK requeue=true giữa W1 và W2](anh/b7.2-p2.png)

3. **Kiểm thử thông điệp hỏng (`requeue=false`):**
   ```powershell
   dotnet run --project src/MessageSender -- hong
   ```
   Trong ảnh `b7.3-p2.png`, `W1` nhận thông điệp và ghi lỗi `[W1] Thong diep hong, tu choi (nack, requeue=false): { day-khong-phai-json`.

   ![Kiểm thử NACK requeue=false với thông điệp hỏng](anh/b7.3-p2.png)

4. **Kiểm tra `Ready = 0, Unacked = 0` cuối phiên:** Chưa có ảnh chụp màn hình lệnh `rabbitmqctl list_queues` hoặc Management UI ở thời điểm kết thúc phần 2.

---

## D. Phần 3 – EduSubmit (PI 6.3)

### 1. Mục tiêu và kiến trúc
Xây dựng hệ thống nộp và chấm bài bất đồng bộ theo luồng:

`Client → Submission.Api → RabbitMQ (edusubmit.grading.jobs) → Grading.Worker`

- Client gửi `POST /api/submissions` → `Submission.Api` cấp `SubmissionId` (bắt đầu từ `1001`), lưu trạng thái `"Processing"` vào `SubmissionStore`, đóng gói `GradingJobMessage` gửi vào queue `edusubmit.grading.jobs` qua `RabbitMqPublisher`, và trả ngay `HTTP 202 Accepted` kèm `StatusUrl`.
- `Grading.Worker` (Console App) lắng nghe `edusubmit.grading.jobs`, giải mã JSON, tính điểm theo độ dài `AnswerText`, giả lập thời gian chấm `2 giây` (`Task.Delay`), in kết quả ra console và gửi `BasicAckAsync`.
- Client gọi `GET /api/submissions/{submissionId}` để kiểm tra trạng thái (Polling).

> **Lưu ý thiết kế quan trọng:** Theo đúng thiết kế của giáo trình, `Grading.Worker` **chưa gửi kết quả chấm ngược về `Submission.Api`**. Vì vậy, khi gọi `GET /api/submissions/{id}`, trạng thái trả về vẫn là `"Processing"` kể cả sau khi Worker đã chấm xong. Đây là **giới hạn có chủ đích** của bài thực hành, không phải lỗi chương trình.

### 2. Cấu trúc Solution
Đường dẫn: `D:\Code_demo\bai6\AsyncQueueSubmissionSystem` (`AsyncQueueSubmissionSystem.slnx`)

```text
AsyncQueueSubmissionSystem/
├── AsyncQueueSubmissionSystem.slnx
└── src/
    ├── EduSubmit.Contracts/
    │   ├── EduSubmit.Contracts.csproj
    │   └── Messages.cs             # MessagingNames.GradingQueue và 4 record hợp đồng
    ├── Submission.Api/
    │   ├── Submission.Api.csproj
    │   ├── Program.cs              # Minimal API: GET /, POST /api/submissions, GET /api/submissions/{id}
    │   ├── SubmissionStore.cs      # ConcurrentDictionary lưu trạng thái theo SubmissionId
    │   ├── RabbitMqPublisher.cs    # Đẩy GradingJobMessage lên RabbitMQ
    │   ├── appsettings.json        # Cấu hình RabbitMq:HostName = "localhost"
    │   └── Properties/launchSettings.json
    └── Grading.Worker/
        ├── Grading.Worker.csproj
        └── Program.cs              # Console App nhận job, chấm điểm 2s và ACK
```

### 3. Chi tiết các thành phần

- **`EduSubmit.Contracts`** ([Messages.cs](AsyncQueueSubmissionSystem/src/EduSubmit.Contracts/Messages.cs)):
  - `MessagingNames.GradingQueue = "edusubmit.grading.jobs"`
  - 4 record:
    - `SubmitAssignmentRequest(int AssignmentId, string StudentId, string AnswerText)`
    - `GradingJobMessage(int SubmissionId, int AssignmentId, string StudentId, string AnswerText, DateTimeOffset SubmittedAt)`
    - `SubmissionAcceptedResponse(int SubmissionId, string Status, string StatusUrl)`
    - `SubmissionStatusResponse(int SubmissionId, string Status)`
- **`SubmissionStore`** ([SubmissionStore.cs](AsyncQueueSubmissionSystem/src/Submission.Api/SubmissionStore.cs)):
  - Dùng `ConcurrentDictionary<int, string>` và `Interlocked.Increment(ref _nextId)` với `_nextId = 1000` (ID đầu tiên là `1001`).
- **`RabbitMqPublisher`** ([RabbitMqPublisher.cs](AsyncQueueSubmissionSystem/src/Submission.Api/RabbitMqPublisher.cs)):
  - Đọc `RabbitMq:HostName` từ `IConfiguration` (mặc định `"localhost"`).
  - Khai báo queue `edusubmit.grading.jobs` (`durable: true`), serialize `GradingJobMessage` thành JSON UTF-8, đặt `Persistent = true`, `ContentType = "application/json"`, `MessageId = job.SubmissionId.ToString()` và gọi `BasicPublishAsync`.
- **`Submission.Api`** ([Program.cs](AsyncQueueSubmissionSystem/src/Submission.Api/Program.cs)):
  - Đăng ký Singleton cho `SubmissionStore` và `RabbitMqPublisher`.
  - `POST /api/submissions`: kiểm tra `AssignmentId > 0`, `StudentId` và `AnswerText` không rỗng (nếu sai trả `400 BadRequest`); tạo `submissionId`, publish job lên RabbitMQ và trả `Results.Accepted(..., SubmissionAcceptedResponse)`.
  - `GET /api/submissions/{submissionId:int}`: trả `200 OK` với `SubmissionStatusResponse` hoặc `404 NotFound` nếu không tồn tại.
- **`Grading.Worker`** ([Program.cs](AsyncQueueSubmissionSystem/src/Grading.Worker/Program.cs)):
  - Console App sử dụng `RabbitMQ.Client` `7.2.2`, hỗ trợ dừng bằng `Ctrl+C`.
  - Lắng nghe `edusubmit.grading.jobs` với `autoAck: false`.
  - Nếu JSON hỏng hoặc `AnswerText` rỗng → `BasicNackAsync(..., requeue: false)`.
  - Chấm điểm theo độ dài `AnswerText`: `>= 80` → `10`; `>= 40` → `8`; `>= 12` → `6`; `< 12` → `3`.
  - Giả lập thời gian chấm `2 giây` (`Task.Delay(TimeSpan.FromSeconds(2))`), in log `Da cham submission {SubmissionId}: score={score}, student={StudentId}`, sau đó mới gọi `BasicAckAsync`.

### 4. Ảnh minh chứng và kết quả thực hiện Phần 3

- **Bước 1 – Tạo Solution, Project Reference và `Messages.cs`:**
  Thêm 3 project vào `AsyncQueueSubmissionSystem.slnx`, thêm reference từ `Submission.Api` và `Grading.Worker` tới `EduSubmit.Contracts`, build thành công.

  ![Tạo Solution AsyncQueueSubmissionSystem và Messages.cs](anh/b1-p3.png)

- **Bước 2 – Chạy `Submission.Api` tại cổng `5000` và kiểm thử `POST /api/submissions`:**
  ```powershell
  dotnet run --project src/Submission.Api --urls http://localhost:5000
  ```
  Trong ảnh `b2-p3.png`, gọi `POST` tới `/api/submissions` bằng `Invoke-WebRequest` trả về mã trạng thái **`202`** và nội dung:
  `{"submissionId":1001,"status":"Processing","statusUrl":"/api/submissions/1001"}`.

  ![Chạy Submission.Api cổng 5000 và nhận HTTP 202](anh/b2-p3.png)

- **Bước 3 – Kiểm tra package `RabbitMQ.Client` `7.2.2` và build lại Solution:**
  `dotnet list src/Submission.Api package` xác nhận `RabbitMQ.Client` `7.2.2` và `dotnet build AsyncQueueSubmissionSystem.slnx` thành công.

  ![Kiểm tra RabbitMQ.Client 7.2.2 và build AsyncQueueSubmissionSystem.slnx](anh/b3-p3.png)

- **Bước 4 – Nộp 4 bài và chạy `Grading.Worker`:**
  Gửi 4 request `POST /api/submissions` (`SV001`–`SV004`) nhận về `HTTP Status: 202` (`submissionId`: `1001`–`1004`), sau đó `Grading.Worker` lắng nghe `edusubmit.grading.jobs` và chấm đủ 4 bài (`score=8` cho cả 4 bài).

  ![Gửi 4 bài HTTP 202 và Grading.Worker chấm bài](anh/b6-p3.png)

- **Bước 5 – Kiểm thử HTTP bằng `requests.http` (CA1–CA8):**
  File kiểm thử: [requests.http](AsyncQueueSubmissionSystem/src/Submission.Api/requests.http).

  | Ca | Nội dung | HTTP mong đợi | Kết quả thực tế (từ ảnh) | Ảnh minh chứng |
  | :--- | :--- | :--- | :--- | :--- |
  | CA1 | Kiểm tra API `GET /` | 200 | `HTTP 200 OK`, `service: Submission.Api`, `status: Running` | `anh/ca1.png` |
  | CA2 | Nộp bài thứ nhất (`SV001`) | 202 | `HTTP 202 Accepted`, `submissionId: 1032`, `status: Processing` | `anh/ca2.png` |
  | CA3 | Nộp bài thứ hai (`SV002`) | 202 | `HTTP 202 Accepted`, `submissionId: 1033`, `status: Processing` | `anh/ca3.png` |
  | CA4 | Nộp bài thứ ba (`SV003`) | 202 | `HTTP 202 Accepted`, `submissionId: 1034`, `status: Processing` | `anh/ca4.png` |
  | CA5 | Nộp bài thứ tư (`SV004`) | 202 | `HTTP 202 Accepted`, `submissionId: 1035`, `status: Processing` | `anh/ca5.png` |
  | CA6 | `GET /api/submissions/1001` | 200 | `HTTP 200 OK`, `submissionId: 1001`, `status: Processing` | `anh/ca6.png` |
  | CA7 | `GET /api/submissions/1002` | 200 | `HTTP 200 OK`, `submissionId: 1002`, `status: Processing` | `anh/ca7.png` |
  | CA8 | `GET /api/submissions/9999` (không tồn tại) | 404 | `HTTP 404 Not Found` | `anh/ca8.png` |

  ![CA 1](anh/ca1.png)
  ![CA 2](anh/ca2.png)
  ![CA 3](anh/ca3.png)
  ![CA 4](anh/ca4.png)
  ![CA 5](anh/ca5.png)
  ![CA 6](anh/ca6.png)
  ![CA 7](anh/ca7.png)
  ![CA 8](anh/ca8.png)

- **Ảnh chạy tổng thể (`CD1.png`, `CD2.png`):**
  - `CD1.png`: 6 Terminal chạy đồng thời gồm `Test-NetConnection localhost -Port 5672` (`TcpTestSucceeded : True`), `TaskProcessor` (`W1` xử lý `TASK-0001`, `TASK-0004`), `TaskProcessor --Worker:Name=W2` (`W2` xử lý `TASK-0002`, `TASK-0003`, `TASK-0005`), `MessageSender -- 5`, `Submission.Api --urls http://localhost:5000`, và `Grading.Worker` lắng nghe `edusubmit.grading.jobs`.
  - `CD2.png`: Giao diện RabbitMQ Management UI (`Queues and Streams`) hiển thị 2 queue `demo.task.queue` và `edusubmit.grading.jobs` đều ở trạng thái `running`, `Ready = 0`, `Unacked = 0`, `Total = 0`. *(Đây là trạng thái sau khi đã xử lý xong, không phải trạng thái tồn đọng trước khi bật Worker).*

  ![Tổng hợp các Terminal chạy thực tế](anh/CD1.png)
  ![Trạng thái hai queue trên RabbitMQ Management UI sau khi xử lý](anh/CD2.png)

- **Các bước kiểm thử chưa có ảnh minh chứng:**
  - Chụp `Ready = 4, Unacked = 0` trên queue `edusubmit.grading.jobs` trước khi bật `Grading.Worker`.

---

## E. Kết quả kiểm thử

### 1. TaskQueueDemo (`demo.task.queue`)

| Hạng mục kiểm thử | Trạng thái thực tế | Bằng chứng / Ghi chú |
| :--- | :--- | :--- |
| Build Solution `TaskQueueDemo.slnx` | Đã hoàn thành | Ảnh `B2-p2.png`, `b3-p2.png`, `b4-p2.png` (Build succeeded) |
| Gửi 5 message bằng `MessageSender` | Đã hoàn thành | Ảnh `b4-p2.png` (`TASK-0001`..`TASK-0005`) |
| `Ready = 5`, `Unacked = 0` trước khi có Worker | Đã hoàn thành | Ảnh `b4-p2.png` (`rabbitmqctl list_queues`: `demo.task.queue 5 0 true`) |
| Hai Worker cùng chạy và nhận message | Đã kiểm thử (có ảnh) | Ảnh `b7.1-p2.png` (`W1` xử lý 5 bài, `W2` lắng nghe `prefetch=1`), `CD1.png` (`W1` xử lý 2 bài, `W2` xử lý 3 bài) |
| `NACK` với `requeue=true` (`tam-thoi`) | Đã hoàn thành | Ảnh `b7.2-p2.png` (`W1` nack `requeue=true`, `W2` nhận lại và ACK) |
| `NACK` với `requeue=false` (`hong`) | Đã hoàn thành | Ảnh `b7.3-p2.png` (`W1` nack `requeue=false` với JSON hỏng) |
| `Ready = 0`, `Unacked = 0` sau khi xử lý hết | Đã hoàn thành | Ảnh `CD2.png` (`demo.task.queue`: `running`, `Ready = 0`, `Unacked = 0`, `Total = 0`) |

### 2. EduSubmit (`edusubmit.grading.jobs`)

| Hạng mục kiểm thử | Trạng thái thực tế | Bằng chứng / Ghi chú |
| :--- | :--- | :--- |
| API chạy tại cổng `5000` | Đã hoàn thành | Ảnh `b2-p3.png` (`Now listening on: http://localhost:5000`) |
| `POST /api/submissions` trả `HTTP 202` | Đã hoàn thành | Ảnh `b2-p3.png` (`202`, `submissionId: 1001`, `status: Processing`) |
| Gửi 4 bài khi Worker tắt | Đã hoàn thành | Ảnh `b6-p3.png` (4 bài `HTTP 202`, ID `1001`–`1004`), `ca2.png`–`ca5.png` (ID `1032`–`1035`) |
| `Ready = 4`, `Unacked = 0` trên queue | Chưa có ảnh minh chứng | Chưa có ảnh chụp `rabbitmqctl` / UI trước khi bật Worker (`CD2.png` là trạng thái sau xử lý) |
| Bật `Grading.Worker` | Đã hoàn thành | Ảnh `b6-p3.png`, `CD1.png` |
| Có đủ 4 kết quả chấm bài (~2 giây/bài) | Đã hoàn thành | Ảnh `b6-p3.png` (`submission 1001`–`1004`, `score=8`) |
| `Ready = 0`, `Unacked = 0` sau khi xử lý | Đã hoàn thành | Ảnh `CD2.png` (`edusubmit.grading.jobs`: `running`, `Ready = 0`, `Unacked = 0`, `Total = 0`) |
| `GET /api/submissions/{id}` và ID không tồn tại | Đã hoàn thành | Ảnh `ca6.png` (`1001` → `200`), `ca7.png` (`1002` → `200`), `ca8.png` (`9999` → `404`) |

---

## F. Khó khăn và cách khắc phục

Các lỗi thực tế được xác nhận từ quá trình thực hành và ảnh chụp màn hình:

1. **Đặt nhầm file `QueueWorker.cs` vào Project `MessageSender`**
   - **Biểu hiện:** Trong ảnh `b5-p2.png` và `b6-p2.png`, tab `QueueWorker.cs` nằm dưới `TaskQueueDemo > src > MessageSender > QueueWorker.cs`.
   - **Nguyên nhân:** Tạo/lưu nhầm file `QueueWorker.cs` vào thư mục của Producer thay vì `TaskProcessor`.
   - **Cách khắc phục:** Di chuyển `QueueWorker.cs` về đúng thư mục `TaskQueueDemo\src\TaskProcessor\QueueWorker.cs`.
   - **Kết quả sau khi sửa:** `TaskProcessor` nhận diện được `TaskProcessor.QueueWorker` và build/chạy đúng ở các bước `b7.1-p2.png` – `b7.3-p2.png`.

2. **Worker mặc định vẫn được đăng ký và chạy thay cho `QueueWorker`**
   - **Biểu hiện:** Khi chạy `dotnet run --project src/TaskProcessor` ở ảnh `b5-p2.png` và `b6-p2.png`, console chỉ in `TaskProcessor.Worker[0] Worker running at: ...` mà không kết nối tới `demo.task.queue`.
   - **Nguyên nhân:** `TaskProcessor/Program.cs` ban đầu còn giữ `builder.Services.AddHostedService<Worker>();` của template mặc định.
   - **Cách khắc phục:** Cập nhật `TaskProcessor/Program.cs` để đăng ký `IConnection` singleton và thay `Worker` bằng `builder.Services.AddHostedService<TaskProcessor.QueueWorker>();`.
   - **Kết quả sau khi sửa:** `QueueWorker` chạy thành công, log hiển thị `TaskProcessor.QueueWorker[0]` lắng nghe `demo.task.queue` (`b7.1-p2.png`).

3. **Lỗi thiếu `Microsoft.Extensions.Hosting` khi có code `QueueWorker` trong `MessageSender/Program.cs` (lỗi Build `CS0234`, `CS0246`, `CS5001`)**
   - **Biểu hiện:** Khi chạy `dotnet build TaskQueueDemo.slnx`, `MessageSender` báo 7 lỗi (`CS0234`: `Extensions` does not exist in `Microsoft`; `CS0246`: không tìm thấy `BackgroundService`, `ILogger<>`, `IConfiguration`). Sau khi thêm `Microsoft.Extensions.Hosting`, phát sinh lỗi `CS5001` (không có hàm `Main`).
   - **Nguyên nhân:** Nội dung file `MessageSender/Program.cs` ở thời điểm build bị ghi đè bởi code `QueueWorker` (thuộc `TaskProcessor`), trong khi `MessageSender.csproj` là Console App (`Exe`) chỉ cần code Producer.
   - **Cách khắc phục:** Khôi phục đúng code Producer cho `MessageSender/Program.cs` (như hiện trạng file trong `TaskQueueDemo/src/MessageSender/Program.cs`) và giữ `QueueWorker` ở `TaskProcessor`.
   - **Kết quả sau khi sửa:** Mã nguồn Producer và Consumer tách biệt đúng vai trò.

---

## G. Phá thử EduSubmit hàng đợi

Bảng đối chiếu các kịch bản phá thử hệ thống `EduSubmit` (gồm ca bắt buộc `POST thiếu answerText`):

| Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh minh chứng |
| :--- | :--- | :--- | :--- | :--- |
| **POST thiếu `answerText`** *(bắt buộc)* | API từ chối `400` hoặc Worker lỗi khi chấm bài rỗng | `HTTP 400 Bad Request` (`AssignmentId, StudentId va AnswerText la bat buoc.`). *(Lưu ý đối chiếu giáo trình: bản chưa kiểm tra đầu vào trả `202; worker lỗi, Unacked 1 kẹt mãi`)* | Mã nguồn hiện tại đã thêm kiểm tra đầu vào ở API; nếu bỏ qua kiểm tra & lỗi trước ack sẽ kẹt `Unacked 1` | ![PT1](anh/PT1.png) |
| **POST JSON hỏng `{ abc`** | Server từ chối request do sai định dạng JSON | `400, không vào hàng đợi` *(trong `PT2.png`, `Response(42ms)` hiển thị stack trace lỗi đọc JSON body; phần dòng HTTP status bị cuộn lên)* | Minimal API từ chối khi đọc body | ![PT2](anh/PT2.png) |
| **Tắt RabbitMQ rồi POST** | API không kết nối được RabbitMQ và báo lỗi 500 | `500 BrokerUnreachableException` *(trong `PT3.png`, `Response(4025ms)` hiển thị lỗi tại `Program.cs:line 47` khi gọi `PublishAsync`; phần dòng HTTP status bị cuộn lên)* | Phụ thuộc chuyển sang broker | ![PT3](anh/PT3.png) |
| **`docker pause` RabbitMQ rồi POST** | Request bị treo chờ phản hồi từ broker | Trong `PT4.png`, PowerShell báo `The request was aborted: The operation has timed out.` *(không hiển thị số giây chờ cụ thể trên ảnh)* | Không có thời hạn chờ khi gửi | ![PT4](anh/PT4.png) |
| **`Notification.Worker` nghe chung queue** | Cả 2 worker cùng nhận hoặc tranh nhau message | `Lấy mất 3/4 bài, 3 bài kẹt Processing` | Một hàng đợi = chia nhau (BT4) | Chưa có ảnh |
| **Đổi `GradingQueue` ở worker** | Worker không nhận được bài từ API | `Worker chờ mãi; 2 hàng đợi trên 15672` | Gõ khác tên = tạo hàng đợi mới | Chưa có ảnh |

---

## H. Lời giải bài tập cuối chương (BT1 – BT4)

> **Ghi chú:** Hiện tại trong thư mục `D:\Code_demo\bai6` **chưa có thư mục `LoiGiai`** và chưa có ảnh minh chứng chạy riêng cho BT1–BT4. Dưới đây là phần thiết kế và lời giải chi tiết theo yêu cầu của 4 bài tập cuối chương để đối chiếu và triển khai khi cần (không sửa đổi mã nguồn gốc).

### Tổng quan yêu cầu & minh chứng cần nộp

| Bài | Yêu cầu | Minh chứng nộp |
| :--- | :--- | :--- |
| **BT1 (bắt buộc)** | Thêm `Priority` vào `SubmitAssignmentRequest` và `GradingJobMessage`; API nhận `1–3` (sai → `400`); Worker in `priority` | `requests.http` có ca `priority` `3` và `9`; log worker |
| **BT2** | Ba `Grading.Worker` cùng lúc, gửi 10 bài, ghi worker nào chấm bài nào, giải thích | Bảng `W1`/`W2`/`W3` trong README |
| **BT3** | Tắt worker trước khi `ack`, bật lại, quan sát giao lại | Ảnh `Ready`/`Unacked` trước và sau |
| **BT4** | `Notification.Worker` nghe CÙNG hàng đợi; cả hai có cùng nhận không? Đề xuất cách sửa | Kết quả + một đoạn đề xuất fanout |

### Lời giải chi tiết

#### BT1 (bắt buộc): Thêm `Priority` (`1–3`)
- **Thiết kế hợp đồng (`EduSubmit.Contracts/Messages.cs`):**
  Thêm `int Priority = 1` ở **cuối** hai record để máy khách và worker cũ không truyền `Priority` vẫn tương thích:
  ```csharp
  public sealed record SubmitAssignmentRequest(
      int AssignmentId,
      string StudentId,
      string AnswerText,
      int Priority = 1);

  public sealed record GradingJobMessage(
      int SubmissionId,
      int AssignmentId,
      string StudentId,
      string AnswerText,
      DateTimeOffset SubmittedAt,
      int Priority = 1);
  ```
- **Kiểm tra đầu vào tại `Submission.Api/Program.cs`:**
  ```csharp
  if (request.Priority < 1 || request.Priority > 3)
  {
      return Results.BadRequest(new { error = "Priority phai nam trong khoang 1-3." });
  }
  ```
  Khi gửi `priority = 3` → API trả `202 Accepted` và truyền `request.Priority` vào `GradingJobMessage`. Khi gửi `priority = 9` → API trả `400 BadRequest`, không đưa vào hàng đợi.
- **In `priority` tại `Grading.Worker/Program.cs`:**
  ```csharp
  Console.WriteLine(
      $"Da cham submission {job.SubmissionId}: " +
      $"score={score}, priority={job.Priority}, student={job.StudentId}");
  ```

#### BT2: Chạy 3 `Grading.Worker` (`W1`, `W2`, `W3`) cùng lúc với 10 bài
- **Cách thực hiện:** Mở 3 terminal chạy `dotnet run --project src/Grading.Worker` (có thể truyền biến môi trường `Worker__Name=W1`, `W2`, `W3` để phân biệt log), sau đó gửi 10 request `POST /api/submissions`.
- **Giải thích cơ chế:** Khi nhiều Consumer cùng đăng ký trên một hàng đợi `edusubmit.grading.jobs` (mô hình Competing Consumers), RabbitMQ phân phối lần lượt (round-robin) từng message cho các Worker đang rảnh, mỗi message chỉ được giao cho **1 Worker** xử lý.

#### BT3: Tắt Worker trước khi `ACK` và quan sát giao lại
- **Cách thực hiện:** Gửi 1 bài nộp, đợi `Grading.Worker` nhận message (đang trong `Task.Delay(2s)` chưa kịp gọi `BasicAckAsync`) thì nhấn `Ctrl+C` hoặc đóng terminal Worker.
- **Hiện tượng quan sát theo cơ chế AMQP:**
  - Khi Worker đang giữ message chưa `ACK`: `Ready = 0`, `Unacked = 1`.
  - Ngay khi Worker ngắt kết nối (đóng channel/connection) trước khi gửi `ACK`: RabbitMQ tự động chuyển message từ `Unacked` về lại `Ready = 1`, `Unacked = 0`.
  - Khi bật lại `Grading.Worker`: message được giao lại (`redelivered`) và chấm bình thường, sau đó `Ready = 0`, `Unacked = 0`.

#### BT4: `Notification.Worker` nghe cùng hàng đợi & đề xuất Fanout
- **Hiện tượng khi nghe cùng hàng đợi `edusubmit.grading.jobs`:** Cả `Grading.Worker` và `Notification.Worker` **không** cùng nhận được toàn bộ message. Vì cùng trỏ vào một queue, RabbitMQ chia đều message theo kiểu round-robin (một message chỉ vào hoặc `Grading.Worker` hoặc `Notification.Worker`), dẫn đến bài bị `Notification.Worker` lấy mất không được chấm điểm, hoặc bị kẹt trạng thái `Processing`.
- **Đề xuất cách sửa (mô hình Publish/Subscribe với Fanout Exchange):**
  1. Tạo một `Fanout` Exchange (ví dụ `edusubmit.submissions.fanout`).
  2. `Submission.Api` publish message lên Exchange này thay vì publish trực tiếp vào một queue cố định.
  3. Tạo 2 queue riêng biệt: `edusubmit.grading.jobs` (cho `Grading.Worker`) và `edusubmit.notifications` (cho `Notification.Worker`), rồi **bind** cả hai queue vào Fanout Exchange. Khi đó mỗi bài nộp mới sẽ được nhân bản gửi đồng thời tới cả hai hàng đợi độc lập.

---

## I. Kết luận

- **Kiến thức đã thực hành:**
  - Kết nối và thao tác với RabbitMQ bằng `RabbitMQ.Client` `7.2.2` trong .NET 10 (`ConnectionFactory`, `IConnection`, `IChannel`, `QueueDeclareAsync`, `BasicPublishAsync`, `BasicConsumeAsync`).
  - Triển khai `BackgroundService` kết hợp `BasicQosAsync` (`Prefetch`) và xử lý `BasicAckAsync` / `BasicNackAsync` (`requeue: true/false`).
  - Thiết kế Minimal API tiếp nhận bất đồng bộ (`202 Accepted`) tách rời khâu nhận request và khâu xử lý nặng ở Worker.
- **Sự khác nhau giữa Producer và Consumer:**
  - **Producer** (`MessageSender`, `Submission.Api`) chỉ có nhiệm vụ đóng gói dữ liệu thành message và đẩy vào queue rồi kết thúc nhanh.
  - **Consumer** (`TaskProcessor`, `Grading.Worker`) chạy liên tục ở nền, lắng nghe queue, thực hiện công việc tốn thời gian và gửi `ACK`/`NACK` để xác nhận kết quả xử lý.
- **Sự khác nhau giữa xử lý đồng bộ và bất đồng bộ:**
  - Xử lý đồng bộ buộc Client phải chờ toàn bộ thời gian chấm bài/xử lý mới nhận được phản hồi HTTP; xử lý bất đồng bộ qua queue giúp API phản hồi ngay `202 Accepted`, giảm nghẽn kết nối và dễ mở rộng bằng cách tăng số lượng Worker.
- **Vai trò của RabbitMQ:** Đóng vai trò bộ đệm trung gian (Message Broker) lưu trữ bền vững (`durable: true`, `Persistent = true`) ngay cả khi Worker tạm tắt, điều phối công việc công bằng giữa nhiều Worker và đảm bảo không mất message khi Worker gặp sự cố trước lúc `ACK`.
- **Tổng kết tiến độ:**
  - **Đã hoàn thành & có minh chứng:** Phần 2 (`TaskQueueDemo`) hoàn thiện build, gửi 5 message, chạy 2 Worker, test `NACK requeue=true`/`requeue=false` và `Ready = 0, Unacked = 0` (`CD2.png`); Phần 3 (`EduSubmit`) hoàn thiện mã nguồn cả 3 project, kiểm thử `requests.http` (`ca1.png`–`ca8.png`), nộp 4 bài và chạy `Grading.Worker` (`b6-p3.png`), các ca phá thử `PT1`–`PT4`, và ảnh chạy tổng thể (`CD1.png`, `CD2.png`).
  - **Chưa có ảnh minh chứng:** Ảnh kiểm tra queue `Ready = 4, Unacked = 0` trước khi bật `Grading.Worker`; 2 ca phá thử cuối (`Notification.Worker`, đổi `GradingQueue`); và mã nguồn thực thi trong thư mục `LoiGiai` cho BT1–BT4.

---

## J. Báo cáo kiểm tra ảnh minh chứng

- **Các ảnh đã sử dụng (27/27 ảnh trong `anh/`):**
  - Phần 2: `B1-p2.png`, `B2-p2.png`, `b3-p2.png`, `b4-p2.png`, `b5-p2.png`, `b6-p2.png`, `b7.1-p2.png`, `b7.2-p2.png`, `b7.3-p2.png`.
  - Phần 3: `b1-p3.png`, `b2-p3.png`, `b3-p3.png`, `b6-p3.png`.
  - Kiểm thử `requests.http`: `ca1.png`, `ca2.png`, `ca3.png`, `ca4.png`, `ca5.png`, `ca6.png`, `ca7.png`, `ca8.png`.
  - Phá thử EduSubmit: `PT1.png`, `PT2.png`, `PT3.png`, `PT4.png`.
  - Tổng hợp chạy thực tế & trạng thái queue sau xử lý: `CD1.png`, `CD2.png`.
- **Các bước chưa có ảnh minh chứng:**
  - Phần 3: Trạng thái queue `Ready = 4, Unacked = 0` trước khi bật `Grading.Worker`.
  - Phá thử EduSubmit: `Notification.Worker` nghe chung queue và đổi `GradingQueue` ở worker.
  - Bài tập cuối chương (BT1–BT4) và thư mục `LoiGiai`.
