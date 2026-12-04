// Parser de quy cho BT2: selection set long, query/shorthand, comment, dau phay.
// Khong tu nhan la GraphQL day du: khong argument, variable, alias, fragment, mutation.
sealed record Field(string Name, List<Field>? Selection);
sealed class GraphqlParser(string text)
{
    private int position;
    public List<Field> Parse()
    {
        Skip();
        if (position < text.Length && text[position] != '{')
        {
            if (Name() != "query") throw new FormatException("Chi ho tro query.");
            Skip();
            if (position < text.Length && text[position] != '{') _ = Name();
        }
        var fields = ParseSelectionSet(0);
        Skip();
        if (position != text.Length) throw new FormatException("Con ky tu sau truy van.");
        return fields;
    }
    private List<Field> ParseSelectionSet(int depth)
    {
        if (depth > 8) throw new FormatException("Truy van vuot do sau 8.");
        Expect('{');
        var fields = new List<Field>();
        while (true)
        {
            Skip();
            if (position >= text.Length) throw new FormatException("Truy van ket thuc dot ngot.");
            if (text[position] == '}') { position++; break; }
            var name = Name();
            Skip();
            var selection = position < text.Length && text[position] == '{' ? ParseSelectionSet(depth + 1) : null;
            fields.Add(new Field(name, selection));
            if (fields.Count > 100) throw new FormatException("Qua 100 truong trong mot cap.");
        }
        if (fields.Count == 0) throw new FormatException("Selection set khong duoc rong.");
        // Gop selection khi lap truong, khong lam mat cac truong con da hoi.
        return fields.GroupBy(f => f.Name, StringComparer.Ordinal).Select(group =>
        {
            var items = group.ToArray();
            if (items.Any(f => f.Selection is null) && items.Any(f => f.Selection is not null))
                throw new FormatException("Truong trung co selection khong nhat quan.");
            return new Field(group.Key, items[0].Selection is null ? null : items.SelectMany(f => f.Selection!).ToList());
        }).ToList();
    }
    private string Name()
    {
        Skip();
        var start = position;
        if (position >= text.Length || !(char.IsAsciiLetter(text[position]) || text[position] == '_'))
            throw new FormatException($"Can ten truong tai vi tri {position}.");
        position++;
        while (position < text.Length && (char.IsAsciiLetterOrDigit(text[position]) || text[position] == '_')) position++;
        return text[start..position];
    }
    private void Expect(char token)
    {
        Skip();
        if (position >= text.Length || text[position] != token)
            throw new FormatException($"Can dau '{token}' tai vi tri {position}.");
        position++;
    }
    private void Skip()
    {
        while (position < text.Length)
        {
            if (char.IsWhiteSpace(text[position]) || text[position] == ',') { position++; continue; }
            if (text[position] == '#')
            { while (position < text.Length && text[position] != '\n') position++; continue; }
            break;
        }
    }
}
