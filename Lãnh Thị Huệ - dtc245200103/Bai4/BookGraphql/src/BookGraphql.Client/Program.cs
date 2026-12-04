using System.Net.Http.Json;
using System.Text.Json;

var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5200";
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
    price
  }
}
""";

await SendQueryAsync(http, "Truy van rut gon", compactQuery);
await SendQueryAsync(http, "Truy van day du", fullQuery);
await SendQueryAsync(http, "Truy van loi - truong price", invalidQuery);

static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine($"\n{title}");
    Console.WriteLine(new string('-', title.Length));

    try
    {
        using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
        var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"Loi {(int)response.StatusCode}: " +
                string.Join("; ", body?.Errors ?? ["Khong co chi tiet loi."]));
            return;
        }

        Console.WriteLine(JsonSerializer.Serialize(
            body?.Data, new JsonSerializerOptions { WriteIndented = true }));
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Loi ket noi: {ex.Message}");
    }
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);
