var builder = WebApplication.CreateBuilder(args);
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]))
    builder.WebHost.UseUrls("http://localhost:5000");
var app = builder.Build();

List<Assignment> assignments =
[
    new(1, "Bai tap REST API", "Xay dung API quan ly bai tap va luot nop.", new(2026, 3, 15), true,
        [new("SV001", "received"), new("SV002", "graded")]),
    new(2, "Bai tap SignalR", "Gui trang thai luot nop theo thoi gian thuc.", new(2026, 3, 22), true,
        [new("SV001", "processing")]),
    new(3, "Bai tap GraphQL", "Truy van cac truong can thiet cho tung man hinh.", new(2026, 3, 29), false, [])
];

app.MapGet("/", () => Results.Ok(new { service = "Submission.GraphqlApi", graphqlEndpoint = "/graphql" }));
app.MapGet("/api/assignments", () => Results.Ok(assignments));
app.Run();

sealed record Assignment(int Id, string Title, string Description, DateOnly DueDate, bool IsOpen,
    List<Submission> Submissions);
sealed record Submission(string StudentCode, string Status);
