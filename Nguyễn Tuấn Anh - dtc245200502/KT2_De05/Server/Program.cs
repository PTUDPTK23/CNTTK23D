using System.Text;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Server.Services;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ConfigureEndpointDefaults(listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

builder.Services.AddGrpc();
builder.Services.AddSingleton<IOrderPublisher, RabbitMqOrderPublisher>();

var app = builder.Build();

app.MapGrpcService<KitchenOrderGrpcService>();
app.MapGet("/", () => "Kitchen gRPC Service đang chạy. Sử dụng gRPC client để gọi OrderMeals.");

app.Run();
