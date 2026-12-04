using System.Net.Http.Json;
using System.Text.Json;

var apiUrl = args.FirstOrDefault() ?? "http://localhost:5000";
using var http = new HttpClient { BaseAddress = new Uri(apiUrl) };

var compactQuery = """
    query {
      assignments {
        id
        title
        isOpen
      }
    }
    """;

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

await SendGraphqlQueryAsync(http, "Danh sach bai tap", compactQuery);
await SendGraphqlQueryAsync(http, "Bang dieu khien giang vien", dashboardQuery);
await SendGraphqlQueryAsync(http, "Truy van loi - truong khong ho tro", invalidQuery);

static async Task SendGraphqlQueryAsync(HttpClient http, string label, string query)
{
    Console.WriteLine($"\n{label}");
    Console.WriteLine(new string('-', label.Length));

    using var response = await http.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
    var responseText = await response.Content.ReadAsStringAsync();

    Console.WriteLine($"HTTP {(int)response.StatusCode} {response.StatusCode}");

    using var document = JsonDocument.Parse(responseText);
    var property = response.IsSuccessStatusCode ? "data" : "errors";
    Console.WriteLine(JsonSerializer.Serialize(
        document.RootElement.GetProperty(property),
        new JsonSerializerOptions { WriteIndented = true }));
}

record GraphqlRequest(string Query);
