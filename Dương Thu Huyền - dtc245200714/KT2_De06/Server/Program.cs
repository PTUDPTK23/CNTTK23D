using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
    options.Listen(System.Net.IPAddress.Loopback, int.Parse(Environment.GetEnvironmentVariable("TICKET_PORT") ?? "5080"), listen => listen.Protocols = HttpProtocols.Http2));
builder.Services.AddGrpc();
var app = builder.Build();
app.MapGrpcService<TicketServiceImpl>();
app.Run();

