using System.Diagnostics;
using System.Net.Http.Json;

static class Measurements
{
    public static async Task<bool> RunAsync(HttpClient http)
    {
        try
        {
            // Dem byte than HTTP nhan that, bao gom vo data/errors; khong dem ky tu hay JSON in dep.
            var rest = await ReadAsync(http, null);
            var graphql = await ReadAsync(http, "{ assignments { id title isOpen } }");
            Console.WriteLine("\nSo sanh kich thuoc phan hoi cho man hinh danh sach");
            Console.WriteLine($"REST    GET  /api/assignments: {rest} byte (day du)");
            Console.WriteLine($"GraphQL POST /graphql:        {graphql} byte (id, title, isOpen)");
            Console.WriteLine($"Giam {100d * (rest - graphql) / rest:F2}% byte than phan hoi.");

            // Warm-up moi duong di truoc khi do BT3. 10 request tuan tu moi loai.
            const string query = "{ assignments { id title } }";
            await ReadAsync(http, null);
            await ReadAsync(http, query);
            var r = await MeasureAsync(http, null);
            var g = await MeasureAsync(http, query);
            Console.WriteLine("\nBT3 - 10 lan goi (id, title), REST van tra du tai nguyen");
            Console.WriteLine($"REST:    {r.Bytes} byte; {r.Milliseconds:F3} ms");
            Console.WriteLine($"GraphQL: {g.Bytes} byte; {g.Milliseconds:F3} ms");
            Console.WriteLine("Chi tinh than phan hoi, khong tinh request/header; thoi gian loopback thay doi theo moi lan chay.");
            return true;
        }
        catch (HttpRequestException ex) { Console.WriteLine("Loi do HTTP: " + ex.Message); return false; }
        catch (TaskCanceledException) { Console.WriteLine("Het thoi gian cho khi do byte."); return false; }
    }

    private static async Task<int> ReadAsync(HttpClient http, string? query)
    {
        using var response = query is null ? await http.GetAsync("/api/assignments")
            : await http.PostAsJsonAsync("/graphql", new { query });
        var bytes = await response.Content.ReadAsByteArrayAsync();
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"HTTP {(int)response.StatusCode}: {System.Text.Encoding.UTF8.GetString(bytes)}");
        return bytes.Length;
    }

    private static async Task<(long Bytes, double Milliseconds)> MeasureAsync(HttpClient http, string? query)
    {
        long total = 0;
        var timer = Stopwatch.StartNew();
        for (var i = 0; i < 10; i++) total += await ReadAsync(http, query);
        timer.Stop();
        return (total, timer.Elapsed.TotalMilliseconds);
    }
}
