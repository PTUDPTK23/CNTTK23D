using Kttx2;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.WebHost.ConfigureKestrel(options =>
    options.ListenLocalhost(5055, endpoint => endpoint.Protocols = HttpProtocols.Http2));
builder.Services.AddGrpc();

await using var connection = await Kitchen.CreateFactory().CreateConnectionAsync();
builder.Services.AddSingleton<IConnection>(connection);

var app = builder.Build();
app.MapGrpcService<MealOrderService>();
app.Lifetime.ApplicationStarted.Register(() =>
    Console.WriteLine("Server đã sẵn sàng tại http://localhost:5055. Nhấn Ctrl+C để dừng."));
await app.RunAsync();
