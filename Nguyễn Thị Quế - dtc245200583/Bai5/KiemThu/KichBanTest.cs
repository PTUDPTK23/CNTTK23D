using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

var apiUrl = args.FirstOrDefault(argument => !argument.StartsWith("--", StringComparison.Ordinal))
    ?? "http://localhost:5000";
var expectUnavailable = args.Contains("--expect-unavailable", StringComparer.Ordinal);
using var httpClient = new HttpClient { BaseAddress = new Uri(apiUrl) };
var failures = new List<string>();
var passed = 0;

await CheckAsync("GET / returns 200", async () =>
{
    using var response = await httpClient.GetAsync("/");
    return response.StatusCode == HttpStatusCode.OK;
});

if (!expectUnavailable)
{
    await CheckAsync("Valid submission is graded by gRPC", async () =>
    {
        using var response = await httpClient.PostAsJsonAsync("/api/submissions", new
        {
            assignmentId = 1,
            studentId = "TEST001",
            answerText = "gRPC dung hop dong .proto de tao client stub va server stub."
        });
        if (response.StatusCode != HttpStatusCode.OK)
        {
            return false;
        }

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        return root.GetProperty("submissionId").GetInt32() > 0
            && root.GetProperty("score").GetInt32() == 8
            && root.GetProperty("grader").GetString() == "Grading.GrpcService";
    });

    await CheckAsync("Short answer receives score 3", async () =>
    {
        using var response = await httpClient.PostAsJsonAsync("/api/submissions", new
        {
            assignmentId = 1,
            studentId = "TEST001",
            answerText = "ok"
        });
        if (response.StatusCode != HttpStatusCode.OK)
        {
            return false;
        }

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("score").GetInt32() == 3;
    });
}

await CheckAsync("Missing answerText returns 400", async () =>
{
    using var response = await httpClient.PostAsJsonAsync("/api/submissions", new
    {
        assignmentId = 1,
        studentId = "TEST001"
    });
    return response.StatusCode == HttpStatusCode.BadRequest;
});

await CheckAsync("Malformed JSON returns 400", async () =>
{
    using var content = new StringContent("{\"assignmentId\":", Encoding.UTF8, "application/json");
    using var response = await httpClient.PostAsync("/api/submissions", content);
    return response.StatusCode == HttpStatusCode.BadRequest;
});

await CheckAsync("Unsupported content type returns 415", async () =>
{
    using var content = new StringContent("not-json", Encoding.UTF8, "text/plain");
    using var response = await httpClient.PostAsync("/api/submissions", content);
    return response.StatusCode == HttpStatusCode.UnsupportedMediaType;
});

await CheckAsync("GET on submission route returns 405", async () =>
{
    using var response = await httpClient.GetAsync("/api/submissions");
    return response.StatusCode == HttpStatusCode.MethodNotAllowed;
});

if (expectUnavailable)
{
    await CheckAsync("Stopped grading service returns 503", async () =>
    {
        using var response = await httpClient.PostAsJsonAsync("/api/submissions", new
        {
            assignmentId = 1,
            studentId = "TEST001",
            answerText = "gRPC outage test"
        });
        return response.StatusCode == HttpStatusCode.ServiceUnavailable;
    });
}

Console.WriteLine($"{passed} passed; {failures.Count} failed.");
foreach (var failure in failures)
{
    Console.Error.WriteLine($"FAIL: {failure}");
}

return failures.Count == 0 ? 0 : 1;

async Task CheckAsync(string name, Func<Task<bool>> test)
{
    try
    {
        if (await test())
        {
            passed++;
            Console.WriteLine($"PASS: {name}");
            return;
        }
    }
    catch (Exception exception) when (exception is HttpRequestException or JsonException or KeyNotFoundException)
    {
        failures.Add($"{name}: {exception.Message}");
        return;
    }

    failures.Add(name);
}
