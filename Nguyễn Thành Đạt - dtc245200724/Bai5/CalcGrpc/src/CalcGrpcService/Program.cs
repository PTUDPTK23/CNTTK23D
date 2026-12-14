var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();

var app = builder.Build();
app.MapGrpcService<CalculatorEndpoint>();
app.MapGet("/", () => Results.Ok(new { service = "CalcGrpcService" }));
app.Run();
