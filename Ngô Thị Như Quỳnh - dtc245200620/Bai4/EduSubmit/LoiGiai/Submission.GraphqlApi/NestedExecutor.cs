sealed class NestedExecutor(List<Assignment> assignments)
{
    private static readonly HashSet<string> AssignmentScalars =
        ["id", "title", "description", "dueDate", "isOpen", "submissionCount", "maxPoints"];
    private static readonly HashSet<string> SubmissionScalars = ["studentCode", "status"];

    public GraphqlResponse Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
        if (query.Length > 10000) return GraphqlResponse.FromError("Truy van qua 10000 ky tu.");
        try
        {
            var fields = new GraphqlParser(query).Parse();
            // Kiem tra toan bo cay truoc khi goi bat ky resolver nao.
            Validate(fields, "Query");
            var data = new Dictionary<string, object?>();
            foreach (var field in fields)
                data[field.Name] = assignments.Select(a => ShapeAssignment(a, field.Selection!)).ToArray();
            return GraphqlResponse.FromData(data);
        }
        catch (FormatException ex) { return GraphqlResponse.FromError("Loi cu phap: " + ex.Message); }
        catch (ArgumentException ex) { return GraphqlResponse.FromError(ex.Message); }
    }
    private static void Validate(List<Field> fields, string type)
    {
        foreach (var field in fields)
        {
            var childType = (type, field.Name) switch
            {
                ("Query", "assignments") => "Assignment",
                ("Assignment", "submissions") => "Submission",
                _ => null
            };
            if (childType is not null)
            {
                if (field.Selection is null) throw new ArgumentException($"Truong {field.Name} can selection set.");
                Validate(field.Selection, childType);
            }
            else
            {
                var allowed = type == "Assignment" ? AssignmentScalars : type == "Submission" ? SubmissionScalars : [];
                if (!allowed.Contains(field.Name)) throw new ArgumentException($"Truong '{field.Name}' khong co trong kieu {type}.");
                if (field.Selection is not null) throw new ArgumentException($"Truong vo huong {field.Name} khong co truong con.");
            }
        }
    }
    private static Dictionary<string, object?> ShapeAssignment(Assignment a, List<Field> fields)
    {
        var result = new Dictionary<string, object?>();
        foreach (var f in fields)
        {
            // Gop truong lap (VD submissions hoi thanh 2 lan) thanh mot selection.
            var children = f.Selection;
            if (children is not null)
                children = fields.Where(x => x.Name == f.Name).SelectMany(x => x.Selection!).ToList();
            result[f.Name] = f.Name switch
            {
                "id" => a.Id, "title" => a.Title, "description" => a.Description,
                "dueDate" => a.DueDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                "isOpen" => a.IsOpen, "submissionCount" => a.Submissions.Count, "maxPoints" => a.MaxPoints,
                "submissions" => a.Submissions.Select(s => ShapeSubmission(s, children!)).ToArray(),
                _ => throw new InvalidOperationException("Da kiem tra luoc do.")
            };
        }
        return result;
    }
    private static Dictionary<string, object?> ShapeSubmission(Submission s, List<Field> fields)
    {
        var result = new Dictionary<string, object?>();
        foreach (var f in fields) result[f.Name] = f.Name == "studentCode" ? s.StudentCode : s.Status;
        return result;
    }
}
