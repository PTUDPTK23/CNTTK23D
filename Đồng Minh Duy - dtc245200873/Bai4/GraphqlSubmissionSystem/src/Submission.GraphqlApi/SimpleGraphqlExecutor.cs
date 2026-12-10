using System.Text.Json.Serialization;

sealed class SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments)
{
    private static readonly string[] AssignmentFields =
        ["id", "title", "description", "dueDate", "isOpen", "submissionCount", "maxPoints", "submissions"];
    private static readonly string[] SubmissionFields = ["studentCode", "status"];

    public GraphqlResponse Execute(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return new(Errors: ["Truy van GraphQL khong duoc rong."]);
        if (query.Length > 4096)
            return new(Errors: ["Truy van vuot qua 4096 ky tu."]);

        try
        {
            var fields = new SelectionParser(query).Parse();
            ValidateFields(fields, AssignmentFields, allowSubmissions: true);
            return new(Data: new() { ["assignments"] = assignments.Select(item => ShapeAssignment(item, fields)).ToArray() });
        }
        catch (FormatException error)
        {
            return new(Errors: [error.Message]);
        }
    }

    private static void ValidateFields(IReadOnlyList<Field> fields, string[] supported, bool allowSubmissions)
    {
        var unknown = fields.Select(field => field.Name).Except(supported, StringComparer.Ordinal).ToArray();
        if (unknown.Length > 0)
            throw new FormatException($"Truong khong ho tro: {string.Join(", ", unknown)}.");

        foreach (var field in fields)
        {
            if (allowSubmissions && field.Name == "submissions")
            {
                if (field.Children.Count == 0)
                    throw new FormatException("Truong submissions can chon truong con.");
                ValidateFields(field.Children, SubmissionFields, allowSubmissions: false);
            }
            else if (field.Children.Count > 0)
            {
                throw new FormatException($"Truong {field.Name} khong co truong con.");
            }
        }
    }

    private static Dictionary<string, object?> ShapeAssignment(Assignment item, IReadOnlyList<Field> fields)
    {
        var output = new Dictionary<string, object?>();
        foreach (var group in fields.GroupBy(field => field.Name, StringComparer.Ordinal))
        {
            output[group.Key] = group.Key switch
            {
                "id" => item.Id,
                "title" => item.Title,
                "description" => item.Description,
                "dueDate" => item.DueDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                "isOpen" => item.IsOpen,
                "submissionCount" => item.Submissions.Count,
                "maxPoints" => item.MaxPoints,
                "submissions" => item.Submissions.Select(entry =>
                    ShapeSubmission(entry, group.SelectMany(field => field.Children))).ToArray(),
                _ => throw new InvalidOperationException($"Truong chua co resolver: {group.Key}")
            };
        }

        return output;
    }

    private static Dictionary<string, object?> ShapeSubmission(Submission item, IEnumerable<Field> fields) =>
        fields.Select(field => field.Name).Distinct(StringComparer.Ordinal).ToDictionary(
            name => name,
            name => (object?)(name == "studentCode" ? item.StudentCode : item.Status),
            StringComparer.Ordinal);

    private sealed record Field(string Name, IReadOnlyList<Field> Children);

    // Nhan tap con doc: mot truong goc, ten truong va tap chon long toi hai cap.
    private sealed class SelectionParser(string query)
    {
        private int offset;

        public IReadOnlyList<Field> Parse()
        {
            if (PeekName())
            {
                if (ReadName() != "query")
                    throw InvalidQuery();
            }

            Expect('{');
            if (ReadName() != "assignments")
                throw InvalidQuery();
            var fields = ReadSelection(depth: 1);
            Expect('}');
            SkipIgnored();
            if (offset != query.Length)
                throw InvalidQuery();
            return fields;
        }

        private List<Field> ReadSelection(int depth)
        {
            if (depth > 2)
                throw new FormatException("Truy van sau qua hai cap truong.");

            Expect('{');
            var fields = new List<Field>();
            do
            {
                var name = ReadName();
                SkipIgnored();
                fields.Add(new(name, offset < query.Length && query[offset] == '{'
                    ? ReadSelection(depth + 1)
                    : []));
                SkipIgnored();
            } while (offset < query.Length && query[offset] != '}');

            Expect('}');
            return fields;
        }

        private string ReadName()
        {
            if (!PeekName())
                throw InvalidQuery();

            var start = offset++;
            while (offset < query.Length && (char.IsAsciiLetterOrDigit(query[offset]) || query[offset] == '_'))
                offset++;
            return query[start..offset];
        }

        private bool PeekName()
        {
            SkipIgnored();
            return offset < query.Length && (char.IsAsciiLetter(query[offset]) || query[offset] == '_');
        }

        private void Expect(char symbol)
        {
            SkipIgnored();
            if (offset >= query.Length || query[offset] != symbol)
                throw InvalidQuery();
            offset++;
        }

        private void SkipIgnored()
        {
            while (offset < query.Length && (char.IsWhiteSpace(query[offset]) || query[offset] == ','))
                offset++;
        }

        private static FormatException InvalidQuery() =>
            new("Truy van can co dang: query { assignments { id title } }.");
    }
}

sealed record GraphqlRequest(string? Query);

sealed record GraphqlResponse(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    Dictionary<string, object?>? Data = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string[]? Errors = null);
