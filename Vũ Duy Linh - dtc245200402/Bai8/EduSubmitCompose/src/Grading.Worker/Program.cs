using System.Globalization;
using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// ======================================
// KẾT NỐI RABBITMQ
// ======================================

var rabbitMqHostName =
    Environment.GetEnvironmentVariable("RabbitMq__HostName")
    ?? "localhost";

var factory = new ConnectionFactory
{
    HostName = rabbitMqHostName,
    ClientProvidedName =
        $"Grading.Worker-{StudentInfo.Mssv}"
};

await using var connection =
    await factory.CreateConnectionAsync();

await using var channel =
    await connection.CreateChannelAsync();

// ======================================
// KHAI BÁO HÀNG ĐỢI CÔNG VIỆC
// ======================================

await channel.QueueDeclareAsync(
    queue: MessagingNames.GradingQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

// ======================================
// KHAI BÁO EXCHANGE SỰ KIỆN
// ======================================

await channel.ExchangeDeclareAsync(
    exchange: MessagingNames.SubmissionEventsExchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false);

// ======================================
// TẠO CONSUMER NHẬN JOB
// ======================================

var consumer = new AsyncEventingBasicConsumer(channel);

consumer.ReceivedAsync += async (_, eventArgs) =>
{
    var json = Encoding.UTF8.GetString(
        eventArgs.Body.Span);

    var job = JsonSerializer.Deserialize<GradingJobMessage>(json);

    if (job is null)
    {
        await channel.BasicNackAsync(
            eventArgs.DeliveryTag,
            multiple: false,
            requeue: false);

        return;
    }

    // Chấm bài
    var score = Grade(job.AnswerText);

    // Giả lập thời gian chấm bài 2 giây
    await Task.Delay(TimeSpan.FromSeconds(2));

    // Tạo sự kiện chấm xong
    var gradedEvent = new SubmissionGradedEvent(
        job.SubmissionId,
        job.AssignmentId,
        job.StudentId,
        score,
        "Graded",
        DateTimeOffset.UtcNow);

    // Phát sự kiện trước, ACK job sau
    await PublishGradedEventAsync(channel, gradedEvent);

    Console.WriteLine(
        $"{StudentInfo.Tag} [{DateTime.Now:HH:mm:ss}] " +
        $"Da cham submission {job.SubmissionId}: " +
        $"score={score}. Da phat event submission.graded.");

    // Xác nhận xử lý job thành công
    await channel.BasicAckAsync(
        eventArgs.DeliveryTag,
        multiple: false);
};

// ======================================
// BẮT ĐẦU LẮNG NGHE
// ======================================

await channel.BasicConsumeAsync(
    queue: MessagingNames.GradingQueue,
    autoAck: false,
    consumer: consumer);

Console.WriteLine(
    $"{StudentInfo.Tag} Grading.Worker dang nghe job va se phat event submission.graded.");

Console.WriteLine(
    $"{StudentInfo.Tag} Nhan Ctrl+C de dung worker.");

await Task.Delay(Timeout.InfiniteTimeSpan);

// ======================================
// HÀM PHÁT SỰ KIỆN
// ======================================

static async Task PublishGradedEventAsync(
    IChannel channel,
    SubmissionGradedEvent gradedEvent)
{
    var body = Encoding.UTF8.GetBytes(
        JsonSerializer.Serialize(gradedEvent));

    var properties = new BasicProperties
    {
        ContentType = "application/json",

        MessageId = gradedEvent.SubmissionId.ToString(
            CultureInfo.InvariantCulture),

        Type = nameof(SubmissionGradedEvent),

        Persistent = true
    };

    await channel.BasicPublishAsync(
        exchange: MessagingNames.SubmissionEventsExchange,
        routingKey: MessagingNames.SubmissionGradedRoutingKey,
        mandatory: false,
        basicProperties: properties,
        body: body);
}

// ======================================
// HÀM CHẤM ĐIỂM
// ======================================

static int Grade(string answerText)
{
    var normalized = answerText.Trim();

    return normalized.Length switch
    {
        >= 80 => 10,
        >= 40 => 8,
        >= 12 => 6,
        _ => 3
    };
}
