using System.Net.Http.Json;
using System.Text.Json;

using var http = new HttpClient
{
    BaseAddress = new Uri("http://localhost:5200")
};

// 1. Truy vấn rút gọn (chỉ lấy id và title)
var compactQuery = """
query {
  books {
    id
    title
  }
}
""";

// 2. Truy vấn đầy đủ tất cả các trường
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

// 3. Truy vấn lỗi (chứa trường 'price' không tồn tại)
var invalidQuery = """
query {
  books {
    title
    price
  }
}
""";

await SendQueryAsync(http, "1. Compact Query (id, title)", compactQuery);
await SendQueryAsync(http, "2. Full Query (all fields)", fullQuery);
await SendQueryAsync(http, "3. Invalid Query (price)", invalidQuery);

static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine($"=== {title} ===");
    var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();

    if (!response.IsSuccessStatusCode)
    {
        var errors = body?.Errors is { Length: > 0 }
            ? string.Join("; ", body.Errors)
            : "Khong ro loi";
        Console.WriteLine($"Loi {(int)response.StatusCode}: {errors}\n");
        return;
    }

    var json = JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions
    {
        WriteIndented = true
    });
    Console.WriteLine($"{json}\n");
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);