var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();
builder.Services.AddSingleton<SubmissionHistory>();

var app = builder.Build();
app.MapGrpcService<GradingEndpoint>();
app.Run();
