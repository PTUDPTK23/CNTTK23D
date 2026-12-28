using Microsoft.AspNetCore.Server.Kestrel.Core;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(o =>
    o.ListenLocalhost(5001, l => l.Protocols = HttpProtocols.Http2));

var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync();

builder.Services.AddSingleton<IConnection>(connection);
builder.Services.AddGrpc();

var app = builder.Build();
app.MapGrpcService<MealOrderService>();
app.Run();
