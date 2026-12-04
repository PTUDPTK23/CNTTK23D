using System.Text.Json;
using System.Net.Http.Json;

var baseUrl = args.FirstOrDefault() ?? "http://localhost:5200";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

var compactQuery = """
    query {
      books {
        id
        title
      }
    }
    """;

var fullQuery = """
    query {
      books {
        id
        title
        author
        year
        genre
      }
    }
    """;

var invalidQuery = """
    query {
      books {
        id
        title
        price
      }
    }
    """;

try
{
    await SendQueryAsync(http, "Truy van rut gon - chi can id va title", compactQuery);
    await SendQueryAsync(http, "Truy van day du - tat ca cac truong", fullQuery);
    await SendQueryAsync(http, "Truy van loi - yeu cau truong khong ho tro", invalidQuery);
    return 0;
}
catch (HttpRequestException exception)
{
    Console.Error.WriteLine($"Khong ket noi duoc may chu GraphQL: {exception.Message}");
    return 2;
}

static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine($"\n{title}");
    Console.WriteLine(new string('-', title.Length));

    using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();
    if (!response.IsSuccessStatusCode)
    {
        var errors = body?.Errors ?? ["May chu khong tra ve chi tiet loi."];
        Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ", errors)}");
        return;
    }

    Console.WriteLine(JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions
    {
        WriteIndented = true
    }));
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);
