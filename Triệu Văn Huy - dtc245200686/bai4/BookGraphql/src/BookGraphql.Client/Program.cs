using System.Net.Http.Json;
using System.Text.Json;

// Lấy địa chỉ từ tham số dòng lệnh hoặc mặc định cổng 5200
var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5200";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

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

// 3. Truy vấn lỗi (hỏi trường 'price' không có trong lược đồ)
var invalidQuery = """
    query {
        books {
            id
            price
        }
    }
    """;

// Gửi lần lượt 3 truy vấn tới cùng 1 URL POST /graphql
await SendQueryAsync(http, "1. Truy van rut gon (chi can id va title)", compactQuery);
await SendQueryAsync(http, "2. Truy van day du tat ca cac truong", fullQuery);
await SendQueryAsync(http, "3. Truy van loi yeu cau truong khong ho tro", invalidQuery);

static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine($"=== {title} ===");
    try
    {
        var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
        var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();

        if (!response.IsSuccessStatusCode)
        {
            var errMsg = body?.Errors != null ? string.Join("; ", body.Errors) : "Loi khong xac dinh";
            Console.WriteLine($"Loi {(int)response.StatusCode}: {errMsg}\n");
            return;
        }

        var prettyJson = JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine(prettyJson + "\n");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Loi ket noi: {ex.Message}\n");
    }
}

record GraphqlRequest(string Query);
record GraphqlResponse(JsonElement? Data, string[]? Errors);