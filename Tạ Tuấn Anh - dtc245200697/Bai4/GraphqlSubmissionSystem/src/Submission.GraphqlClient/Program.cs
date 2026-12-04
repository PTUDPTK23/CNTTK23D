using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

var baseUrl = args.Length > 0
    ? args[0].TrimEnd('/')
    : "http://localhost:5000";

using var http = new HttpClient
{
    BaseAddress = new Uri(baseUrl)
};

var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true
};

// Màn hình 1: Danh sách gọn cho sinh viên
var compactQuery = """
query {
  assignments {
    id
    title
    isOpen
  }
}
""";

// Màn hình 2: Bảng điều khiển giảng viên (có trường tính ra submissionCount)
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

// BT1: Kiểm chứng trường maxPoints mới bổ sung
var maxPointsQuery = """
query {
  assignments {
    id
    title
    maxPoints
  }
}
""";

// Truy vấn lỗi: trường không hỗ trợ (score)
var invalidQuery = """
query {
  assignments {
    id
    score
  }
}
""";

// Truy vấn cho BT3 (10 lần gọi chỉ lấy id, title)
var bt3Query = """
query {
  assignments {
    id
    title
  }
}
""";

try
{
    // Bước 6: Gửi các truy vấn cho hai màn hình, BT1 và truy vấn lỗi
    await SendGraphqlQueryAsync(http, "Truy van gon cho danh sach bai tap", compactQuery, jsonOptions);
    await SendGraphqlQueryAsync(http, "Truy van cho bang dieu khien giang vien", dashboardQuery, jsonOptions);
    await SendGraphqlQueryAsync(http, "BT1 - Truy van them truong maxPoints", maxPointsQuery, jsonOptions);
    await SendGraphqlQueryAsync(http, "Truy van loi - truong khong ho tro", invalidQuery, jsonOptions);

    // Bước 7: So sánh kích thước phản hồi (byte) giữa REST và GraphQL cho màn hình danh sách
    await ComparePayloadSizeAsync(http, compactQuery);

    // BT3: Đo hiệu năng 10 lần gọi REST và GraphQL (id, title)
    await RunBt3BenchmarkAsync(http, bt3Query);
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"HttpRequestException: {ex.Message}");
}

static async Task SendGraphqlQueryAsync(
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

static async Task ComparePayloadSizeAsync(HttpClient http, string compactQuery)
{
    var restBytes = (await http.GetByteArrayAsync("/api/assignments")).Length;

    var gqlResponse = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(compactQuery));
    var gqlBytes = (await gqlResponse.Content.ReadAsByteArrayAsync()).Length;

    var savedPercent = restBytes > 0
        ? (1.0 - (double)gqlBytes / restBytes) * 100.0
        : 0.0;

    Console.WriteLine("So sanh kich thuoc phan hoi cho man hinh danh sach");
    Console.WriteLine("--------------------------------------------------");
    Console.WriteLine($"REST    GET  /api/assignments : {restBytes} byte (du moi truong)");
    Console.WriteLine($"GraphQL POST /graphql         : {gqlBytes} byte (id, title, isOpen)");
    Console.WriteLine($"=> GraphQL nhe hon REST       : {savedPercent:F1}%");
    Console.WriteLine();
}

static async Task RunBt3BenchmarkAsync(HttpClient http, string bt3Query)
{
    const int iterations = 10;

    // Làm nóng kết nối trước khi đo
    _ = await http.GetByteArrayAsync("/api/assignments");
    _ = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(bt3Query));

    long restTotalBytes = 0;
    var swRest = Stopwatch.StartNew();
    for (var i = 0; i < iterations; i++)
    {
        var bytes = await http.GetByteArrayAsync("/api/assignments");
        restTotalBytes += bytes.Length;
    }
    swRest.Stop();

    long gqlTotalBytes = 0;
    var swGql = Stopwatch.StartNew();
    for (var i = 0; i < iterations; i++)
    {
        var resp = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(bt3Query));
        var bytes = await resp.Content.ReadAsByteArrayAsync();
        gqlTotalBytes += bytes.Length;
    }
    swGql.Stop();

    var ratio = gqlTotalBytes > 0 ? (double)restTotalBytes / gqlTotalBytes : 0.0;

    Console.WriteLine("BT3 - Do hieu nang 10 lan goi (id, title)");
    Console.WriteLine("-----------------------------------------");
    Console.WriteLine($"REST    GET  /api/assignments : {restTotalBytes} byte | {swRest.Elapsed.TotalMilliseconds:F1} ms");
    Console.WriteLine($"GraphQL POST /graphql         : {gqlTotalBytes} byte | {swGql.Elapsed.TotalMilliseconds:F1} ms");
    Console.WriteLine($"=> Tong byte GraphQL nho hon  : ~{ratio:F1} lan");
    Console.WriteLine();
}

record GraphqlRequest(string Query);

record GraphqlResponse(JsonElement? Data, string[]? Errors);
