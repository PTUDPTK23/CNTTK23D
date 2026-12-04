using System.Net.Http.Json;
using System.Text.Json;

// Base URL lay tu args[0], mac dinh cong 5200
var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5200";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

// Man hinh danh sach gon: chi can id va title
var compactQuery = """
    query {
      books {
        id
        title
      }
    }
    """;

// Man hinh chi tiet: tat ca cac truong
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

// Truy van loi: truong price khong co trong luoc do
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
    await SendQueryAsync(http, "Truy van rut gon - chi can id va title", compactQuery);
    await SendQueryAsync(http, "Truy van day du - tat ca cac truong", fullQuery);
    await SendQueryAsync(http, "Truy van loi - yeu cau truong khong ho tro", invalidQuery);
}
catch (HttpRequestException ex)
{
    // Loi mang: may chu chua chay hoac sai cong -> bao loi, khong sap
    Console.WriteLine($"Khong ket noi duoc may chu {baseUrl}: {ex.Message}");
}

static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine();
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));

    // Gui { "query": "..." } toi diem cuoi duy nhat /graphql
    var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));

    // 1. Kiem tra ma trang thai truoc
    if (!response.IsSuccessStatusCode)
    {
        var error = await TryReadAsync(response);
        var message = error?.Errors is { Length: > 0 } ? string.Join("; ", error.Errors) : "(khong co errors)";
        Console.WriteLine($"Loi {(int)response.StatusCode}: {message}");
        return;
    }

    // 2. Kiem tra errors truoc khi dung data
    var body = await TryReadAsync(response);
    if (body?.Errors is { Length: > 0 })
    {
        Console.WriteLine($"Loi: {string.Join("; ", body.Errors)}");
        return;
    }

    // 3. Dung data: in JSON theo dung hinh dang da hoi
    Console.WriteLine(JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions { WriteIndented = true }));
}

// Doc than phan hoi; than khong phai JSON (vd 415, 405) thi tra null thay vi nem loi
static async Task<GraphqlResponse?> TryReadAsync(HttpResponseMessage response)
{
    try
    {
        return await response.Content.ReadFromJsonAsync<GraphqlResponse>();
    }
    catch (Exception ex) when (ex is JsonException or NotSupportedException)
    {
        return null;
    }
}

// DTO rieng cua may khach (khong dung chung project voi may chu)
record GraphqlRequest(string Query);

// Data la JsonElement: hinh dang do truy van quyet dinh, khong co DTO co dinh
record GraphqlResponse(JsonElement? Data, string[]? Errors);
