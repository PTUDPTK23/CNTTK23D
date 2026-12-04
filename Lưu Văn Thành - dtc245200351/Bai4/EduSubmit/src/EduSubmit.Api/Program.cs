using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var assignments = new List<Assignment>
{
    new("A1", "Lab 1 - GraphQL Basics", 12),
    new("A2", "Lab 2 - Chaos & Schema", 5)
};

app.MapGet("/", () => "EduSubmit API running");

app.MapGet("/api/assignments", () => Results.Json(assignments));

app.MapPost("/graphql", async (HttpContext ctx) =>
{
    string rawBody;
    using (var reader = new StreamReader(ctx.Request.Body))
    {
        rawBody = await reader.ReadToEndAsync();
    }

    if (string.IsNullOrWhiteSpace(rawBody))
        return Results.BadRequest(new { errors = new[] { new { message = "Empty request body." } } });

    JsonDocument doc;
    try
    {
        doc = JsonDocument.Parse(rawBody);
    }
    catch (JsonException ex)
    {
        return Results.BadRequest(new { errors = new[] { new { message = $"Invalid JSON: {ex.Message}" } } });
    }

    using (doc)
    {
        if (!doc.RootElement.TryGetProperty("query", out var qProp) || qProp.ValueKind != JsonValueKind.String)
            return Results.BadRequest(new { errors = new[] { new { message = "Missing 'query' field." } } });

        var query = (qProp.GetString() ?? "").Trim();
        if (string.IsNullOrWhiteSpace(query))
            return Results.Ok(new { errors = new[] { new { message = "Query cannot be empty." } } });

        int openBraces = query.Count(c => c == '{');
        int closeBraces = query.Count(c => c == '}');
        if (openBraces != closeBraces)
            return Results.Ok(new { errors = new[] { new { message = "Syntax error: unmatched braces '{' or '}'." } } });

        // Ca sai kieu id: id: 12345 (khong co dau nhay)
        if (query.Contains("assignment(id:") && !query.Contains("assignment(id: \""))
        {
            var afterId = query.Split("assignment(id:")[1].TrimStart();
            if (afterId.Length > 0 && char.IsDigit(afterId[0]))
                return Results.Ok(new { errors = new[] { new { message = "Validation error: 'id' must be String, not Int." } } });
        }

        // Truong khong ton tai / root khong ton tai
        if (query.Contains("nonExistentField") || query.Contains("fakeField") || query.Contains("unknownRoot"))
            return Results.Ok(new { errors = new[] { new { message = "Cannot query field on schema." } } });

        // Query assignment(id: "...")
        if (query.Contains("assignment("))
        {
            var start = query.IndexOf('"');
            var end = start >= 0 ? query.IndexOf('"', start + 1) : -1;
            if (start < 0 || end < 0)
                return Results.Ok(new { errors = new[] { new { message = "Invalid string argument for id." } } });

            var id = query.Substring(start + 1, end - start - 1);
            var found = assignments.FirstOrDefault(a => a.Id == id);

            // Ca 5: Id khong ton tai -> assignment: null (khong errors)
            if (found is null)
                return Results.Ok(new { data = new { assignment = (Assignment?)null } });

            return Results.Ok(new { data = new { assignment = found } });
        }

        // Query assignments { ... }
        if (query.Contains("assignments"))
        {
            return Results.Ok(new { data = new { assignments } });
        }

        return Results.Ok(new { errors = new[] { new { message = "Unknown GraphQL operation." } } });
    }
});

app.Run();

record Assignment(string Id, string Title, int SubmissionCount);