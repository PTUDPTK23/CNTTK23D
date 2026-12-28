var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
long calls = 0;
app.MapGet("/", () => $"BackendWorker {StudentInfo.Tag} dang chay.");
app.MapGet("/api/work", () => new {
    student = StudentInfo.Mssv, backend = Environment.MachineName,
    processId = Environment.ProcessId, calls = Interlocked.Increment(ref calls)
});
app.Run();
