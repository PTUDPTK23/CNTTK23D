using Microsoft.AspNetCore.Server.Kestrel.Core;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);
int port = int.TryParse(Environment.GetEnvironmentVariable("CONFERENCE_GRPC_PORT"), out int configuredPort)
    ? configuredPort : 5187;
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(port, endpoint => endpoint.Protocols = HttpProtocols.Http2);
});
builder.Services.AddGrpc();

var app = builder.Build();
app.MapGrpcService<TicketServiceImpl>();
app.Run();
