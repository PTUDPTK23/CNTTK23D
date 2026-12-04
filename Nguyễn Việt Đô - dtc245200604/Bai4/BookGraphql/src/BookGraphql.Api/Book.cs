sealed record Book(int Id, string Title, string Author, int Year, string Genre);

static class BookCatalog
{
    public static IReadOnlyList<Book> Books { get; } = Array.AsReadOnly<Book>(
    [
        new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
        new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
        new(3, "The Pragmatic Programmer", "David Thomas and Andrew Hunt", 2019, "Programming"),
        new(4, "Eloquent JavaScript", "Marijn Haverbeke", 2018, "Web"),
        new(5, "Clean Code", "Robert C. Martin", 2008, "Software Engineering")
    ]);
}
