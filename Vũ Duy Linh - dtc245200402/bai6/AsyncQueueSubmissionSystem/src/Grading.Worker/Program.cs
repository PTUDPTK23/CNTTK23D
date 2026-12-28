using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// Đọc RabbitMQ HostName từ biến môi trường.
var rabbitMqHostName =
    Environment.GetEnvironmentVariable("RabbitMq__HostName")
    ?? "localhost";

// Cho phép dừng chương trình bằng Ctrl+C.
using var shutdown = new CancellationTokenSource();

Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    shutdown.Cancel();
};

var cancellationToken = shutdown.Token;

// Tạo ConnectionFactory.
var factory = new ConnectionFactory
{
    HostName = rabbitMqHostName
};

// Tạo Connection.
await using var connection =
    await factory.CreateConnectionAsync();

// Tạo Channel.
await using var channel =
    await connection.CreateChannelAsync();

// Khai báo queue.
await channel.QueueDeclareAsync(
    queue: MessagingNames.GradingQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

// Tạo Consumer.
var consumer = new AsyncEventingBasicConsumer(channel);

// Đăng ký sự kiện nhận message.
consumer.ReceivedAsync += async (_, ea) =>
{
    GradingJobMessage? job;

    // Đọc và giải mã message.
    try
    {
        var json = Encoding.UTF8.GetString(ea.Body.Span);

        job = JsonSerializer.Deserialize<GradingJobMessage>(json);
    }
    catch (JsonException)
    {
        Console.WriteLine("Thong diep JSON hong, tu choi.");

        await channel.BasicNackAsync(
            ea.DeliveryTag,
            multiple: false,
            requeue: false);

        return;
    }

    // Kiểm tra dữ liệu message.
    if (job is null ||
        string.IsNullOrWhiteSpace(job.AnswerText))
    {
        Console.WriteLine("GradingJobMessage khong hop le.");

        await channel.BasicNackAsync(
            ea.DeliveryTag,
            multiple: false,
            requeue: false);

        return;
    }

    // Chấm điểm dựa trên độ dài câu trả lời.
    var score = Grade(job.AnswerText);

    // Giả lập thời gian chấm bài 2 giây.
    try
    {
        await Task.Delay(
            TimeSpan.FromSeconds(2),
            cancellationToken);
    }
    catch (OperationCanceledException)
        when (cancellationToken.IsCancellationRequested)
    {
        return;
    }

    // In kết quả.
    Console.WriteLine(
        $"Da cham submission {job.SubmissionId}: " +
        $"score={score}, student={job.StudentId}");

    // Chấm xong mới ACK.
    await channel.BasicAckAsync(
        ea.DeliveryTag,
        multiple: false);
};

// Bắt đầu nhận công việc.
var consumerTag = await channel.BasicConsumeAsync(
    queue: MessagingNames.GradingQueue,
    autoAck: false,
    consumer: consumer);

Console.WriteLine(
    $"Grading.Worker dang lang nghe hang doi {MessagingNames.GradingQueue}.");

Console.WriteLine("Nhan Ctrl+C de dung worker.");

try
{
    await Task.Delay(
        Timeout.InfiniteTimeSpan,
        cancellationToken);
}
catch (OperationCanceledException)
    when (cancellationToken.IsCancellationRequested)
{
    // Dừng chương trình.
}

await channel.BasicCancelAsync(consumerTag);

Console.WriteLine("Grading.Worker da dung.");

// Hàm chấm điểm.
static int Grade(string answerText)
{
    var length = answerText.Length;

    if (length >= 80)
        return 10;

    if (length >= 40)
        return 8;

    if (length >= 12)
        return 6;

    return 3;
}