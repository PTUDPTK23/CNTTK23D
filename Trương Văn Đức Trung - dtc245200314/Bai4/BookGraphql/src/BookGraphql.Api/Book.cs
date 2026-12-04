record Book(int Id, string Title, string Author, int Year, string Genre);

static class BookCatalog
{
    public static List<Book> Create() =>
    [
        new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
        new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
        new(3, "You Don't Know JS Yet", "Kyle Simpson", 2020, "Web"),
        new(4, "ASP.NET Core in Action", "Andrew Lock", 2021, "Web"),
        new(5, "Clean Architecture", "Robert C. Martin", 2017, "Architecture")
    ];
}
