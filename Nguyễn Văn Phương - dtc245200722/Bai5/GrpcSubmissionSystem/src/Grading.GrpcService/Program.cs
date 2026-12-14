using Grading.GrpcService.Services;

var builder = WebApplication.CreateBuilder(args);

// Dang ky phan loi gRPC
builder.Services.AddGrpc();
// BT1: kho lich su cham dung chung (dich vu gRPC tao moi moi loi goi, kho thi khong)
builder.Services.AddSingleton<GradeStore>();

var app = builder.Build();

// Tuyen /edusubmit.grading.GradingService/*
app.MapGrpcService<GradingService>();

app.Run();
