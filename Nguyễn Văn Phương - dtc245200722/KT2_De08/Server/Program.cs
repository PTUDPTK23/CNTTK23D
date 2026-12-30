using Microsoft.AspNetCore.Server.Kestrel.Core;
using Server;

var builder = WebApplication.CreateBuilder(args);

// gRPC chay tren HTTP/2. Khong dung TLS thi phai chi ro cong nay chi nhan HTTP/2.
builder.WebHost.ConfigureKestrel(options =>
    options.ListenLocalhost(5080, listen => listen.Protocols = HttpProtocols.Http2));

builder.Services.AddGrpc();
builder.Services.AddSingleton<MaterialsPublisher>();

var app = builder.Build();
app.MapGrpcService<MaterialsGrpcService>();
app.Run();
