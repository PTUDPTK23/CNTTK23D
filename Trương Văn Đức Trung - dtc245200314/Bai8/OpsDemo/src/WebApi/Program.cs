var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapGet("/", () => $"WebApi {StudentInfo.Tag} dang chay.");
app.Run();
