using System.Text;
using System.Text.Json;
using EduSubmit.Contracts;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient("notify", c => c.BaseAddress = new Uri("http://localhost:5300"));

var app = builder.Build();

app.MapPost("/submissions", async (SubmissionRequest req, IHttpClientFactory httpFactory) =>
{
    var factory = new ConnectionFactory
    {
        HostName = "localhost",
        Port = 5672,
        ClientProvidedName = $"Submission.Api-{EduConstants.Suffix}"
    };

    await using var conn = await factory.CreateConnectionAsync();
    await using var ch = await conn.CreateChannelAsync();
    await ch.ExchangeDeclareAsync(EduConstants.ExchangeName, ExchangeType.Topic, durable: true);

    var client = httpFactory.CreateClient("notify");
    await client.PostAsJsonAsync("/statuses/pending",
        new SubmissionStatus(req.SubmissionId, "Pending", null, "Queued"));

    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(req));
    var props = new BasicProperties { Persistent = true, MessageId = req.SubmissionId };
    await ch.BasicPublishAsync(EduConstants.ExchangeName, EduConstants.RoutingKeySubmitted, false, props, body);

    return Results.Accepted($"/submissions/{req.SubmissionId}", new { req.SubmissionId, Status = "Pending" });
});

app.MapGet("/submissions/{id}", async (string id, IHttpClientFactory httpFactory) =>
{
    var client = httpFactory.CreateClient("notify");
    var resp = await client.GetAsync($"/statuses/{id}");
    if (!resp.IsSuccessStatusCode) return Results.NotFound();

    var status = await resp.Content.ReadFromJsonAsync<SubmissionStatus>();
    return Results.Ok(status);
});

app.Run("http://localhost:5200");