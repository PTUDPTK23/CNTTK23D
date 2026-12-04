using System.Net.Http.Json;
using System.Text.Json;

var url = args.FirstOrDefault() ?? "http://localhost:5200";
if (!Uri.TryCreate(url, UriKind.Absolute, out var baseAddress) ||
    baseAddress.Scheme is not ("http" or "https"))
{
    Console.WriteLine("Dia chi may chu phai la URL HTTP hoac HTTPS.");
    return;
}

using var http = new HttpClient { BaseAddress = baseAddress };
var jsonOptions = new JsonSerializerOptions { WriteIndented = true };

var compactQuery = """
    query { books { id title } }
    """;
var fullQuery = """
    query { books { id title author year genre } }
    """;
var invalidQuery = """
    query { books { price } }
    """;

await SendQueryAsync("Truy van rut gon - id va title", compactQuery);
await SendQueryAsync("Truy van day du - tat ca cac truong", fullQuery);
await SendQueryAsync("Truy van loi - truong khong ho tro", invalidQuery);

async Task SendQueryAsync(string title, string query)
{
    Console.WriteLine(title);
    Console.WriteLine(new string('-', 40));

    try
    {
        using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
        var contentType = response.Content.Headers.ContentType?.MediaType;
        var payload = contentType == "application/json" ||
            contentType?.EndsWith("+json", StringComparison.OrdinalIgnoreCase) == true
            ? await response.Content.ReadFromJsonAsync<GraphqlResponse>()
            : null;

        if (!response.IsSuccessStatusCode)
        {
            var message = payload?.Errors is { Length: > 0 } errors
                ? string.Join(" | ", errors)
                : response.ReasonPhrase;
            Console.WriteLine($"Loi {(int)response.StatusCode}: {message}");
            return;
        }

        if (payload?.Errors is { Length: > 0 } graphqlErrors)
        {
            Console.WriteLine($"Loi GraphQL: {string.Join(" | ", graphqlErrors)}");
        }

        if (payload?.Data is { } data)
        {
            Console.WriteLine(JsonSerializer.Serialize(data, jsonOptions));
        }
        else if (payload?.Errors is not { Length: > 0 })
        {
            Console.WriteLine("Phan hoi khong co data.");
        }
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Khong ket noi duoc may chu: {ex.Message}");
    }
    catch (TaskCanceledException)
    {
        Console.WriteLine("Het thoi gian cho may chu phan hoi.");
    }
    catch (JsonException)
    {
        Console.WriteLine("Phan hoi JSON khong hop le.");
    }
    finally
    {
        Console.WriteLine();
    }
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);
