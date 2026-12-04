using System.Net.Http.Json;
using System.Text.Json;

// Base URL lay tu args[0], mac dinh cong 5000 nhu EduSubmit Bai 2, 3
var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

// Man hinh 1 - danh sach bai tap cho sinh vien: chi can id, title, isOpen
var compactQuery = """
    query {
      assignments {
        id
        title
        isOpen
      }
    }
    """;

// Man hinh 2 - bang dieu khien giang vien: them han nop va so luot nop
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

// Truy van loi: truong score khong co trong luoc do
var invalidQuery = """
    query {
      assignments {
        id
        score
      }
    }
    """;

try
{
    await SendGraphqlQueryAsync(http, "Truy van gon cho danh sach bai tap", compactQuery);
    await SendGraphqlQueryAsync(http, "Truy van cho bang dieu khien giang vien", dashboardQuery);
    await SendGraphqlQueryAsync(http, "Truy van loi - truong khong ho tro", invalidQuery);
    await CompareResponseSizesAsync(http, compactQuery);
}
catch (HttpRequestException ex)
{
    // Loi mang: may chu chua chay hoac sai cong -> bao loi, khong sap
    Console.WriteLine($"Khong ket noi duoc may chu {baseUrl}: {ex.Message}");
}

static async Task SendGraphqlQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine();
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));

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

    // 3. Dung data: hinh dang JSON = hinh dang truy van
    Console.WriteLine(JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions { WriteIndented = true }));
}

// Buoc 7: do so byte cho cung man hinh danh sach - REST tra du, GraphQL chi tra truong duoc hoi
static async Task CompareResponseSizesAsync(HttpClient http, string compactQuery)
{
    var restResponse = await http.GetAsync("/api/assignments");
    var restBytes = (await restResponse.Content.ReadAsByteArrayAsync()).Length;

    var graphqlResponse = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(compactQuery));
    var graphqlBytes = (await graphqlResponse.Content.ReadAsByteArrayAsync()).Length;

    var title = "So sanh kich thuoc phan hoi cho man hinh danh sach";
    Console.WriteLine();
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));
    Console.WriteLine($"REST    GET  /api/assignments : {restBytes} byte (du moi truong) - HTTP {(int)restResponse.StatusCode}");
    Console.WriteLine($"GraphQL POST /graphql         : {graphqlBytes} byte (id, title, isOpen) - HTTP {(int)graphqlResponse.StatusCode}");
    if (restBytes > 0)
    {
        Console.WriteLine($"GraphQL nhe hon REST {100 - graphqlBytes * 100 / restBytes}%");
    }
}

// Than khong phai JSON (vd 415, 405) thi tra null thay vi nem loi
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

// Data la JsonElement: khong co DTO co dinh, hinh dang do truy van quyet dinh
record GraphqlResponse(JsonElement? Data, string[]? Errors);
