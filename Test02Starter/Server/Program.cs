using Microsoft.AspNetCore.Server.Kestrel.Core;
using Server.Services;

var builder = WebApplication.CreateBuilder(args);

// Bật HTTP/2 cho cổng HTTP 5000 (không cần HTTPS)
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5000, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

builder.Services.AddGrpc();

var app = builder.Build();

app.MapGrpcService<MealPrepGrpcService>();
app.MapGet("/", () => "MealPrep gRPC Service is running.");

app.Run();