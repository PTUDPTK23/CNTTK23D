var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();

var app = builder.Build();

app.MapGrpcService<CalculatorGrpcService>();
app.MapGet("/", () => "CalcGrpc is running. Use a gRPC client to call Calculator.");

app.Run();
