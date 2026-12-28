using Microsoft.AspNetCore.Server.Kestrel.Core;
using RabbitMQ.Client;
using Server.Services;

var builder = WebApplication.CreateBuilder(args);

// gRPC không dùng TLS nên cổng phải chỉ chạy HTTP/2.
builder.WebHost.ConfigureKestrel(options =>
    options.ListenLocalhost(5055, listen => listen.Protocols = HttpProtocols.Http2));

// Một kết nối RabbitMQ dùng chung, mỗi lời gọi mở một channel riêng.
var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync();
builder.Services.AddSingleton(connection);
builder.Services.AddGrpc();

var app = builder.Build();
app.MapGrpcService<MealOrderingService>();
app.Run();
