using Grading.GrpcService.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();

var app = builder.Build();
app.MapGrpcService<GradingService>();
app.MapGet("/", () => "Grading.GrpcService dang chay o cong 5101 (HTTP/2).");
app.Run();