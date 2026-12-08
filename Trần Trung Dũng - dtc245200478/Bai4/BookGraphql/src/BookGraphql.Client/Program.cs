using System.Net.Http.Json;
using System.Text.Json;

var address = args.FirstOrDefault() ?? "http://localhost:5200";
if (!Uri.TryCreate(address, UriKind.Absolute, out var serviceUri))
{
    Console.Error.WriteLine("Hay cung cap dia chi API hop le, vi du http://localhost:5200.");
    return;
}

using var http = new HttpClient
{
    BaseAddress = new Uri($"{serviceUri.ToString().TrimEnd('/')}/")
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

if (!await SendQueryAsync(http, "Truy van rut gon - chi can id va title", compactQuery) ||
    !await SendQueryAsync(http, "Truy van day du - tat ca cac truong", fullQuery))
{
    return;
}

await SendQueryAsync(http, "Truy van loi - yeu cau truong khong ho tro", invalidQuery);

static async Task<bool> SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));

    HttpResponseMessage response;
    try
    {
        response = await http.PostAsJsonAsync("graphql", new GraphqlRequest(query));
    }
    catch (HttpRequestException exception)
    {
        Console.WriteLine($"Khong the ket noi toi API: {exception.Message}");
        return false;
    }

    using (response)
    {
        var result = await response.Content.ReadFromJsonAsync<GraphqlResponse>();
        if (!response.IsSuccessStatusCode)
        {
            var message = result?.Errors is { Length: > 0 } errors
                ? string.Join("; ", errors)
                : response.ReasonPhrase ?? "Khong co chi tiet";
            Console.WriteLine($"Loi {(int)response.StatusCode}: {message}");
            Console.WriteLine();
            return true;
        }

        Console.WriteLine(JsonSerializer.Serialize(result?.Data, new JsonSerializerOptions
        {
            WriteIndented = true
        }));
        Console.WriteLine();
        return true;
    }
}

sealed record GraphqlRequest(string Query);
sealed record GraphqlResponse(JsonElement? Data, string[]? Errors);
