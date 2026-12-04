static class BookGraphqlShaper
{
    public static Dictionary<string, object?> ShapeBook(Book book, IReadOnlyList<string> fields)
    {
        var shaped = new Dictionary<string, object?>();
        foreach (var field in fields)
        {
            shaped[field] = field switch
            {
                "id" => book.Id,
                "title" => book.Title,
                "author" => book.Author,
                "year" => book.Year,
                "genre" => book.Genre,
                _ => null
            };
        }

        return shaped;
    }
}
