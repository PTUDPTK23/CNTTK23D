var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapGet("/", () => "WebApi Bài 8");
app.MapGet("/api/status", async () =>
{
    using var client = new HttpClient();
    return await client.GetStringAsync("http://localhost:5100/api/work");
});
app.Run();