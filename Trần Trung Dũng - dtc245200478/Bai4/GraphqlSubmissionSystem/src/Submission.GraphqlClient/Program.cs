using System.Net.Http.Json;
using System.Text.Json;

var address = args.FirstOrDefault() ?? "http://localhost:5000";
if (!Uri.TryCreate(address, UriKind.Absolute, out var serviceUri))
{
    Console.Error.WriteLine("Hay cung cap dia chi API hop le, vi du http://localhost:5000.");
    return;
}

using var http = new HttpClient
{
    BaseAddress = new Uri($"{serviceUri.ToString().TrimEnd('/')}/")
};

var compactQuery = """
    query {
      assignments {
        id
        title
        isOpen
      }
    }
    """;

var dashboardQuery = """
    query {
      assignments {
        id
        title
        dueDate
        submissionCount
      }
    }
    """;

var invalidQuery = """
    query {
      assignments {
        id
        score
      }
    }
    """;

if (!await SendGraphqlQueryAsync(http, "Truy van gon cho danh sach bai tap", compactQuery) ||
    !await SendGraphqlQueryAsync(http, "Truy van cho bang dieu khien giang vien", dashboardQuery))
{
    return;
}

await SendGraphqlQueryAsync(http, "Truy van loi - truong khong ho tro", invalidQuery);

static async Task<bool> SendGraphqlQueryAsync(HttpClient http, string title, string query)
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
