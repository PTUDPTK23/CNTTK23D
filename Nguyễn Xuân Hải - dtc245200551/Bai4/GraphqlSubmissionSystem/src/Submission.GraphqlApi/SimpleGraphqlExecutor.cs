using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
record GraphqlRequest(string? Query);
record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors) {
    [JsonIgnore] public bool HasErrors => Errors is { Length: > 0 };
    public static GraphqlResponse FromError(string message) => new(null, [message]);
}
sealed class SimpleGraphqlExecutor {
    private static readonly string[] SupportedAssignmentFields = ["id", "title", "description", "dueDate", "isOpen", "submissionCount", "maxPoints", "submissions"];
    record Field(string Name, List<Field>? Children);
    public GraphqlResponse Execute(string? query, List<AssignmentDto> assignments, List<SubmissionDto> submissions) {
        if (string.IsNullOrWhiteSpace(query)) return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");
        if (query.Length > 4096) return GraphqlResponse.FromError("Truy van qua dai.");
        try {
            var tokens = Regex.Matches(query, @"[A-Za-z_][A-Za-z_0-9]*|[{}]|[^\s,]").Select(m => m.Value).ToArray();
            int i = 0;
            string Peek() => i < tokens.Length ? tokens[i] : "";
            void Expect(string token) { if (Peek() != token) throw new FormatException(); i++; }
            List<Field> ParseSelectionSet(int depth) {
                if (depth > 3) throw new FormatException();
                Expect("{"); var fields = new List<Field>();
                while (Peek() != "}") {
                    var name = Peek(); if (!Regex.IsMatch(name, @"^[A-Za-z_][A-Za-z_0-9]*$")) throw new FormatException(); i++;
                    var children = Peek() == "{" ? ParseSelectionSet(depth+1) : null;
                    if (!fields.Any(f => f.Name == name)) fields.Add(new(name, children));
                }
                Expect("}"); if (fields.Count == 0) throw new FormatException(); return fields;
            }
            if (Peek() == "query") i++;
            var roots = ParseSelectionSet(1);
            if (i != tokens.Length || roots.Count != 1 || roots[0].Name != "assignments" || roots[0].Children is null) throw new FormatException();
            var fields = roots[0].Children!;
            foreach (var f in fields) {
                if (!SupportedAssignmentFields.Contains(f.Name)) return GraphqlResponse.FromError($"Truong khong ho tro: {f.Name}.");
                if (f.Name == "submissions") {
                    if (f.Children is null) throw new FormatException();
                    foreach (var c in f.Children) { if (c.Name != "studentCode" && c.Name != "status") return GraphqlResponse.FromError($"Truong khong ho tro: {c.Name}."); if (c.Children != null) throw new FormatException(); }
                } else if (f.Children != null) throw new FormatException();
            }
            return new(new() { ["assignments"] = assignments.Select(a => ShapeAssignment(a, fields, submissions)).ToArray() }, null);
        } catch (FormatException) { return GraphqlResponse.FromError("Truy van can co dang: query { assignments { id title } }."); }
    }
    static Dictionary<string, object?> ShapeAssignment(AssignmentDto a, List<Field> fields, List<SubmissionDto> submissions) {
        var related = submissions.Where(s => s.AssignmentId == a.Id).ToArray();
        return fields.ToDictionary(f => f.Name, f => (object?)(f.Name switch {
            "id" => (object)a.Id, "title" => a.Title, "description" => a.Description, "dueDate" => a.DueDate.ToString("yyyy-MM-dd"), "isOpen" => a.IsOpen, "maxPoints" => a.MaxPoints, "submissionCount" => related.Length,
            "submissions" => related.Select(s => f.Children!.ToDictionary(c => c.Name, c => c.Name == "studentCode" ? s.StudentCode : s.Status)).ToArray(), _ => null }));
    }
}
