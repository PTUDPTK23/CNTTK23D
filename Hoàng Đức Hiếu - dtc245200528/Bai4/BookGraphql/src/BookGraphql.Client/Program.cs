using System.Net.Http.Json;
using System.Text.Json;

// Địa chỉ máy chủ: lấy từ tham số dòng lệnh, mặc định http://localhost:5200
var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5200";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

// Raw string literal """...""": viết truy vấn nhiều dòng y như trên GraphiQL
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

try
{
    await SendQueryAsync(http, "Truy van rut gon – chi can id va title", compactQuery);
    await SendQueryAsync(http, "Truy van day du – tat ca cac truong", fullQuery);
    await SendQueryAsync(http, "Truy van loi – yeu cau truong khong ho tro", invalidQuery);
}
catch (HttpRequestException ex)
{
    // Lỗi mạng: máy chủ chưa chạy, sai cổng... (hai tiến trình độc lập – Bài 1)
    Console.WriteLine($"Khong ket noi duoc may chu {baseUrl}: {ex.Message}");
}

static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine();
    Console.WriteLine(title);
    Console.WriteLine(new string('-', title.Length));

    // Giống Bài 2: tự tuần tự hóa { "query": "..." } và đặt Content-Type: application/json
    var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    var body = await response.Content.ReadFromJsonAsync<GraphqlResponse>();

    // Kiểm tra mã trạng thái trước; 400 thì in errors và dừng, không đọc data
    if (!response.IsSuccessStatusCode)
    {
        var message = body?.Errors is { Length: > 0 }
            ? string.Join("; ", body.Errors)
            : response.ReasonPhrase;
        Console.WriteLine($"Loi {(int)response.StatusCode}: {message}");
        return;
    }

    Console.WriteLine(JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions { WriteIndented = true }));
}

record GraphqlRequest(string Query);

// JsonElement? Data: không có DTO cố định – hình dạng dữ liệu do truy vấn quyết định
record GraphqlResponse(JsonElement? Data, string[]? Errors);
