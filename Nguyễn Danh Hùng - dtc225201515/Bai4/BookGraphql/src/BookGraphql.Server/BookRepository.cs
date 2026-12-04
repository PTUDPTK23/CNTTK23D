public sealed class BookRepository
{
    private static readonly IReadOnlyList<Book> Books =
    [
        new(1, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Distributed Systems", 616),
        new(2, "Learning GraphQL", "Eve Porcello & Alex Banks", 2018, "GraphQL", 350),
        new(3, "C# in Depth", "Jon Skeet", 2019, "Programming", 528),
        new(4, "GraphQL in Action", "Samer Buna", 2021, "GraphQL", 376),
        new(5, "Distributed Systems", "Maarten van Steen & Andrew S. Tanenbaum", 2017, "Distributed Systems", 582)
    ];

    public IReadOnlyList<Book> GetAll() => Books;

    public Book? GetById(int id) => Books.FirstOrDefault(book => book.Id == id);

    public IEnumerable<Book> GetByGenre(string genre) =>
        Books.Where(book => string.Equals(book.Genre, genre, StringComparison.OrdinalIgnoreCase));

    public int Count => Books.Count;
}

