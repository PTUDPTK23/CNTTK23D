using System.Net.Http.Json;
using System.Text.Json;

var baseUrl = args.Length > 0
    ? args[0].TrimEnd('/')
    : "http://localhost:5100";

using var http = new HttpClient
{
    BaseAddress = new Uri(baseUrl)
};

var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true
};

// 1. Truy vấn rút gọn - chỉ lấy id và title
var compactQuery = """
query {
  books {
    id
    title
  }
}
""";

// 2. Truy vấn đầy đủ - lấy tất cả các trường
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

// 3. Truy vấn lỗi - yêu cầu trường không hỗ trợ (price)
var invalidQuery = """
query {
  books {
    id
    price
  }
}
""";

try
{
    await SendQueryAsync(http, "Truy van rut gon - chi can id va title", compactQuery, jsonOptions);
    await SendQueryAsync(http, "Truy van day du - tat ca cac truong", fullQuery, jsonOptions);
    await SendQueryAsync(http, "Truy van loi - yeu cau truong khong ho tro", invalidQuery, jsonOptions);
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"HttpRequestException: {ex.Message}");
}

static async Task SendQueryAsync(
    HttpClient http,
    string title,
    string query,
    JsonSerializerOptions jsonOptions)
{
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));

    var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();

    if (!response.IsSuccessStatusCode)
    {
        var errors = body?.Errors is { Length: > 0 }
            ? string.Join("; ", body.Errors)
            : response.ReasonPhrase;
        Console.WriteLine($"Loi {(int)response.StatusCode}: {errors}");
        Console.WriteLine();
        return;
    }

    if (body?.Errors is { Length: > 0 })
    {
        Console.WriteLine($"Loi GraphQL: {string.Join("; ", body.Errors)}");
        Console.WriteLine();
        return;
    }

    Console.WriteLine(JsonSerializer.Serialize(body?.Data, jsonOptions));
    Console.WriteLine();
}

record GraphqlRequest(string Query);

record GraphqlResponse(JsonElement? Data, string[]? Errors);
