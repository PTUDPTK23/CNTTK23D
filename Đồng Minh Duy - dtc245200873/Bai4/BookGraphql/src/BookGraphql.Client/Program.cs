using System.Net.Http.Json;
using System.Text.Json;

var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5200";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(10) };
var jsonOptions = new JsonSerializerOptions { WriteIndented = true };

try
{
    await SendAsync("Truy van rut gon", "query { books { id title } }");
    await SendAsync("Truy van day du", "query { books { id title author year genre } }");
    await SendAsync("Truy van loi", "query { books { title price } }");
    return 0;
}
catch (Exception error) when (error is HttpRequestException or JsonException or OperationCanceledException)
{
    Console.Error.WriteLine($"{error.GetType().Name}: {error.Message}");
    return 1;
}

async Task SendAsync(string label, string query)
{
    Console.WriteLine(label);
    using var response = await http.PostAsJsonAsync("/graphql", new { query });
    var result = await response.Content.ReadFromJsonAsync<GraphqlResponse>();
    if (!response.IsSuccessStatusCode || result?.Errors is { Length: > 0 } || result?.Data is null)
    {
        Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join(" ", result?.Errors ?? ["Khong co du lieu."])}");
        return;
    }

    Console.WriteLine(JsonSerializer.Serialize(result.Data.Value, jsonOptions));
}

sealed record GraphqlResponse(JsonElement? Data, string[]? Errors);
