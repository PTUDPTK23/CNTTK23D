using System.Globalization;
using System.Text.Json;

// shortcut: chỉ đọc một operation và các scalar của bài thực hành; dùng thư viện cho GraphQL đầy đủ.
sealed class GraphqlParser(string text)
{
    private int position;
    private char Peek => position < text.Length ? text[position] : '\0';

    public Operation Parse()
    {
        SkipTrivia();
        bool isMutation = false;
        var variables = new Dictionary<string, VariableDefinition>();
        if (Peek != '{')
        {
            string operation = ReadName();
            if (operation is not ("query" or "mutation"))
                throw Syntax("Chi ho tro operation query hoac mutation.");
            isMutation = operation == "mutation";
            if (IsNameStart(Peek)) ReadName(); // Tên truy vấn không đổi hình dạng JSON.
            if (Peek == '(') variables = ReadVariables();
        }

        var fields = ReadSelection(1);
        if (position != text.Length)
            throw Syntax("Con ky tu sau selection set goc.");
        return new Operation(isMutation, variables, fields);
    }

    private List<Field> ReadSelection(int depth)
    {
        if (depth > 8) throw Syntax("Selection set qua sau (toi da 8 cap).");
        Expect('{');
        var fields = new List<Field>();
        while (Peek != '}')
        {
            string key = ReadName();
            string name = Take(':') ? ReadName() : key;
            var arguments = Peek == '(' ? ReadArguments() : [];
            fields.Add(new Field(name, key, arguments, Peek == '{' ? ReadSelection(depth + 1) : null));
        }
        if (fields.Count == 0) throw Syntax("Selection set khong duoc rong.");
        Expect('}');
        return fields;
    }

    private Dictionary<string, VariableDefinition> ReadVariables()
    {
        Expect('(');
        var definitions = new Dictionary<string, VariableDefinition>();
        do
        {
            Expect('$');
            string name = ReadName();
            Expect(':');
            var type = ReadName();
            if (!definitions.TryAdd(name, new VariableDefinition(type, Take('!'))))
                throw Syntax($"Bien ${name} bi trung.");
        } while (!Take(')'));
        return definitions;
    }

    private Dictionary<string, object?> ReadArguments()
    {
        Expect('(');
        var arguments = new Dictionary<string, object?>();
        do
        {
            string name = ReadName();
            Expect(':');
            if (!arguments.TryAdd(name, ReadValue()))
                throw Syntax($"Tham so {name} bi trung.");
        } while (!Take(')'));
        return arguments;
    }

    private object? ReadValue()
    {
        if (Take('$')) return new VariableReference(ReadName());
        if (Peek == '"') return ReadString();
        if (Peek == '-' || char.IsAsciiDigit(Peek))
        {
            int start = position;
            if (Peek == '-') position++;
            int firstDigit = position;
            while (char.IsAsciiDigit(Peek)) position++;
            if (position == firstDigit || (text[firstDigit] == '0' && position > firstDigit + 1) ||
                IsNameStart(Peek) || !int.TryParse(text.AsSpan(start, position - start), CultureInfo.InvariantCulture, out int number))
                throw Syntax("So nguyen khong hop le.");
            SkipTrivia();
            return number;
        }
        return ReadName() switch
        {
            "true" => true,
            "false" => false,
            "null" => null,
            _ => throw Syntax("Chi ho tro tham so so nguyen, chuoi, Boolean, null hoac bien.")
        };
    }

    private string ReadString()
    {
        int start = position++;
        while (position < text.Length)
        {
            char c = text[position++];
            if (c == '\\' && position < text.Length) position++;
            else if (c == '"')
            {
                try
                {
                    string value = JsonSerializer.Deserialize<string>(text[start..position])!;
                    SkipTrivia();
                    return value;
                }
                catch (JsonException) { throw Syntax("Chuoi tham so khong hop le."); }
            }
        }
        throw Syntax("Chuoi tham so chua dong.");
    }

    private string ReadName()
    {
        if (!IsNameStart(Peek)) throw Syntax(position == text.Length ? "Truy van ket thuc dot ngot." : "Can ten truong.");
        int start = position++;
        while (IsNameStart(Peek) || char.IsAsciiDigit(Peek)) position++;
        string name = text[start..position];
        SkipTrivia();
        return name;
    }

    private void Expect(char symbol)
    {
        if (!Take(symbol)) throw Syntax($"Can '{symbol}'.");
    }

    private bool Take(char symbol)
    {
        if (Peek != symbol) return false;
        position++;
        SkipTrivia();
        return true;
    }

    private void SkipTrivia()
    {
        while (position < text.Length)
        {
            if (Peek is ' ' or '\t' or '\r' or '\n' or ',' or '\uFEFF') position++;
            else if (Peek == '#')
                while (position < text.Length && Peek is not ('\r' or '\n')) position++;
            else break;
        }
    }

    private static bool IsNameStart(char c) => char.IsAsciiLetter(c) || c == '_';
    private GraphqlException Syntax(string message) => new($"Loi cu phap (vi tri {position + 1}): {message}");
}

sealed record Operation(bool IsMutation, Dictionary<string, VariableDefinition> Variables, List<Field> Fields);
sealed record Field(string Name, string ResponseKey, Dictionary<string, object?> Arguments, List<Field>? Selection);
sealed record VariableDefinition(string Type, bool Required);
sealed record VariableReference(string Name);
sealed class GraphqlException(string message) : Exception(message);
