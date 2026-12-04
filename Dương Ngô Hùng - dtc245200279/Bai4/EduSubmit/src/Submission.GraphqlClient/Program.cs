using System.Net.Http.Json;
using System.Text.Json;

// Dia chi may chu lay tu tham so dong lenh, mac dinh cong 5000 nhu EduSubmit Bai 2, 3.
var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

// Man hinh danh sach cho sinh vien: chi can id, title, isOpen.
var compactQuery = """
query {
  assignments {
    id
    title
    isOpen
  }
}
""";

// Bang dieu khien giang vien: them han nop va so luot nop.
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

await SendGraphqlQueryAsync(http, "Truy van gon cho danh sach bai tap", compactQuery);
await SendGraphqlQueryAsync(http, "Truy van cho bang dieu khien giang vien", dashboardQuery);
await SendGraphqlQueryAsync(http, "Truy van loi - truong khong ho tro", invalidQuery);
await CompareResponseSizesAsync(http, compactQuery);

// Cung mot man hinh danh sach: REST tra du moi truong, GraphQL chi tra truong duoc hoi.
static async Task CompareResponseSizesAsync(HttpClient http, string compactQuery)
{
    const string title = "So sanh kich thuoc phan hoi cho man hinh danh sach";
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));
    try
    {
        var restBytes = (await http.GetByteArrayAsync("/api/assignments")).Length;
        var graphqlResponse = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(compactQuery));
        var graphqlBytes = (await graphqlResponse.Content.ReadAsByteArrayAsync()).Length;
        Console.WriteLine($"REST    GET  /api/assignments : {restBytes} byte (du moi truong)");
        Console.WriteLine($"GraphQL POST /graphql         : {graphqlBytes} byte (id, title, isOpen)");
        Console.WriteLine($"GraphQL nho hon REST {100 - graphqlBytes * 100 / restBytes}%");
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Loi mang: {ex.Message}");
    }
}

// Thu tu doc: gui duoc khong -> ma trang thai -> errors -> roi moi dung data.
static async Task SendGraphqlQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));
    try
    {
        var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
        var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();
        if (!response.IsSuccessStatusCode || body?.Errors is { Length: > 0 })
            Console.WriteLine($"Loi {(int)response.StatusCode}: {string.Join("; ", body?.Errors ?? ["(khong co errors)"])}");
        else
            Console.WriteLine(JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions { WriteIndented = true }));
    }
    catch (HttpRequestException ex)
    {
        // May chu tat hoac sai cong: bao loi mang, khong de may khach sap.
        Console.WriteLine($"Loi mang: {ex.Message}");
    }
    Console.WriteLine();
}

record GraphqlRequest(string Query);

// Hinh dang data do truy van quyet dinh nen doc bang JsonElement, khong dung DTO co dinh.
record GraphqlResponse(JsonElement? Data, string[]? Errors);
