using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);

// Địa chỉ dịch vụ chấm đọc từ cấu hình, không ghi cứng trong code.
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";

// Một kênh HTTP/2 dùng chung cho cả ứng dụng; client gRPC đăng ký vào DI.
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));

var app = builder.Build();

app.MapGet("/", () => $"Submission.GrpcApi dang chay. POST /api/submissions -> gRPC {gradingUrl}");

app.Run();
