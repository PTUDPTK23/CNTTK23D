using System.Net.Http.Json;
using System.Text.Json;

// Dia chi may chu lay tu tham so dong lenh, mac dinh cong 5200.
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
    title
    price
  }
}
""";

await SendQueryAsync(http, "Truy van rut gon - chi can id va title", compactQuery);
await SendQueryAsync(http, "Truy van day du - tat ca cac truong", fullQuery);
await SendQueryAsync(http, "Truy van loi - yeu cau truong khong ho tro", invalidQuery);

// Thu tu doc: gui duoc khong -> ma trang thai -> errors -> roi moi dung data.
static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));
    try
    {
        var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
        var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();
        if (!response.IsSuccessStatusCode || body?.Errors is { Length: > 0 })
        {
            Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ", body?.Errors ?? ["(khong co errors)"])}");
        }
        else
        {
            Console.WriteLine(JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions { WriteIndented = true }));
        }
    }
    catch (HttpRequestException ex)
    {
        // May chu tat hoac sai cong: bao loi mang, khong de may khach sap.
        Console.WriteLine($"Loi mang: {ex.Message}");
    }
    Console.WriteLine();
}

record GraphqlRequest(string Query);

// Khong co DTO co dinh cho data: hinh dang JSON do truy van quyet dinh, nen doc bang JsonElement.
record GraphqlResponse(JsonElement? Data, string[]? Errors);
