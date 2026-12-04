static class BookQueryParser
{
    public static IReadOnlyList<string>? ParseBookFields(string query)
    {
        var index = 0;
        if (!Take('{') && (ReadName() != "query" || !Take('{')))
            return null;

        if (ReadName() != "books" || !Take('{'))
            return null;

        var fields = new List<string>();
        while (ReadName() is { } field)
            fields.Add(field);

        if (fields.Count == 0 || !Take('}') || !Take('}'))
            return null;

        SkipWhitespace();
        return index == query.Length ? fields : null;

        bool Take(char token)
        {
            SkipWhitespace();
            if (index == query.Length || query[index] != token)
                return false;

            index++;
            return true;
        }

        string? ReadName()
        {
            SkipWhitespace();
            if (index == query.Length || !IsNameStart(query[index]))
                return null;

            var start = index++;
            while (index < query.Length && (IsNameStart(query[index]) || char.IsAsciiDigit(query[index])))
                index++;

            return query[start..index];
        }

        void SkipWhitespace()
        {
            while (index < query.Length && query[index] is ' ' or '\t' or '\r' or '\n')
                index++;
        }
    }

    private static bool IsNameStart(char c) => char.IsAsciiLetter(c) || c == '_';
}
