#:package RabbitMQ.Client@7.2.2
using System.Text;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

// Chỉ dùng queue riêng ngẫu nhiên để các phép thử không đụng tới bài đang chấm.
bool check = args.Length == 1;
if (args.Length > 1 || (check && !Guid.TryParseExact(args[0], "N", out _)))
{
    Console.Error.WriteLine("Chay khong doi so. Sau khi khoi dong lai broker, truyen ma lan thu.");
    return 2;
}
var run = check ? args[0] : Guid.NewGuid().ToString("N");
var queue = "demo.lab." + run;
Console.WriteLine($"Queue: {queue}");
await using var conn = await new ConnectionFactory { HostName = "localhost" }.CreateConnectionAsync();
await using var ch = await conn.CreateChannelAsync(new CreateChannelOptions(true, true));
if (check)
{
    var ready = await ch.MessageCountAsync(queue);
    Console.WriteLine($"Sau khoi dong lai: Ready={ready}");
    var result = await ch.BasicGetAsync(queue, autoAck: false);
    if (result == null) return 1;
    var value = Encoding.UTF8.GetString(result.Body.Span);
    Console.WriteLine($"Nhan: {value}");
    if (ready != 1 || value != "persistent") return 1;
    await ch.BasicAckAsync(result.DeliveryTag, false);
    await ch.QueueDeleteAsync(queue, ifUnused: true, ifEmpty: true);
    Console.WriteLine("Da ack va xoa queue thu rong.");
    return 0;
}

await ch.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false);
async Task Send(string text, bool persistent = true) =>
    await ch.BasicPublishAsync("", queue, true, new BasicProperties { Persistent = persistent },
        Encoding.UTF8.GetBytes(text));
foreach (var text in new[] { "A", "B", "C" }) await Send(text);
Console.WriteLine($"Da gui A, B, C. Ready={await ch.MessageCountAsync(queue)}");
foreach (bool auto in new[] { true, false })
{
    await using var worker = await conn.CreateChannelAsync();
    var item = await worker.BasicGetAsync(queue, autoAck: auto);
    if (item == null) return 1;
    Console.WriteLine($"Get {Encoding.UTF8.GetString(item.Body.Span)}, autoAck={auto}, Ready={await ch.MessageCountAsync(queue)}");
    // Đóng kênh của bên nhận trước khi hoàn thành công việc.
    await worker.CloseAsync();
    Console.WriteLine($"Dong kenh khong goi ack. Ready={await ch.MessageCountAsync(queue)}");
}
var typo = queue + ".sai";
await ch.QueueDeclareAsync(typo, durable: false, exclusive: true, autoDelete: false);
Console.WriteLine($"Dung ten: Ready={await ch.MessageCountAsync(queue)}");
Console.WriteLine($"Sai ten (.sai): Ready={await ch.MessageCountAsync(typo)}");
await using (var conflict = await conn.CreateChannelAsync())
{
    try { await conflict.QueueDeclareAsync(queue, false, false, false); }
    catch (OperationInterruptedException ex) when (ex.ShutdownReason?.ReplyCode == 406)
    {
        Console.WriteLine("Doi durable: " + ex.ShutdownReason.ReplyCode + " " + ex.ShutdownReason.ReplyText);
    }
}
while (await ch.BasicGetAsync(queue, autoAck: false) is { } item)
{
    Console.WriteLine($"Nhan {Encoding.UTF8.GetString(item.Body.Span)}: Redelivered={item.Redelivered}");
    await ch.BasicAckAsync(item.DeliveryTag, false);
}
await Send("persistent");
await Send("transient", false);
Console.WriteLine($"Gui persistent va transient. Ready={await ch.MessageCountAsync(queue)}");
Console.WriteLine($"Ma lan thu: {run}");
return 0;
