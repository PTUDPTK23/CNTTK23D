var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();
builder.Services.AddSingleton<GradingStore>();

var app = builder.Build();

app.MapGrpcService<GradingGrpcService>();
app.MapGet("/", () => "EduSubmit grading gRPC service is running.");

app.Run();
