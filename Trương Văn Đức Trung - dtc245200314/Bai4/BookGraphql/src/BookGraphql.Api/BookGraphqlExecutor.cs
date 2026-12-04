static class BookGraphqlExecutor
{
    private static readonly HashSet<string> SupportedFields =
        new(["id", "title", "author", "year", "genre"], StringComparer.Ordinal);

    public static GraphqlResponse Execute(string? query, IReadOnlyList<Book> books)
    {
        if (string.IsNullOrWhiteSpace(query))
            return GraphqlResponse.FromError("Truy van GraphQL khong duoc rong.");

        var requestedFields = BookGraphqlParser.ParseBookFields(query);
        if (requestedFields.Count == 0)
            return GraphqlResponse.FromError(
                "Truy van can co dang: query { books { id title } }.");

        var unsupportedFields = requestedFields
            .Where(field => !SupportedFields.Contains(field))
            .ToArray();
        if (unsupportedFields.Length > 0)
        {
            return GraphqlResponse.FromError(
                $"Truong khong ho tro: {string.Join(", ", unsupportedFields)}. " +
                $"Cac truong ho tro: {string.Join(", ", SupportedFields)}");
        }

        var shaped = books
            .Select(book => BookGraphqlShaper.ShapeBook(book, requestedFields))
            .ToArray();

        return GraphqlResponse.FromData(new Dictionary<string, object?>
        {
            ["books"] = shaped
        });
    }
}
