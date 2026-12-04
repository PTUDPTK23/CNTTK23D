// shortcut: chỉ đọc một operation của bài thực hành; dùng thư viện GraphQL cho tài liệu đầy đủ.
sealed class GraphqlParser(string text)
{
    private int position;
    private char Peek => position < text.Length ? text[position] : '\0';

    public List<Field> Parse()
    {
        SkipTrivia();
        if (Peek != '{')
        {
            if (ReadName() != "query")
                throw Syntax("Chi ho tro operation query.");
            if (IsNameStart(Peek)) ReadName(); // Tên truy vấn không đổi hình dạng JSON.
        }

        var fields = ReadSelection(1);
        if (position != text.Length)
            throw Syntax("Con ky tu sau selection set goc.");
        return fields;
    }

    private List<Field> ReadSelection(int depth)
    {
        if (depth > 8) throw Syntax("Selection set qua sau (toi da 8 cap).");
        Expect('{');
        var fields = new List<Field>();
        while (Peek != '}')
        {
            var name = ReadName();
            fields.Add(new Field(name, Peek == '{' ? ReadSelection(depth + 1) : null));
        }
        if (fields.Count == 0) throw Syntax("Selection set khong duoc rong.");
        Expect('}');
        return fields;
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
        if (Peek != symbol) throw Syntax($"Can '{symbol}'.");
        position++;
        SkipTrivia();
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

sealed record Field(string Name, List<Field>? Selection);
sealed class GraphqlException(string message) : Exception(message);
