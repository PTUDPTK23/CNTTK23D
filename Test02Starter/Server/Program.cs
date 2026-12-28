using Server.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();

var app = builder.Build();

app.MapGrpcService<MealPrepGrpcService>();
app.MapGet("/", () => "MealPrep gRPC Service is running.");

app.Run();