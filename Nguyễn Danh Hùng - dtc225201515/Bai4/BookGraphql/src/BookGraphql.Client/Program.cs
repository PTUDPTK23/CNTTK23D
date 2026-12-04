using System.Net.Http.Json;
using System.Text.Json;

var endpoint = args.Length > 0
    ? args[0]
    : "http://localhost:5000/graphql";

var queries = new (string Name, string Text)[]
{
    (
        "A - Danh sách rút gọn",
        """
        query A {
          books {
            id
            title
          }
        }
        """),
    (
        "B - Tìm sách theo mã",
        """
        query B {
          bookById(id: 3) {
            title
            author
            publicationYear
          }
        }
        """),
    (
        "C - Lọc sách GraphQL",
        """
        query C {
          booksByGenre(genre: "GraphQL") {
            id
            title
            pages
          }
          bookCount
        }
        """)
};

using var client = new HttpClient();

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine($"BookGraphql Client -> {endpoint}");

try
{
    foreach (var query in queries)
    {
        Console.WriteLine($"\n=== Truy vấn {query.Name} ===");
        Console.WriteLine(query.Text);

        using var response = await client.PostAsJsonAsync(endpoint, new GraphQlRequest(query.Text));
        var responseText = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();

        using var json = JsonDocument.Parse(responseText);
        if (json.RootElement.TryGetProperty("errors", out var errors))
        {
            throw new InvalidOperationException($"GraphQL trả về lỗi: {errors}");
        }

        Console.WriteLine(JsonSerializer.Serialize(
            json.RootElement,
            new JsonSerializerOptions { WriteIndented = true }));
    }

    Console.WriteLine("\nĐã chạy thành công 3 truy vấn và nhận 3 kết quả khác nhau.");
}
catch (HttpRequestException exception)
{
    Console.Error.WriteLine($"Không gọi được máy chủ GraphQL: {exception.Message}");
    Environment.ExitCode = 1;
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception.Message);
    Environment.ExitCode = 1;
}

internal sealed record GraphQlRequest(string Query);

