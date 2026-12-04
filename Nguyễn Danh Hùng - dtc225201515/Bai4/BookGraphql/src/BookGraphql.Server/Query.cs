public sealed class Query
{
    public IReadOnlyList<Book> GetBooks(BookRepository repository) => repository.GetAll();

    public Book? GetBookById(int id, BookRepository repository) => repository.GetById(id);

    public IEnumerable<Book> GetBooksByGenre(string genre, BookRepository repository) =>
        repository.GetByGenre(genre);

    public int GetBookCount(BookRepository repository) => repository.Count;
}

