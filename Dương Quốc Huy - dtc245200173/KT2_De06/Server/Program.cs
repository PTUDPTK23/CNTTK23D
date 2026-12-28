using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5200, endpoint => endpoint.Protocols = HttpProtocols.Http2);
});
builder.Services.AddGrpc();
builder.Services.AddSingleton<TicketPublisher>();

var app = builder.Build();
app.MapGrpcService<TicketGrpcService>();
app.Run();
