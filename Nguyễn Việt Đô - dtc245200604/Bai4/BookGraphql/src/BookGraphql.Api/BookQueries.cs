using System.Text.Json.Serialization;

static class BookQueries
{
    private static readonly Dictionary<string, Func<Book, object>> FieldResolvers = new(StringComparer.Ordinal)
    {
        ["id"] = book => book.Id,
        ["title"] = book => book.Title,
        ["author"] = book => book.Author,
        ["year"] = book => book.Year,
        ["genre"] = book => book.Genre
    };

    public static GraphqlResponse ExecuteQuery(string? query)
    {
        if (query is { Length: > BookQueryParser.MaxQueryLength })
            return GraphqlResponse.FromError($"Truy van khong duoc dai qua {BookQueryParser.MaxQueryLength} ky tu.");

        if (string.IsNullOrWhiteSpace(query))
            return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

        var fields = BookQueryParser.ParseBookFields(query);
        if (fields is null)
            return GraphqlResponse.FromError("Truy van can co dang: { books { id title } }.");

        var unsupported = fields.Where(field => !FieldResolvers.ContainsKey(field)).ToArray();
        if (unsupported.Length > 0)
            return GraphqlResponse.FromError($"Truong khong ho tro: {string.Join(", ", unsupported)}. Cac truong ho tro: {string.Join(", ", FieldResolvers.Keys)}.");

        var books = BookCatalog.Books.Select(book => ShapeBook(book, fields)).ToArray();
        return new GraphqlResponse(new { books }, null);
    }

    private static Dictionary<string, object> ShapeBook(Book book, IReadOnlyList<string> fields)
    {
        var shaped = new Dictionary<string, object>(fields.Count, StringComparer.Ordinal);
        foreach (var field in fields)
            shaped[field] = FieldResolvers[field](book);

        return shaped;
    }
}

sealed record GraphqlResponse(object? Data, string[]? Errors)
{
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromError(string message) => new(null, [message]);
}
