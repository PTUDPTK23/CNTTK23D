using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
    options.ListenLocalhost(5001, listenOptions => listenOptions.Protocols = HttpProtocols.Http2));
builder.Services.AddGrpc();

var app = builder.Build();
app.MapGrpcService<MealOrderingGrpcService>();
app.MapGet("/", () => "Meal ordering gRPC service. Connect with a gRPC client.");
app.Run();
