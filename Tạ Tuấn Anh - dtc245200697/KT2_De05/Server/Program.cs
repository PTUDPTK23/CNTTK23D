using Microsoft.AspNetCore.Server.Kestrel.Core;
using Meals;

Console.OutputEncoding = new System.Text.UTF8Encoding(false);

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
    options.ListenLocalhost(5080, listen => listen.Protocols = HttpProtocols.Http2));
builder.Services.AddGrpc();
var app = builder.Build();
app.MapGrpcService<MealService>();
app.Run();
