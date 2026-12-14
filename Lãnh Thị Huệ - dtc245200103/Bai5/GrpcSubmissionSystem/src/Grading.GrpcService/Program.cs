using Grading.GrpcService.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();
builder.Services.AddSingleton<GradeHistoryStore>();
builder.Services.AddSingleton<NotificationHub>();

var app = builder.Build();
app.MapGrpcService<GradingService>();
app.MapGrpcService<NotificationService>();
app.MapGet("/", () => "Grading.GrpcService is running. Use the gRPC client.");
app.Run();
