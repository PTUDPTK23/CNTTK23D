static class BookQueryParser
{
    public const int MaxQueryLength = 4096;

    public static IReadOnlyList<string>? ParseBookFields(string query)
    {
        if (query.Length > MaxQueryLength)
            return null;

        var index = 0;
        if (!Take('{'))
        {
            if (ReadName() != "query")
                return null;

            // Bỏ qua tên thao tác nếu có; demo chỉ nhận một thao tác.
            ReadName();
            if (!Take('{'))
                return null;
        }

        if (ReadName() != "books" || !Take('{'))
            return null;

        var fields = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        while (ReadName() is { } field)
        {
            if (seen.Add(field))
                fields.Add(field);
        }

        if (fields.Count == 0 || !Take('}') || !Take('}'))
            return null;

        SkipIgnored();
        return index == query.Length ? fields : null;

        bool Take(char token)
        {
            SkipIgnored();
            if (index == query.Length || query[index] != token)
                return false;

            index++;
            return true;
        }

        string? ReadName()
        {
            SkipIgnored();
            if (index == query.Length || !IsNameStart(query[index]))
                return null;

            var start = index++;
            while (index < query.Length && (IsNameStart(query[index]) || char.IsAsciiDigit(query[index])))
                index++;

            return query[start..index];
        }

        void SkipIgnored()
        {
            while (index < query.Length)
            {
                if (query[index] is ' ' or '\t' or '\r' or '\n' or ',')
                    index++;
                else if (query[index] == '#')
                {
                    while (index < query.Length && query[index] is not ('\r' or '\n'))
                        index++;
                }
                else
                    break;
            }
        }
    }

    private static bool IsNameStart(char c) => char.IsAsciiLetter(c) || c == '_';
}
