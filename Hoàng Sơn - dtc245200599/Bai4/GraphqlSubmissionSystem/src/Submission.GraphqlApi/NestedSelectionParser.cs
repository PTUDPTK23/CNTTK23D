internal sealed record SelectionField(string Name, IReadOnlyList<SelectionField>? Children);

internal sealed class NestedSelectionParser(string query)
{
    private int position;

    public static IReadOnlyList<SelectionField> Parse(string query)
    {
        var parser = new NestedSelectionParser(query);
        parser.SkipWhitespace();
        if (!parser.AtEnd && parser.Current != '{' && parser.ReadName() != "query")
        {
            throw new FormatException("Chi ho tro thao tac query.");
        }

        var roots = parser.ParseSelectionSet(depth: 1);
        parser.SkipWhitespace();
        if (!parser.AtEnd || roots.Count != 1 || roots[0].Name != "assignments" ||
            roots[0].Children is not { } assignments)
        {
            throw new FormatException("Truy van phai co mot truong goc assignments.");
        }

        return assignments;
    }

    private bool AtEnd => position >= query.Length;
    private char Current => query[position];

    private List<SelectionField> ParseSelectionSet(int depth)
    {
        if (depth > 3)
        {
            throw new FormatException("Truy van vuot qua do sau ho tro cua bai tap.");
        }

        if (!Take('{'))
        {
            throw new FormatException("Thieu dau { mo tap chon.");
        }

        var fields = new List<SelectionField>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        while (!Take('}'))
        {
            var name = ReadName();
            if (!names.Add(name))
            {
                throw new FormatException($"Truong xuat hien nhieu lan: {name}.");
            }

            SkipWhitespace();
            var children = !AtEnd && Current == '{' ? ParseSelectionSet(depth + 1) : null;
            fields.Add(new SelectionField(name, children));
        }

        if (fields.Count == 0)
        {
            throw new FormatException("Tap chon khong duoc rong.");
        }

        return fields;
    }

    private string ReadName()
    {
        SkipWhitespace();
        if (AtEnd || !(char.IsAsciiLetter(Current) || Current == '_'))
        {
            throw new FormatException("Thieu ten truong hoac dau } dong tap chon.");
        }

        var start = position++;
        while (!AtEnd && (char.IsAsciiLetterOrDigit(Current) || Current == '_'))
        {
            position++;
        }

        return query[start..position];
    }

    private bool Take(char c)
    {
        SkipWhitespace();
        if (AtEnd || Current != c)
        {
            return false;
        }

        position++;
        return true;
    }

    private void SkipWhitespace()
    {
        while (!AtEnd && char.IsWhiteSpace(Current))
        {
            position++;
        }
    }
}
