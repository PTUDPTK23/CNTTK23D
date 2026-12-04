using System.Net.Http.Json;
using System.Text.Json;

var baseAddress = args.Length > 0 ? args[0] : "http://localhost:5200";
using var httpClient = new HttpClient
{
    BaseAddress = new Uri(baseAddress)
};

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

await SendQueryAsync(httpClient, "Truy van rut gon - chi can id va title", compactQuery);
await SendQueryAsync(httpClient, "Truy van day du - tat ca cac truong", fullQuery);
await SendQueryAsync(httpClient, "Truy van loi - yeu cau truong khong ho tro", invalidQuery);

static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));

    using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();
    if (body is null)
    {
        throw new InvalidOperationException("The API returned an empty response.");
    }

    if (!response.IsSuccessStatusCode)
    {
        Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ", body.Errors ?? [])}");
        Console.WriteLine();
        return;
    }

    if (body.Data is null)
    {
        throw new InvalidOperationException("The API response did not contain data.");
    }

    Console.WriteLine(JsonSerializer.Serialize(body.Data, new JsonSerializerOptions
    {
        WriteIndented = true
    }));
    Console.WriteLine();
}

sealed record GraphqlRequest(string Query);

sealed record GraphqlResponse(JsonElement? Data, string[]? Errors);
