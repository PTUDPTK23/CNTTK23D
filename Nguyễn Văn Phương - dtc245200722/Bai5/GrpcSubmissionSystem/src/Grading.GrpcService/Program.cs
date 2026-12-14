using Grading.GrpcService.Services;

var builder = WebApplication.CreateBuilder(args);

// Dang ky phan loi gRPC
builder.Services.AddGrpc();

var app = builder.Build();

// Tuyen /edusubmit.grading.GradingService/*
app.MapGrpcService<GradingService>();

app.Run();
