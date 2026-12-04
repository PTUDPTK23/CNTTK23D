using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

static class GraphqlConsole
{
    public static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true };

    public static HttpClient CreateClient(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            throw new ArgumentException("URL phai bat dau bang http:// hoac https://.");
        Console.OutputEncoding = Encoding.UTF8;
        return new HttpClient { BaseAddress = uri, Timeout = TimeSpan.FromSeconds(10) };
    }

    public static async Task<bool> SendQueryAsync(HttpClient http, string title, string query, int expectedStatus = 200)
    {
        Console.WriteLine($"\n{title}\n{new string('-', 58)}");
        try
        {
            using var response = await http.PostAsJsonAsync("/graphql", new { query });
            var bytes = await response.Content.ReadAsByteArrayAsync();
            Console.WriteLine($"HTTP {(int)response.StatusCode}; {bytes.Length} byte (than phan hoi UTF-8)");
            GraphqlReply? body;
            try { body = JsonSerializer.Deserialize<GraphqlReply>(bytes, new JsonSerializerOptions(JsonSerializerDefaults.Web)); }
            catch (JsonException)
            {
                Console.WriteLine("Phan hoi khong phai JSON GraphQL: " + Encoding.UTF8.GetString(bytes));
                return false;
            }
            // Doc HTTP status, sau do errors, roi moi su dung data; khong EnsureSuccessStatusCode().
            var hasErrors = body?.Errors is { ValueKind: JsonValueKind.Array } errors && errors.GetArrayLength() > 0;
            if (!response.IsSuccessStatusCode || hasErrors)
            {
                Console.Write($"Loi {(int)response.StatusCode}: ");
                if (body?.Errors is { ValueKind: JsonValueKind.Array } list)
                    Console.WriteLine(string.Join("; ", list.EnumerateArray().Select(e =>
                        e.ValueKind == JsonValueKind.String ? e.GetString() :
                        e.ValueKind == JsonValueKind.Object && e.TryGetProperty("message", out var message)
                            ? message.GetString() : e.GetRawText())));
                else Console.WriteLine(response.ReasonPhrase);
            }
            if (body?.Data is { ValueKind: not JsonValueKind.Null } data)
                Console.WriteLine(JsonSerializer.Serialize(data, Pretty));
            return (int)response.StatusCode == expectedStatus &&
                (expectedStatus >= 400 ? hasErrors : !hasErrors && body?.Data is { ValueKind: not JsonValueKind.Null });
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"Loi mang: khong ket noi duoc {http.BaseAddress}. {ex.Message}");
            return false;
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine("Loi mang: het thoi gian cho sau 10 giay.");
            return false;
        }
    }
    private sealed record GraphqlReply(JsonElement? Data, JsonElement? Errors);
}
