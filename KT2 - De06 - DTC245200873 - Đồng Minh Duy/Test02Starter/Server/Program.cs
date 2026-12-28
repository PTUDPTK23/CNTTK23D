using RabbitMQ.Client;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
    options.ListenLocalhost(5000, endpoint => endpoint.Protocols = HttpProtocols.Http2));
builder.Services.AddGrpc();

var factory = new ConnectionFactory
{
    HostName = "localhost",
    UserName = "ticketapp",
    Password = "ticketapp"
};
var connection = await factory.CreateConnectionAsync();
var channel = await connection.CreateChannelAsync();
builder.Services.AddSingleton<IChannel>(channel);
var app = builder.Build();
app.MapGrpcService<TicketGrpcService>();
app.MapGet("/", () => "Ticket gRPC server is running.");

try
{
    await app.RunAsync();
}
finally
{
    await channel.DisposeAsync();
    await connection.DisposeAsync();
}
