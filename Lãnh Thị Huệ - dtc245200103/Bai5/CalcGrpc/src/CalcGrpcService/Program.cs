using CalcGrpcService.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();

var app = builder.Build();
app.MapGrpcService<CalculatorService>();
app.MapGet("/", () => "CalcGrpc server is running. Use a gRPC client to call Calculator.");
app.Run();
