using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<EduSubmitStore>();
builder.Services.AddSingleton<SimpleGraphqlExecutor>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "EduSubmit", status = "running" }));
app.MapGet("/api/assignments", (EduSubmitStore store) => Results.Ok(store.Assignments));

app.MapPost("/api/submissions", (CreateSubmissionRequest request, EduSubmitStore store) =>
{
    if (!store.Assignments.Any(assignment => assignment.Id == request.AssignmentId))
    {
        return Results.BadRequest(new { message = "Mã bài tập không tồn tại." });
    }

    if (string.IsNullOrWhiteSpace(request.StudentCode))
    {
        return Results.BadRequest(new { message = "Mã sinh viên không được để trống." });
    }

    if (!Uri.TryCreate(request.RepositoryUrl, UriKind.Absolute, out var uri)
        || uri.Scheme is not ("http" or "https"))
    {
        return Results.BadRequest(new { message = "RepositoryUrl phải là URL HTTP hoặc HTTPS." });
    }

    var submission = store.AddSubmission(request);
    return Results.Created($"/api/submissions/{submission.Id}", submission);
});

app.MapGet("/api/submissions/{id:guid}", (Guid id, EduSubmitStore store) =>
    store.FindSubmission(id) is { } submission
        ? Results.Ok(submission)
        : Results.NotFound(new { message = "Không tìm thấy lượt nộp." }));

app.MapPost("/graphql", async (HttpRequest request, SimpleGraphqlExecutor executor, CancellationToken cancellationToken) =>
{
    if (!request.HasJsonContentType())
    {
        return Results.Json(
            GraphqlResponse.Failure("Content-Type phải là application/json."),
            statusCode: StatusCodes.Status415UnsupportedMediaType);
    }

    GraphqlRequest? payload;
    try
    {
        payload = await request.ReadFromJsonAsync<GraphqlRequest>(cancellationToken);
    }
    catch (JsonException)
    {
        return Results.BadRequest(GraphqlResponse.Failure("Body phải là JSON với trường query kiểu chuỗi."));
    }

    if (string.IsNullOrWhiteSpace(payload?.Query))
    {
        return Results.BadRequest(GraphqlResponse.Failure("Thiếu trường query hoặc truy vấn rỗng."));
    }

    return Results.Ok(executor.Execute(payload.Query));
});

app.Run();

internal sealed record GraphqlRequest(string? Query);
