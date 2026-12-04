using System.Net.Http.Json;
using System.Text.Json;

var baseUrl = args.FirstOrDefault() ?? "http://localhost:5200";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

await SendQueryAsync(http, "Truy van rut gon - chi can id va title", """
    query {
      books {
        id
        title
      }
    }
    """);

await SendQueryAsync(http, "Truy van day du - tat ca cac truong", """
    query {
      books {
        id
        title
        author
        year
        genre
      }
    }
    """);

await SendQueryAsync(http, "Truy van loi - yeu cau truong khong ho tro", """
    query {
      books {
        id
        title
        price
      }
    }
    """);

static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));

    using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();

    if (!response.IsSuccessStatusCode)
    {
        Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ", body?.Errors ?? [])}");
        Console.WriteLine();
        return;
    }

    Console.WriteLine(JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine();
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);
