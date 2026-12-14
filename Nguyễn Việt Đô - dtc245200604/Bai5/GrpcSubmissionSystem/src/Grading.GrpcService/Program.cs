using Grading.GrpcService.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();
builder.Services.AddSingleton<List<EduSubmit.Grpc.GradeRecord>>();

var app = builder.Build();
app.MapGrpcService<GradingService>();
app.Run();
