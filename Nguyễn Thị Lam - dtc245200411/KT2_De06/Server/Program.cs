using Microsoft.AspNetCore.Server.Kestrel.Core;
using Ticketing;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5000, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});
builder.Services.AddGrpc();

var app = builder.Build();
app.MapGrpcService<TicketServiceImpl>();
app.MapGet("/", () => "gRPC server is running.");
app.Run();
