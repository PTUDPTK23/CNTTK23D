# BÃ i 6 â€“ Pháº§n 2: RabbitMQ vÃ  Worker Service (.NET 8)

Project nÃ y lÃ m theo má»¥c **PHáº¦N 2 Â· PI 6.2** trong bÃ i giáº£ng: `MessageSender` gá»­i JSON vÃ o queue bá»n; `TaskProcessor` lÃ  Worker Service nháº­n viá»‡c, xá»­ lÃ½, rá»“i ACK/NACK. Broker cháº¡y trá»±c tiáº¿p trÃªn Windows, khÃ´ng cáº§n Docker Desktop.

## 1. CÃ i RabbitMQ trÃªn Windows, khÃ´ng dÃ¹ng Docker

RabbitMQ lÃ  chÆ°Æ¡ng trÃ¬nh broker riÃªng; cÃ i .NET 8 thÃ´i chÆ°a Ä‘á»§ Ä‘á»ƒ cháº¡y queue. TrÃªn Windows RabbitMQ cáº§n Erlang/OTP 64-bit tÆ°Æ¡ng thÃ­ch. CÃ¡ch gá»n nháº¥t lÃ  cÃ i Chocolatey náº¿u mÃ¡y Ä‘Ã£ cÃ³, sau Ä‘Ã³ má»Ÿ PowerShell **Run as Administrator**:

```powershell
choco install rabbitmq -y
```

GÃ³i Chocolatey cÃ i cÃ¡c dependency cáº§n thiáº¿t. Náº¿u khÃ´ng cÃ³ quyá»n dÃ¹ng Chocolatey, cÃ i Erlang/OTP 64-bit vÃ  RabbitMQ Windows Installer theo hÆ°á»›ng dáº«n chÃ­nh thá»©c: [Installing RabbitMQ on Windows](https://www.rabbitmq.com/docs/install-windows). Chá»n phiÃªn báº£n Erlang náº±m trong [báº£ng tÆ°Æ¡ng thÃ­ch Erlang/RabbitMQ](https://www.rabbitmq.com/docs/which-erlang); khÃ´ng cÃ i nhiá»u phiÃªn báº£n Erlang cÃ¹ng lÃºc.

Sau khi cÃ i, má»Ÿ PowerShell má»›i (quyá»n Administrator) vÃ  báº­t giao diá»‡n quáº£n trá»‹:

```powershell
rabbitmq-plugins.bat enable rabbitmq_management
```

Dá»‹ch vá»¥ RabbitMQ thÆ°á»ng tá»± khá»Ÿi Ä‘á»™ng sau cÃ i Ä‘áº·t. Náº¿u chÆ°a cháº¡y, má»Ÿ **Services** â†’ tÃ¬m **RabbitMQ** â†’ Start. Kiá»ƒm tra:

```powershell
rabbitmq-diagnostics.bat ping
```

Má»Ÿ `http://localhost:15672`, Ä‘Äƒng nháº­p `guest` / `guest`. Cá»•ng á»©ng dá»¥ng AMQP lÃ  `5672`; trang quáº£n trá»‹ lÃ  `15672`. TÃ i khoáº£n `guest` chá»‰ dÃ¹ng káº¿t ná»‘i local máº·c Ä‘á»‹nh. KhÃ´ng má»Ÿ cá»•ng nÃ y ra Internet.

Náº¿u mÃ¡y khÃ´ng Ä‘Æ°á»£c phÃ©p cÃ i broker, váº«n cháº¡y Ä‘Æ°á»£c hai chÆ°Æ¡ng trÃ¬nh báº±ng cÃ¡ch trá» `RabbitMQ__HostName`, `RabbitMQ__UserName`, `RabbitMQ__Password` tá»›i má»™t RabbitMQ broker mÃ  báº¡n Ä‘Æ°á»£c cáº¥p quyá»n truy cáº­p. Broker cáº§n cho phÃ©p user Ä‘Ã³ truy cáº­p vhost `/`.

## 2. YÃªu cáº§u vÃ  build

- .NET SDK 8.x (project target `net8.0`).
- RabbitMQ Ä‘ang cháº¡y á»Ÿ `localhost:5672` hoáº·c cáº¥u hÃ¬nh host khÃ¡c.
- Káº¿t ná»‘i NuGet láº§n Ä‘áº§u Ä‘á»ƒ táº£i `RabbitMQ.Client` 7.2.2. MÃ¡y Ä‘Ã£ cÃ³ package trong cache cÃ³ thá»ƒ restore offline.

Má»Ÿ PowerShell táº¡i thÆ° má»¥c chá»©a `TaskQueueDemo.sln`:

```powershell
dotnet --list-sdks
dotnet restore
dotnet build
```

## 3. Cháº¡y demo tá»«ng bÆ°á»›c

Má»Ÿ ba cá»­a sá»• PowerShell táº¡i thÆ° má»¥c project.

### Cá»­a sá»• 1: kiá»ƒm tra broker

```powershell
rabbitmq-diagnostics.bat ping
```

Má»Ÿ trang `http://localhost:15672` â†’ **Queues and Streams**. Queue sáº½ Ä‘Æ°á»£c táº¡o tá»± Ä‘á»™ng bá»Ÿi sender hoáº·c worker vá»›i tÃªn `demo.task.queue`.

### Cá»­a sá»• 2: gá»­i 5 viá»‡c khi chÆ°a cháº¡y worker

```powershell
dotnet run --project src/MessageSender -- 5
```

Sender in mÃ£ viá»‡c vÃ  thoÃ¡t ngay. Trong trang quáº£n trá»‹, queue `demo.task.queue` cÃ³ `Ready = 5`, `Unacked = 0`. ThÃ´ng Ä‘iá»‡p Ä‘Æ°á»£c gá»­i qua default exchange (`exchange = ""`) vá»›i routing key lÃ  tÃªn queue; ná»™i dung lÃ  JSON UTF-8, `ContentType=application/json`, `MessageId` vÃ  `Persistent=true`.

### Cá»­a sá»• 3: cháº¡y Worker Service

```powershell
dotnet run --project src/TaskProcessor
```

Worker nháº­n tá»«ng message, giáº£ láº­p cháº¥m 2 giÃ¢y, rá»“i log `Xong ... -> ack`. Queue trá»Ÿ vá» `Ready = 0`, `Unacked = 0`. Worker khÃ´ng má»Ÿ HTTP port; Host quáº£n lÃ½ vÃ²ng Ä‘á»i vÃ  dá»«ng gá»n báº±ng `Ctrl+C`.

## 4. Thá»­ cÃ¡c tÃ¬nh huá»‘ng trong bÃ i giáº£ng

### Cháº¡y hai worker vÃ  xem competing consumers

Má»Ÿ thÃªm cá»­a sá»•, Ä‘áº·t tÃªn khÃ¡c cho tá»«ng tiáº¿n trÃ¬nh:

```powershell
dotnet run --project src/TaskProcessor -- --Worker:Name=W1
dotnet run --project src/TaskProcessor -- --Worker:Name=W2
```

Tá»« cá»­a sá»• sender gá»­i 5 viá»‡c. Hai worker sáº½ chia nhau xá»­ lÃ½; má»™t message chá»‰ Ä‘Æ°á»£c giao cho má»™t worker táº¡i má»™t thá»i Ä‘iá»ƒm. Chia Ä‘á»u cá»¥ thá»ƒ tÃ¹y thá»i Ä‘iá»ƒm vÃ  tá»‘c Ä‘á»™ xá»­ lÃ½.

### Æ¯u tiÃªn 1â€“3

```powershell
dotnet run --project src/MessageSender -- 3 "bai uu tien" 3
```

Worker in má»©c Æ°u tiÃªn. Priority `3` Ä‘Æ°á»£c demo xá»­ lÃ½ trong 1 giÃ¢y; má»©c `1` vÃ  `2` xá»­ lÃ½ theo `Worker:DelaySeconds` (máº·c Ä‘á»‹nh 2 giÃ¢y). ÄÃ¢y lÃ  trÆ°á»ng dá»¯ liá»‡u cá»§a bÃ i thá»±c hÃ nh, **chÆ°a cáº¥u hÃ¬nh RabbitMQ priority queue** nÃªn khÃ´ng thay Ä‘á»•i thá»© tá»± Æ°u tiÃªn trong broker.

### NACK lá»—i táº¡m thá»i vÃ  giao láº¡i

```powershell
dotnet run --project src/MessageSender -- 1 tam-thoi
```

Worker Ä‘áº§u tiÃªn NACK vá»›i `requeue=true`; khi message Ä‘Æ°á»£c giao láº¡i (`Redelivered=true`), worker xá»­ lÃ½ vÃ  ACK. Trong á»©ng dá»¥ng tháº­t cáº§n giá»›i háº¡n sá»‘ láº§n thá»­ vÃ  dead-letter queue Ä‘á»ƒ trÃ¡nh vÃ²ng láº·p vÃ´ háº¡n.

### Gá»­i JSON lá»—i

```powershell
dotnet run --project src/MessageSender -- hong
```

Worker khÃ´ng deserialize Ä‘Æ°á»£c sáº½ NACK `requeue=false`, nÃªn message bá»‹ loáº¡i khá»i queue (báº£n production nÃªn Ä‘á»‹nh tuyáº¿n sang dead-letter queue Ä‘á»ƒ Ä‘iá»u tra).

### Thá»­ Ä‘á»™ bá»n vÃ  giao láº¡i khi worker dá»«ng

1. Dá»«ng háº¿t worker báº±ng `Ctrl+C`.
2. Sender gá»­i vÃ i viá»‡c vÃ  kiá»ƒm tra `Ready` tÄƒng.
3. Cháº¡y worker trá»Ÿ láº¡i; cÃ¡c viá»‡c Ä‘Æ°á»£c xá»­ lÃ½ tiáº¿p.
4. Gá»­i thÃªm má»™t viá»‡c, khi worker Ä‘ang bÃ¡o `dang xu ly`, táº¯t cÆ°á»¡ng bá»©c tiáº¿n trÃ¬nh. `Unacked` chuyá»ƒn vá» `Ready`; worker báº­t láº¡i sáº½ nháº­n viá»‡c vá»›i cá» giao láº¡i.

## 5. Cáº¥u hÃ¬nh

Máº·c Ä‘á»‹nh trong `src/TaskProcessor/appsettings.json`:

```json
{
  "RabbitMQ": { "HostName": "localhost", "UserName": "guest", "Password": "guest" },
  "Worker": { "Name": "W1", "DelaySeconds": 2, "PrefetchCount": 1 }
}
```

PowerShell chá»‰ Ã¡p dá»¥ng biáº¿n cho cá»­a sá»• hiá»‡n táº¡i:

```powershell
$env:RabbitMQ__HostName = "localhost"
$env:RabbitMQ__UserName = "guest"
$env:RabbitMQ__Password = "guest"
$env:Worker__Name = "W2"
dotnet run --project src/TaskProcessor
```

`PrefetchCount=1` giá»›i háº¡n má»—i worker chá»‰ cáº§m má»™t message chÆ°a ACK. Connection Ä‘Æ°á»£c Ä‘Äƒng kÃ½ singleton, báº­t automatic recovery; má»—i worker táº¡o channel riÃªng. Sender giá»¯ má»™t connection/channel trong suá»‘t láº§n cháº¡y.

## 6. Luá»“ng vÃ  Ã½ nghÄ©a ACK

```text
MessageSender â”€â”€ JSON persistent â”€â”€> RabbitMQ: demo.task.queue
                                           â”‚ giao má»™t viá»‡c
                                           â–¼
                                  TaskProcessor (consumer)
                                    â”œâ”€ xá»­ lÃ½ xong â†’ ACK, broker xÃ³a
                                    â”œâ”€ lá»—i táº¡m â†’ NACK, requeue=true
                                    â””â”€ message há»ng â†’ NACK, requeue=false
```

Queue khai bÃ¡o `durable=true` á»Ÿ cáº£ sender vÃ  worker. Message Ä‘áº·t `Persistent=true`. Consumer dÃ¹ng `autoAck=false`; vÃ¬ váº­y náº¿u worker cháº¿t trÆ°á»›c ACK, broker cÃ³ thá»ƒ giao láº¡i. ÄÃ¢y lÃ  Ä‘áº£m báº£o **at-least-once**: khÃ´ng máº¥t viá»‡c trong tÃ¬nh huá»‘ng Ä‘Ã³ nhÆ°ng á»©ng dá»¥ng thá»±c táº¿ cáº§n xá»­ lÃ½ idempotent Ä‘á»ƒ chá»‘ng cháº¡y trÃ¹ng.

## Cáº¥u trÃºc

- `src/Messaging.Contracts`: tÃªn queue vÃ  record `TaskMessage` dÃ¹ng chung.
- `src/MessageSender`: producer console, publish JSON.
- `src/TaskProcessor`: .NET 8 Worker Service, consumer ACK/NACK vÃ  prefetch.

