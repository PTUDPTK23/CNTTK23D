using System.Globalization;
using System.Text.Json;

sealed class SimpleGraphqlExecutor(List<Assignment> assignments)
{
    private static readonly HashSet<string> AssignmentScalars =
        ["id", "title", "description", "dueDate", "isOpen", "submissionCount", "maxPoints"];
    private static readonly (string Name, string Type, bool Required)[] AssignmentsArgs = [("isOpen", "Boolean", false)];
    private static readonly (string Name, string Type, bool Required)[] AssignmentArgs = [("id", "ID", true)];
    private static readonly (string Name, string Type, bool Required)[] SubmissionsArgs = [("status", "String", false)];
    private static readonly (string Name, string Type, bool Required)[] SubmitArgs =
        [("assignmentId", "ID", true), ("studentCode", "String", true)];

    public const string Schema = """
        type Query {
          assignments(isOpen: Boolean): [Assignment!]!
          assignment(id: ID!): Assignment
        }
        type Assignment {
          id: Int!
          title: String!
          description: String!
          dueDate: String!
          isOpen: Boolean!
          submissionCount: Int!
          maxPoints: Int!
          submissions(status: String): [Submission!]!
        }
        type Submission { studentCode: String! status: String! }
        type Mutation { submitAssignment(assignmentId: ID!, studentCode: String!): Submission! }
        """;

    public IResult Execute(string? query, JsonElement variables)
    {
        if (string.IsNullOrWhiteSpace(query))
            return Error("Truy van GraphQL khong duoc rong.");
        if (query.Length > 8192)
            return Error("Truy van qua dai (toi da 8192 ky tu).");

        try
        {
            var operation = new GraphqlParser(query).Parse();
            var args = new GraphqlArguments(operation, variables);
            var fields = Validate(operation.Fields, operation.IsMutation ? "Mutation" : "Query", args);
            // shortcut: chỉ cho ghi một trường gốc để lỗi không để lại một mutation chạy dở.
            if (operation.IsMutation && fields.Count != 1)
                throw new GraphqlException("Mutation chi ho tro mot truong goc.");
            lock (assignments)
            {
                var data = Shape(fields, f => operation.IsMutation ? Submit(f) : ReadAssignments(f));
                return Results.Ok(new { data });
            }
        }
        catch (GraphqlException ex)
        {
            return Error(ex.Message);
        }
    }

    // Kiểm tra toàn bộ cây trước khi chạy resolver, kể cả khi danh sách con rỗng.
    private static List<Field> Validate(List<Field> fields, string type, GraphqlArguments args)
    {
        var bound = new List<(Field Field, string? Children)>();
        foreach (var field in fields)
        {
            (string? children, (string Name, string Type, bool Required)[] signature) = (type, field.Name) switch
            {
                ("Query", "assignments") => ("Assignment", AssignmentsArgs),
                ("Query", "assignment") => ("Assignment", AssignmentArgs),
                ("Mutation", "submitAssignment") => ("Submission", SubmitArgs),
                ("Assignment", "submissions") => ("Submission", SubmissionsArgs),
                ("Assignment", _) when AssignmentScalars.Contains(field.Name) => (null, []),
                ("Submission", "studentCode" or "status") => (null, []),
                _ => throw new GraphqlException($"Truong khong ho tro: {field.Name}. Kieu: {type}.")
            };
            if (children is not null && field.Selection is null)
                throw new GraphqlException($"Truong {field.Name} can chon truong con.");
            if (children is null && field.Selection is not null)
                throw new GraphqlException($"Truong {field.Name} khong co truong con.");
            bound.Add((field with { Arguments = args.Bind(field, signature) }, children));
        }

        // Gom các trường trùng khóa phản hồi; xung đột phải bị từ chối trước khi thực thi.
        var merged = new List<Field>();
        foreach (var group in bound.GroupBy(item => item.Field.ResponseKey))
        {
            var (first, children) = group.First();
            if (group.Skip(1).Any(item => item.Field.Name != first.Name || !item.Field.Arguments.SequenceEqual(first.Arguments)))
                throw new GraphqlException($"Khoa phan hoi bi xung dot: {group.Key}.");
            if (children is not null)
                first = first with { Selection = Validate(group.SelectMany(item => item.Field.Selection!).ToList(), children, args) };
            merged.Add(first);
        }
        return merged;
    }

    private object? ReadAssignments(Field field)
    {
        if (field.Name == "assignment")
        {
            var assignment = assignments.Find(a => a.Id == (int)field.Arguments["id"]!);
            return assignment is null ? null : ShapeAssignment(assignment, field.Selection!);
        }

        var isOpen = (bool?)field.Arguments["isOpen"];
        return assignments.Where(a => isOpen is null || a.IsOpen == isOpen)
            .Select(a => ShapeAssignment(a, field.Selection!)).ToArray();
    }

    private object Submit(Field field)
    {
        var id = (int)field.Arguments["assignmentId"]!;
        var assignment = assignments.Find(a => a.Id == id)
            ?? throw new GraphqlException($"Khong tim thay bai tap {id}.");
        if (!assignment.IsOpen)
            throw new GraphqlException($"Bai tap {id} da dong, khong nhan bai nop.");
        var code = ((string)field.Arguments["studentCode"]!).Trim();
        if (code.Length is 0 or > 64)
            throw new GraphqlException("studentCode phai dai tu 1 den 64 ky tu.");

        var submission = new Submission(code, "received");
        assignment.Submissions.Add(submission);
        return ShapeSubmission(submission, field.Selection!);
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
            "submissions" => assignment.Submissions
                .Where(s => f.Arguments["status"] is not string status || s.Status == status)
                .Select(s => ShapeSubmission(s, f.Selection!)).ToArray(),
            _ => throw new InvalidOperationException("Truong chua duoc kiem tra.")
        });

    private static Dictionary<string, object?> ShapeSubmission(Submission submission, List<Field> fields) =>
        Shape(fields, f => f.Name == "studentCode" ? submission.StudentCode : submission.Status);

    private static Dictionary<string, object?> Shape(List<Field> fields, Func<Field, object?> resolve) =>
        fields.ToDictionary(f => f.ResponseKey, resolve);

    public static IResult Error(string message, int statusCode = StatusCodes.Status400BadRequest) =>
        Results.Json(new { errors = new[] { new { message } } }, statusCode: statusCode);
}
