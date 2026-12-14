using Microsoft.AspNetCore.Server.Kestrel.Core;
using CalcGrpcService.Services;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
    options.ConfigureEndpointDefaults(endpoint => endpoint.Protocols = HttpProtocols.Http2));
builder.Services.AddGrpc();
var app = builder.Build();

app.MapGrpcService<CalculatorService>();
app.MapGet("/", () => "CalcGrpcService dang chay.");

app.Run();
