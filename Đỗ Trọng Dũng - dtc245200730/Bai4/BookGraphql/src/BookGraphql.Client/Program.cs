using System.Net.Http.Json;
using System.Text.Json;

// URL may chu nhan qua tham so dong lenh dau tien (mac dinh cong 5200)
var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5200";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

// Raw string literal """...""": viet truy van nhieu dong y nhu tren GraphiQL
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

// Ba man hinh, ba truy van, cung mot URL POST /graphql
await SendQueryAsync(http, "Truy van rut gon - chi can id va title", compactQuery);
await SendQueryAsync(http, "Truy van day du - tat ca cac truong", fullQuery);
await SendQueryAsync(http, "Truy van loi - yeu cau truong khong ho tro", invalidQuery);

static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));

    // 1. Gui duoc khong? (may chu tat, sai cong -> HttpRequestException)
    HttpResponseMessage response;
    try
    {
        // PostAsJsonAsync: tu tuan tu hoa { "query": "..." } va dat Content-Type: application/json
        response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Khong goi duoc may chu: {ex.Message}");
        Console.WriteLine();
        return;
    }

    // Than co the rong (405, 415) nen doc chuoi truoc roi moi doc JSON
    var text = await response.Content.ReadAsStringAsync();
    GraphqlResponse? body = null;
    try
    {
        body = JsonSerializer.Deserialize<GraphqlResponse>(text, JsonSerializerOptions.Web);
    }
    catch (JsonException)
    {
    }

    // 2. Ma trang thai? 400/405/415 -> in errors va dung, khong doc Data
    if (!response.IsSuccessStatusCode)
    {
        var errors = body?.Errors is { Length: > 0 } ? string.Join("; ", body.Errors) : response.ReasonPhrase;
        Console.WriteLine($"Loi {(int)response.StatusCode}: {errors}");
        Console.WriteLine();
        return;
    }

    // 3. Co errors? (chuan GraphQL cho phep 200 kem errors)
    if (body?.Errors is { Length: > 0 })
        Console.WriteLine($"Canh bao: {string.Join("; ", body.Errors)}");

    // 4. Dung data: JsonElement, khong can DTO co dinh vi hinh dang do truy van quyet dinh
    if (body?.Data is JsonElement data)
        PrintData(data);
    Console.WriteLine();
}

// In data: moi phan tu cua danh sach mot dong cho de doc
static void PrintData(JsonElement data)
{
    Console.WriteLine("{");
    foreach (var property in data.EnumerateObject())
    {
        if (property.Value.ValueKind == JsonValueKind.Array)
        {
            Console.WriteLine($"  \"{property.Name}\": [");
            var items = property.Value.EnumerateArray().Select(item => "    " + item.GetRawText());
            Console.WriteLine(string.Join("," + Environment.NewLine, items));
            Console.WriteLine("  ]");
        }
        else
        {
            Console.WriteLine($"  \"{property.Name}\": {property.Value.GetRawText()}");
        }
    }
    Console.WriteLine("}");
}

record GraphqlRequest(string Query);

// JsonElement? Data: hinh dang du lieu do truy van quyet dinh, khong co DTO co dinh
record GraphqlResponse(JsonElement? Data, string[]? Errors);
