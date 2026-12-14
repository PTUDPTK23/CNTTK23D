using EduSubmit.Grpc;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);

// Dia chi dich vu cham doc tu cau hinh, khong ghi cung trong code
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";

// Mot kenh dung chung cho ca ung dung (kenh giu ket noi HTTP/2)
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
// Client gRPC SINH tu .proto (GrpcServices="Client"), endpoint nao can thi ASP.NET tiem vao
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));

var app = builder.Build();

app.MapGet("/", () => $"Submission.GrpcApi dang chay. POST /api/submissions -> gRPC {gradingUrl}");

app.Run();
