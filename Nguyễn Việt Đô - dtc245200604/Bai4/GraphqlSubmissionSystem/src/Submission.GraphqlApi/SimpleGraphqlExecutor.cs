using System.Globalization;

sealed class SimpleGraphqlExecutor(List<Assignment> assignments)
{
    private static readonly HashSet<string> AssignmentScalars =
        ["id", "title", "description", "dueDate", "isOpen", "submissionCount", "maxPoints"];

    public IResult Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return Error("Truy van GraphQL khong duoc rong.");
        if (query.Length > 8192)
            return Error("Truy van qua dai (toi da 8192 ky tu).");

        try
        {
            var fields = new GraphqlParser(query).Parse();
            Validate(fields, "Query");
            var data = Shape(fields, f => assignments.Select(a => ShapeAssignment(a, f.Selection!)).ToArray());
            return Results.Ok(new { data });
        }
        catch (GraphqlException ex)
        {
            return Error(ex.Message);
        }
    }

    // Kiểm tra toàn bộ cây trước khi chạy resolver, kể cả khi danh sách con rỗng.
    private static void Validate(List<Field> fields, string type)
    {
        foreach (var field in fields)
        {
            string? children = (type, field.Name) switch
            {
                ("Query", "assignments") => "Assignment",
                ("Assignment", "submissions") => "Submission",
                ("Assignment", _) when AssignmentScalars.Contains(field.Name) => null,
                ("Submission", "studentCode" or "status") => null,
                _ => throw new GraphqlException($"Truong khong ho tro: {field.Name}. Kieu: {type}.")
            };
            if (children is not null && field.Selection is null)
                throw new GraphqlException($"Truong {field.Name} can chon truong con.");
            if (field.Selection is not null)
            {
                if (children is null)
                    throw new GraphqlException($"Truong {field.Name} khong co truong con.");
                Validate(field.Selection, children);
            }
        }
    }

    private static Dictionary<string, object?> ShapeAssignment(Assignment assignment, List<Field> fields) =>
        Shape(fields, f => f.Name switch
        {
            "id" => assignment.Id,
            "title" => assignment.Title,
            "description" => assignment.Description,
            "dueDate" => assignment.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            "isOpen" => assignment.IsOpen,
            "submissionCount" => assignment.Submissions.Count,
            "maxPoints" => assignment.MaxPoints,
            "submissions" => assignment.Submissions.Select(s => ShapeSubmission(s, f.Selection!)).ToArray(),
            _ => throw new InvalidOperationException("Truong chua duoc kiem tra.")
        });

    private static Dictionary<string, object?> ShapeSubmission(Submission submission, List<Field> fields) =>
        Shape(fields, f => f.Name == "studentCode" ? submission.StudentCode : submission.Status);

    private static Dictionary<string, object?> Shape(List<Field> fields, Func<Field, object?> resolve)
    {
        var result = new Dictionary<string, object?>();
        foreach (var group in fields.GroupBy(f => f.Name))
        {
            var first = group.First();
            var field = first.Selection is null || group.Count() == 1 ? first
                : first with { Selection = group.SelectMany(f => f.Selection!).ToList() };
            result.Add(field.Name, resolve(field));
        }
        return result;
    }

    public static IResult Error(string message, int statusCode = StatusCodes.Status400BadRequest) =>
        Results.Json(new { errors = new[] { new { message } } }, statusCode: statusCode);
}
