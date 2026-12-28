using System.Text;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Server.Services;

Console.OutputEncoding = Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ConfigureEndpointDefaults(listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

builder.Services.AddGrpc();
builder.Services.AddSingleton<RabbitMqTicketPublisher>();

var app = builder.Build();

app.MapGrpcService<TicketServiceImpl>();

app.Run();
