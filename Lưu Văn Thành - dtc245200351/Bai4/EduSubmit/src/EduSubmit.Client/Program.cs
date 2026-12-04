using System.Text;
using System.Text.Json;

using var http = new HttpClient { BaseAddress = new Uri("http://localhost:5038") };

var steps = new (string Title, Func<Task> Run)[]
{
    ("BUOC 4: So sanh dung luong byte REST vs GraphQL", async () =>
    {
        var restBytes = await http.GetByteArrayAsync("/api/assignments");
        var payload = JsonSerializer.Serialize(new { query = "{ assignments { id title submissionCount } }" });
        using var resp = await http.PostAsync("/graphql", new StringContent(payload, Encoding.UTF8, "application/json"));
        var gqlBytes = await resp.Content.ReadAsByteArrayAsync();

        Console.WriteLine($"REST (/api/assignments) : {restBytes.Length} bytes");
        Console.WriteLine($"GraphQL (list query)    : {gqlBytes.Length} bytes");
        Console.WriteLine($"Chenh lech (REST - GQL) : {restBytes.Length - gqlBytes.Length} bytes");
    }),

    ("BUOC 5: Pha thu Ca 1 (Query rong) & Ca 2 (Thieu ngoac })", async () =>
    {
        await RunCase(1, "Query rong", "Co errors", "{\"query\":\"\"}");
        await RunCase(2, "Thieu dau ngoac }", "Co errors", "{\"query\":\"{ assignments { id title }\"}");
    }),

    ("BUOC 6: Pha thu Ca 3 (Truong sai) & Ca 4 (Root sai)", async () =>
    {
        await RunCase(3, "Truong khong ton tai", "Co errors", "{\"query\":\"{ assignments { id fakeField } }\"}");
        await RunCase(4, "Root khong ton tai", "Co errors", "{\"query\":\"{ unknownRoot { id } }\"}");
    }),

    ("BUOC 7: Pha thu Ca 5 (Id khong co) & Ca 6 (Sai kieu id)", async () =>
    {
        await RunCase(5, "Id khong ton tai", "assignment null", "{\"query\":\"{ assignment(id: \\\"NOT_EXIST\\\") { id title } }\"}");
        await RunCase(6, "Sai kieu id (Int)", "Co errors", "{\"query\":\"{ assignment(id: 12345) { id title } }\"}");
    }),

    ("BUOC 8: Pha thu Ca 7 (Query hop le) & Ca 8 (JSON loi)", async () =>
    {
        await RunCase(7, "Query hop le", "Khong loi, co data", "{\"query\":\"{ assignments { id title submissionCount } }\"}");
        await RunCase(8, "JSON loi cu phap", "HTTP 400 / errors", "{invalid json");
    })
};

for (int i = 0; i < steps.Length; i++)
{
    Console.Clear();
    Console.WriteLine($"=== {steps[i].Title} ===\n");
    await steps[i].Run();
    Console.WriteLine("\nChup xong -> Bam phim bat ky de sang buoc tiep theo...");
    Console.ReadKey(intercept: true);
}

Console.Clear();
Console.WriteLine("Xong tu Buoc 4 den Buoc 8!");

async Task RunCase(int no, string name, string expected, string rawBody)
{
    using var resp = await http.PostAsync("/graphql", new StringContent(rawBody, Encoding.UTF8, "application/json"));
    var body = await resp.Content.ReadAsStringAsync();

    string actual;
    if (!resp.IsSuccessStatusCode)
    {
        actual = $"HTTP {(int)resp.StatusCode} | {body}";
    }
    else
    {
        using var doc = JsonDocument.Parse(body);
        bool hasErrors = doc.RootElement.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Array && errs.GetArrayLength() > 0;
        actual = hasErrors ? $"Co errors -> {body}" : $"Khong loi -> {body}";
    }

    Console.WriteLine($"Ca {no}: {name}");
    Console.WriteLine($"  Du doan : {expected}");
    Console.WriteLine($"  Thuc te : {actual}\n");
}