namespace BookGraphql.Api.Models;
public record Book(
    int Id,
    string Title,
    string Author,
    int Year,
    string Genre
);
