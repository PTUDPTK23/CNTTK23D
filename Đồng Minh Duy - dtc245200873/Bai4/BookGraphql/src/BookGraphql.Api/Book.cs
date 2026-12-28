sealed record Book(int Id, string Title, string Author, int Year, string Genre)
{
    public static IReadOnlyList<Book> Catalog { get; } =
    [
        new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
        new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
        new(3, "Learning GraphQL", "Eve Porcello and Alex Banks", 2018, "Web"),
        new(4, "HTTP: The Definitive Guide", "David Gourley and Brian Totty", 2002, "Web"),
        new(5, "Refactoring", "Martin Fowler", 2018, "Programming")
    ];
}
