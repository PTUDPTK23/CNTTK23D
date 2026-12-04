using System.Text.Json.Serialization;

sealed record Book(int Id, string Title, string Author, int Year, string Genre);
sealed record GraphqlRequest(string? Query);
sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    [JsonIgnore] public bool HasErrors => Errors is { Length: > 0 };
    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);
    public static GraphqlResponse FromError(string message) => new(null, [message]);
}

static class BookData
{
    public static List<Book> Create() =>
    [
        new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
        new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
        new(3, "Learning Web Design", "Jennifer Niederst Robbins", 2018, "Web"),
        new(4, "Eloquent JavaScript", "Marijn Haverbeke", 2024, "Web"),
        new(5, "Clean Code", "Robert C. Martin", 2008, "Programming")
    ];
}
