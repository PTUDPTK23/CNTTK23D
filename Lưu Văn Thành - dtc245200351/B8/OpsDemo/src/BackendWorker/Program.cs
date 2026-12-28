var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapGet("/", () => "BackendWorker Bài 8");
app.MapGet("/api/work", () => new { student = StudentInfo.Mssv, processId = Environment.ProcessId });
app.Run();