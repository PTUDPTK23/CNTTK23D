using Grading.GrpcService.Services;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
    options.ConfigureEndpointDefaults(endpoint => endpoint.Protocols = HttpProtocols.Http2));
builder.Services.AddGrpc();
builder.Services.AddSingleton<GradingHistoryStore>();
var app = builder.Build();

app.MapGrpcService<GradingService>();
app.MapGet("/", () => Results.BadRequest("gRPC endpoints require HTTP/2 and a generated client."));
app.Run();
