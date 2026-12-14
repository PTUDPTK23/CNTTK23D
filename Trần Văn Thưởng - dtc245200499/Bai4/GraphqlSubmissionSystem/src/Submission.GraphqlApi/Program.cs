using System.Text.Json;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5000");
var app = builder.Build();
var assignments = new[]
{
    new Assignment(1, "Bài 1 - REST", "Xây dựng API REST", new DateOnly(2026, 11, 20), true,
        [new Submission("DTC001", "Submitted"), new Submission("DTC002", "Graded")]),
    new Assignment(2, "Bài 2 - GraphQL", "Thiết kế truy vấn", new DateOnly(2026, 12, 10), true,
        [new Submission("DTC001", "Submitted")]),
    new Assignment(3, "Bài 3 - SignalR", "Realtime", new DateOnly(2026, 10, 30), false, [])
};
var studentFields = new HashSet<string>(["id", "title", "isOpen"], StringComparer.Ordinal);
var instructorFields = new HashSet<string>(["id", "title", "description", "dueDate", "isOpen", "submissionCount", "submissions", "studentCode", "status"], StringComparer.Ordinal);

app.MapGet("/", () => Results.Ok(new { service = "EduSubmitGraphqlApi", graphqlEndpoint = "/graphql" }));
app.MapGet("/api/assignments", () => Results.Ok(assignments.Select(a => new { a.Id, a.Title, a.Description, dueDate = a.DueDate.ToString("yyyy-MM-dd"), a.IsOpen, submissions = a.Submissions.Select(s => new { s.StudentCode, s.Status }) })));
app.MapPost("/graphql", async (HttpRequest request) =>
{
    if (!request.HasJsonContentType()) return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
    GraphqlRequest? input;
    try { input = await request.ReadFromJsonAsync<GraphqlRequest>(); }
    catch (JsonException) { return Results.BadRequest(new { errors = new[] { "Body JSON không hợp lệ." } }); }
    if (input is null || string.IsNullOrWhiteSpace(input.Query)) return Results.BadRequest(new { errors = new[] { "Query không được để trống." } });
    var query = input.Query;
    if (!query.Contains('{') || !query.Contains('}')) return Results.BadRequest(new { errors = new[] { "Cú pháp query không hợp lệ." } });
    var root = query.Contains("instructorAssignments", StringComparison.Ordinal) ? "instructorAssignments" : "assignments";
    var start = query.IndexOf(root, StringComparison.Ordinal);
    if (start < 0) return Results.BadRequest(new { errors = new[] { "Root field không được hỗ trợ." } });
    var opening = query.IndexOf('{', start);
    var closing = query.LastIndexOf('}');
    if (opening < 0 || closing <= opening) return Results.BadRequest(new { errors = new[] { "Cú pháp selection không hợp lệ." } });
    var body = query[(opening + 1)..closing];
    var hasNestedSubmissions = body.Contains("submissions", StringComparison.Ordinal);
    var selectionBody = hasNestedSubmissions ? Regex.Replace(body, @"submissions\s*\{[^{}]*\}", "") : body;
    var selected = Regex.Matches(selectionBody, @"\b[A-Za-z_][A-Za-z0-9_]*\b").Select(m => m.Value)
        .Where(n => n is not ("true" or "false" or "submissions" or "query" or "filter" or "open" or "all"))
        .Distinct(StringComparer.Ordinal).ToArray();
    var allowed = root == "assignments" ? studentFields : instructorFields;
    var invalid = selected.Where(f => !allowed.Contains(f)).ToArray();
    if (selected.Length == 0 || invalid.Length > 0) return Results.BadRequest(new { errors = new[] { $"Field không được hỗ trợ: {string.Join(", ", invalid)}" } });
    var source = root == "assignments" && query.Contains("isOpen: true", StringComparison.Ordinal) ? assignments.Where(a => a.IsOpen) : assignments.AsEnumerable();
    var shaped = source.Select(a =>
    {
        var row = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var f in selected)
        {
            switch (f)
            {
                case "id": row[f] = a.Id; break;
                case "title": row[f] = a.Title; break;
                case "description": row[f] = a.Description; break;
                case "dueDate": row[f] = a.DueDate.ToString("yyyy-MM-dd"); break;
                case "isOpen": row[f] = a.IsOpen; break;
                case "submissionCount": row[f] = a.Submissions.Count; break;
                case "studentCode": row[f] = a.Submissions.Select(s => s.StudentCode).ToArray(); break;
                case "status": row[f] = a.Submissions.Select(s => s.Status).ToArray(); break;
            }
        }
        if (hasNestedSubmissions)
        {
            var nested = Regex.Match(body, @"submissions\s*\{(?<fields>[^{}]*)\}");
            var nestedFields = Regex.Matches(nested.Groups["fields"].Value, @"\b[A-Za-z_][A-Za-z0-9_]*\b").Select(m => m.Value).ToArray();
            row["submissions"] = a.Submissions.Select(s => nestedFields.ToDictionary(f => f, f => f == "studentCode" ? (object)s.StudentCode : s.Status, StringComparer.Ordinal)).ToArray();
        }
        return row;
    }).ToArray();
    return Results.Ok(new { data = new Dictionary<string, object> { [root] = shaped } });
});
app.Run();

record Assignment(int Id, string Title, string Description, DateOnly DueDate, bool IsOpen, List<Submission> Submissions);
record Submission(string StudentCode, string Status);
record GraphqlRequest(string Query);
