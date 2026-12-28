using Microsoft.AspNetCore.Server.Kestrel.Core;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

// gRPC không TLS cần HTTP/2
builder.WebHost.ConfigureKestrel(options =>
    options.ListenLocalhost(5099, listen => listen.Protocols = HttpProtocols.Http2));

builder.Services.AddGrpc();

var app = builder.Build();
app.MapGrpcService<TicketingService>();
app.Run();
