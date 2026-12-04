using System.Text.Json.Serialization;

public sealed class SimpleGraphqlExecutor(EduSubmitStore store)
{
    public GraphqlResponse Execute(string query)
    {
        if (query.Length > 4096)
        {
            return GraphqlResponse.Failure("Truy vấn vượt giới hạn 4096 ký tự.");
        }

        IReadOnlyList<string> fields;
        try
        {
            fields = new QueryReader(query).ReadAssignmentFields();
        }
        catch (InvalidQueryException error)
        {
            return GraphqlResponse.Failure(error.Message);
        }

        var rows = store.Assignments
            .Select(assignment => fields.ToDictionary(field => field, field => ResolveField(assignment, field)))
            .ToArray();

        return GraphqlResponse.Success(rows);
    }

    private object ResolveField(Assignment assignment, string field) => field switch
    {
        "id" => assignment.Id,
        "title" => assignment.Title,
        "description" => assignment.Description,
        "submissionCount" => store.CountSubmissions(assignment.Id),
        _ => throw new InvalidOperationException($"Trường đã duyệt không hợp lệ: {field}.")
    };

    private sealed class QueryReader(string query)
    {
        private int _position;

        public IReadOnlyList<string> ReadAssignmentFields()
        {
            SkipIgnored();
            if (_position < query.Length && IsNameStart(query[_position]))
            {
                var operation = ReadName();
                if (operation != "query")
                {
                    throw new InvalidQueryException("Chỉ hỗ trợ thao tác query.");
                }

                SkipIgnored();
                if (_position < query.Length && IsNameStart(query[_position]))
                {
                    ReadName(); // Tên thao tác là tùy chọn.
                }
            }

            Expect('{', "Cần dấu '{' mở truy vấn.");
            var root = ReadName();
            if (root != "assignments")
            {
                throw new InvalidQueryException($"Trường gốc '{root}' không tồn tại.");
            }

            Expect('{', "Trường assignments phải có danh sách trường trong cặp dấu '{' và '}'.");
            var fields = new List<string>();
            while (!Consume('}'))
            {
                var field = ReadName("Cần tên trường của Assignment hoặc dấu '}' đóng danh sách.");
                if (field is not ("id" or "title" or "description" or "submissionCount"))
                {
                    throw new InvalidQueryException($"Trường '{field}' không tồn tại trên kiểu Assignment.");
                }

                if (Consume('{'))
                {
                    throw new InvalidQueryException($"Trường '{field}' là giá trị đơn và không nhận trường con.");
                }

                if (!fields.Contains(field))
                {
                    fields.Add(field);
                }
            }

            if (fields.Count == 0)
            {
                throw new InvalidQueryException("Phải chọn ít nhất một trường của Assignment.");
            }

            Expect('}', "Cần dấu '}' đóng truy vấn.");
            SkipIgnored();
            if (_position != query.Length)
            {
                throw new InvalidQueryException("Có nội dung thừa sau truy vấn.");
            }

            return fields;
        }

        private string ReadName(string message = "Cần một tên trường GraphQL.")
        {
            SkipIgnored();
            if (_position == query.Length || !IsNameStart(query[_position]))
            {
                throw new InvalidQueryException(message);
            }

            int start = _position++;
            while (_position < query.Length
                && (IsNameStart(query[_position]) || char.IsAsciiDigit(query[_position])))
            {
                _position++;
            }

            return query[start.._position];
        }

        private void Expect(char token, string message)
        {
            if (!Consume(token))
            {
                throw new InvalidQueryException(message);
            }
        }

        private bool Consume(char token)
        {
            SkipIgnored();
            if (_position == query.Length || query[_position] != token)
            {
                return false;
            }

            _position++;
            return true;
        }

        private void SkipIgnored()
        {
            while (_position < query.Length)
            {
                if (query[_position] == '#')
                {
                    while (_position < query.Length && query[_position] is not ('\n' or '\r'))
                    {
                        _position++;
                    }
                }
                else if (query[_position] is ' ' or '\t' or '\r' or '\n' or ',' or '\uFEFF')
                {
                    _position++;
                }
                else
                {
                    return;
                }
            }
        }

        private static bool IsNameStart(char value) => value == '_' || char.IsAsciiLetter(value);
    }

    private sealed class InvalidQueryException(string message) : Exception(message);
}

public sealed record GraphqlResponse(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AssignmentQueryData? Data,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GraphqlError[]? Errors)
{
    public static GraphqlResponse Success(IReadOnlyList<Dictionary<string, object>> rows) => new(new(rows), null);
    public static GraphqlResponse Failure(string message) => new(null, [new(message)]);
}

public sealed record AssignmentQueryData(IReadOnlyList<Dictionary<string, object>> Assignments);
public sealed record GraphqlError(string Message);
