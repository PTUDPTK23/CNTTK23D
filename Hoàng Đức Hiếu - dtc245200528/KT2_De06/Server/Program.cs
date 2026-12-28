using Microsoft.AspNetCore.Server.Kestrel.Core;
using RabbitMQ.Client;
using Server;
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
    options.ListenLocalhost(5000, o => o.Protocols = HttpProtocols.Http2));
var factory = new ConnectionFactory { HostName = "localhost" };
await using var connection = await factory.CreateConnectionAsync();
builder.Services.AddSingleton<IConnection>(connection);
builder.Services.AddGrpc();
var app = builder.Build();
app.MapGrpcService<TicketRequestService>();
app.Run();
