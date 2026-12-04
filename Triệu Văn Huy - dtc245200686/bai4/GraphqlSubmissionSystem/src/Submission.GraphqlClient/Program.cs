using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

// 1. Màn hình sinh viên: danh sách gọn (id, title, isOpen)
var compactQuery = """
    query {
        assignments {
            id
            title
            isOpen
        }
    }
    """;

// 2. Màn hình giảng viên: bảng điều khiển (có submissionCount và maxPoints của BT1)
var dashboardQuery = """
    query {
        assignments {
            id
            title
            dueDate
            submissionCount
            maxPoints
        }
    }
    """;

// 3. Truy vấn lỗi: hỏi trường 'score' không có trong lược đồ
var invalidQuery = """
    query {
        assignments {
            id
            score
        }
    }
    """;

await SendGraphqlQueryAsync(http, "1. Truy van gon cho danh sach bai tap (Sinh vien)", compactQuery);
await SendGraphqlQueryAsync(http, "2. Truy van cho bang dieu khien giang vien (+ maxPoints)", dashboardQuery);
await SendGraphqlQueryAsync(http, "3. Truy van loi - truong khong ho tro", invalidQuery);

// Bước 7 (Slide 59): Đo và so sánh kích thước byte giữa REST và GraphQL
Console.WriteLine("=== 4. So sanh kich thuoc phan hoi cho man hinh danh sach (Byte) ===");
var restRaw = await http.GetStringAsync("/api/assignments");
var restBytes = Encoding.UTF8.GetByteCount(restRaw);

var gqlHttpRes = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(compactQuery));
var gqlRaw = await gqlHttpRes.Content.ReadAsStringAsync();
var gqlBytes = Encoding.UTF8.GetByteCount(gqlRaw);

Console.WriteLine($"REST    GET /api/assignments : {restBytes} byte (tra du moi truong + mang submissions)");
Console.WriteLine($"GraphQL POST /graphql        : {gqlBytes} byte (chi id, title, isOpen)");

static async Task SendGraphqlQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine($"=== {title} ===");
    try
    {
        var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
        var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();

        if (!response.IsSuccessStatusCode)
        {
            var err = body?.Errors != null ? string.Join("; ", body.Errors) : "Loi khong xac dinh";
            Console.WriteLine($"Loi {(int)response.StatusCode}: {err}\n");
            return;
        }

        var pretty = JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine(pretty + "\n");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Loi ket noi: {ex.Message}\n");
    }
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);