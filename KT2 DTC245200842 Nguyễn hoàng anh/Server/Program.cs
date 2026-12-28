using System.Text;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Server.Messaging;
using Server.Services;

Console.OutputEncoding = Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5000, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

builder.Services.AddGrpc();
builder.Services.AddSingleton<RabbitMqOrderPublisher>();

var app = builder.Build();

app.MapGrpcService<MealOrderGrpcService>();
app.MapGet("/", () => "Dịch vụ gRPC đặt suất ăn đang chạy trên http://localhost:5000 (HTTP/2).");

app.Run();
