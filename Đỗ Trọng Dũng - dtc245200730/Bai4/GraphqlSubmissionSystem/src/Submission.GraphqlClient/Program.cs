using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

// URL may chu nhan qua tham so dong lenh dau tien (mac dinh cong 5000 nhu EduSubmit Bai 2, 3)
var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

// Man hinh 1: danh sach bai tap cho sinh vien (dien thoai) - chi 3 truong
var compactQuery = """
query {
  assignments {
    id
    title
    isOpen
  }
}
""";

// Man hinh 2: bang dieu khien giang vien - them han nop va so luot nop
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

// Them: truy van loi de thu xu ly loi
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

// Do byte: cung man hinh danh sach, REST tra du moi truong, GraphQL chi tra id, title, isOpen
await CompareResponseSizeAsync(http, compactQuery);

// Bai tap 3: goi 10 lan (id, title), so sanh tong byte va thoi gian
await MeasureTenCallsAsync(http);

static async Task CompareResponseSizeAsync(HttpClient http, string compactQuery)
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
        Console.WriteLine($"=> GraphQL nhe hon REST {100.0 * (restBytes - graphqlBytes) / restBytes:0}%");
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Khong goi duoc may chu: {ex.Message}");
    }
    Console.WriteLine();
}

static async Task MeasureTenCallsAsync(HttpClient http)
{
    const int calls = 10;
    const string title = "Bai tap 3 - goi 10 lan cho man hinh (id, title)";
    var query = new GraphqlRequest("query { assignments { id title } }");
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));
    try
    {
        // Goi lam nong 1 lan moi kieu de khong tinh thoi gian khoi dong (JIT, mo ket noi)
        await http.GetByteArrayAsync("/api/assignments");
        await http.PostAsJsonAsync("/graphql", query);

        long restBytes = 0, graphqlBytes = 0;
        var restWatch = Stopwatch.StartNew();
        for (var i = 0; i < calls; i++)
            restBytes += (await http.GetByteArrayAsync("/api/assignments")).Length;
        restWatch.Stop();

        var graphqlWatch = Stopwatch.StartNew();
        for (var i = 0; i < calls; i++)
        {
            var response = await http.PostAsJsonAsync("/graphql", query);
            graphqlBytes += (await response.Content.ReadAsByteArrayAsync()).Length;
        }
        graphqlWatch.Stop();

        Console.WriteLine($"REST    GET  /api/assignments : tong {restBytes,5} byte, {restWatch.Elapsed.TotalMilliseconds,6:0.0} ms");
        Console.WriteLine($"GraphQL POST /graphql         : tong {graphqlBytes,5} byte, {graphqlWatch.Elapsed.TotalMilliseconds,6:0.0} ms");
        Console.WriteLine($"=> Byte REST / GraphQL = {(double)restBytes / graphqlBytes:0.0} lan");
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Khong goi duoc may chu: {ex.Message}");
    }
    Console.WriteLine();
}

// Giong het SendQueryAsync cua BookGraphql: may khach GraphQL nao cung chi la "gui van ban, doc data/errors"
static async Task SendGraphqlQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));

    // 1. Gui duoc khong?
    HttpResponseMessage response;
    try
    {
        response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Khong goi duoc may chu: {ex.Message}");
        Console.WriteLine();
        return;
    }

    var text = await response.Content.ReadAsStringAsync();
    GraphqlResponse? body = null;
    try
    {
        body = JsonSerializer.Deserialize<GraphqlResponse>(text, JsonSerializerOptions.Web);
    }
    catch (JsonException)
    {
    }

    // 2. Ma trang thai? 400/405/415 -> in errors va dung
    if (!response.IsSuccessStatusCode)
    {
        var errors = body?.Errors is { Length: > 0 } ? string.Join("; ", body.Errors) : response.ReasonPhrase;
        Console.WriteLine($"Loi {(int)response.StatusCode}: {errors}");
        Console.WriteLine();
        return;
    }

    // 3. Co errors?
    if (body?.Errors is { Length: > 0 })
        Console.WriteLine($"Canh bao: {string.Join("; ", body.Errors)}");

    // 4. Dung data (JsonElement: hinh dang do truy van quyet dinh)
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

record GraphqlResponse(JsonElement? Data, string[]? Errors);
