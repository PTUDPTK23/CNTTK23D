var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "The Pragmatic Programmer", "David Thomas and Andrew Hunt", 2019, "Programming"),
    new(4, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(5, "Domain-Driven Design", "Eric Evans", 2003, "Architecture")
};

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.Run();

sealed record Book(int Id, string Title, string Author, int Year, string Genre);
